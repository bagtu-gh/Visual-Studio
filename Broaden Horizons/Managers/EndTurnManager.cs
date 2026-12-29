using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace BroadenHorizons
{
    public class EndTurnManager(Func<GameSession> sessionProvider)
    {
        private GameSession _session => sessionProvider();
        private bool _techResearchedThisTurn;
        private int EmpireId => _session.State.EmpireId;

        /// <summary>Applies the rules of one turn without showing anything, and returns what happened.</summary>
        public List<string> ResolveTurn()
        {
            _session.State.AdvanceTurn();
            return ResolveEmpire();
        }

        /// <summary>The turn of one empire, once the turn counter has already moved on.</summary>
        public List<string> ResolveEmpire()
        {
            ResetRecruitmentFlags();
            ProcessPlanetProduction();

            List<string> summary = new List<string>();

            ProcessResearch(summary);
            ProcessTurnActions(summary);
            ProcessShips(summary);
            CheckResearchWarnings(summary);

            if (_session.Settings.EventsEnabled)
                _session.Services.Events.TryTriggerEvent(summary);

            ProcessShortages(summary);
            MegaprojectManager.ProcessTurn(_session, summary);
            CheckRegionsPopulation(summary);

            return summary;
        }

        /// <summary>Plays everything that follows the player's turn and may add news to its summary.</summary>
        public Action<List<string>> TurnEnded { get; set; }

        /// <summary>Best score among the rivals, or null when playing alone.</summary>
        public Func<int?> BestRivalScore { get; set; }
        /// <summary>Shows how a game against rivals ended.</summary>
        public Action ShowFinalRanking { get; set; }

        public void EndTurn(GameTime gameTime)
        {
            List<string> summary = ResolveTurn();
            TurnEnded?.Invoke(summary);
            string summaryText = BuildSummaryText(summary);

            Action<bool> afterSummary = null;
            string logText = summaryText;
            if (EvaluateGame() is { } ending)
            {
                // The result is shown in its own dialog once the summary is closed
                bool contested = BestRivalScore?.Invoke() != null;
                afterSummary = _ =>
                {
                    if (contested) ShowFinalRanking?.Invoke();
                    else _session.Services.Messages.Show(ending.Message, MessageType.Info, null, ending.Title);
                };
                logText = $"{ending.Message}\n\n{summaryText}";
            }

            _session.Services.Messages.Show(summaryText, MessageType.Info, afterSummary, "END TURN SUMMARY");

            LogTurnToFile(logText);
        }

        /// <summary>Checks for victory or defeat at the end of the turn. Returns null while the game goes on.</summary>
        private (string Title, string Message)? EvaluateGame()
        {
            GameSettings settings = _session.Settings;
            RuntimeState state = _session.State;
            if (settings.TurnLimit <= 0 || state.Result != GameResult.None) return null;

            int turnsPlayed = state.Turn - 1;
            ScoreBreakdown score = ScoreBreakdown.Calculate(_session.World.Planets, _session.World.Technologies, _session.State);
            int target = ScoreRules.TargetScore(settings.Difficulty, settings.TurnLimit);
            bool extinct = !_session.World.Planets.Any(p => p.StatusFor(EmpireId) == PlanetStatus.Owned && p.Population > 0);

            // Against rivals there is no target: the highest score when the turns run out wins
            if (BestRivalScore?.Invoke() is int best)
            {
                if (!extinct && turnsPlayed < settings.TurnLimit) return null;

                state.Result = !extinct && score.Total >= best ? GameResult.Victory : GameResult.Defeat;
                state.FinalScore = score.Total;
                string cause = extinct ? "Your population has died out." : $"The {settings.TurnLimit} turns are over.";
                return (state.Result == GameResult.Victory ? "VICTORY" : "DEFEAT",
                    $"{cause}\n\nYour score: {score.Total}\nBest rival: {best}");
            }

            if (!extinct && score.Total >= target)
            {
                state.Result = GameResult.Victory;
                state.FinalScore = score.Total;
                return ("VICTORY", $"You reached {score.Total} of {target} points in {turnsPlayed} turns!\n\n" +
                    $"{score.Describe()}\n\nFinal score: {score.Total}\nYou can keep playing.");
            }

            if (!extinct && turnsPlayed < settings.TurnLimit) return null;

            state.Result = GameResult.Defeat;
            state.FinalScore = score.Total;
            string reason = extinct ? "Your population has died out." : $"The {settings.TurnLimit} turns are over.";
            return ("DEFEAT", $"{reason}\n\n{score.Describe()}\n\nFinal score: {score.Total} of {target}\nYou can keep playing.");
        }

        private void ResetRecruitmentFlags()
        {
            for (int i = 0; i < _session.State.RecruitedThisTurn.Length; i++)
            {
                _session.State.RecruitedThisTurn[i] = false;
            }
        }

        private void ProcessPlanetProduction()
        {
            for (int p = 0; p < _session.World.Planets.Length; p++)
            {
                if (_session.World.Planets[p].IsColonyOfOther(EmpireId)) continue;

                var production = _session.Services.Production.CalculateProduction(p);

                _session.World.Planets[p].Food += production.Food;
                _session.World.Planets[p].Mat += production.Materials;
                _session.World.Planets[p].Energy += production.Energy;

                // Numeric growth: no string formatting/parsing round-trip (which depended on the culture).
                int foodDelta = production.Food;
                _session.World.Planets[p].Population += Functions.CalculatePopulationChange(_session.World.Planets[p], foodDelta);
            }
        }

        private void ProcessResearch(List<string> summary)
        {
            int scienceProduced = _session.Services.Production.CalculateProduction(-1, ResourceType.Science);

            _session.Services.Technology.ProcessTurnResearch(
                scienceProduced,
                summary,
                out var techResearchedThisTurn
            );

            _techResearchedThisTurn = techResearchedThisTurn;
        }

        private void ProcessTurnActions(List<string> summary)
        {
            for (int i = _session.World.TurnActions.Count - 1; i >= 0; i--)
            {
                var ta = _session.World.TurnActions[i];

                if (ta == null)
                {
                    summary.Add("An invalid turn action was discarded because it was empty.");
                    _session.World.TurnActions.RemoveAt(i);
                    continue;
                }

                if (_session.State.Turn < ta.TurnFinal)
                    continue;

                if (!IsValidAction(ta, out string invalidReason))
                {
                    summary.Add($"An invalid turn action was discarded: {invalidReason}");
                    FreeUnitOfDiscardedAction(ta);
                    _session.World.TurnActions.RemoveAt(i);
                    continue;
                }

                switch (ta.ActionType)
                {
                    case ActionType.Building:
                        HandleBuildingAction(ta, _session.Services.Units.GetUnitById(ta.ID), summary);
                        break;

                    case ActionType.RecruitingUnit:
                        HandleRecruitingAction(ta, _session.Services.Units.GetUnitById(ta.ID), summary);
                        break;

                    case ActionType.MovingOrExploring:
                        HandleMovementAction(ta, _session.Services.Units.GetUnitById(ta.ID), summary);
                        break;

                    case ActionType.BuildingShip:
                        HandleBuildingShipAction(_session.Services.Ships.GetShipById(ta.ID), summary);
                        break;
                }

                _session.World.TurnActions.RemoveAt(i);
            }
        }

        /// <summary>
        /// A discarded action must not leave its unit stuck in the Busy state for the rest of the game.
        /// </summary>
        private void FreeUnitOfDiscardedAction(TurnAction action)
        {
            if (action.ActionType != ActionType.Building &&
                action.ActionType != ActionType.RecruitingUnit &&
                action.ActionType != ActionType.MovingOrExploring)
            {
                return;
            }

            Unit unit = _session.Services.Units.GetUnitById(action.ID);
            if (unit != null && unit.Status == UnitStatus.Busy)
                unit.Status = UnitStatus.Idle;
        }

        private bool IsValidAction(TurnAction action, out string reason)
        {
            reason = "the action type or its referenced data is no longer valid.";

            if (!IsValidPlanetIndex(action.PlanetCode))
                return false;

            Planet planet = _session.World.Planets[action.PlanetCode];
            switch (action.ActionType)
            {
                case ActionType.Building:
                    Unit builder = _session.Services.Units.GetUnitById(action.ID);
                    if (builder == null || builder.Type != UnitTypeEnum.Builders || builder.Planet != action.PlanetCode || builder.Status != UnitStatus.Busy)
                    {
                        reason = "the builder could not be found on the expected planet.";
                        return false;
                    }
                    if (!IsValidRegion(planet, action.TargetReg) ||
                        action.ImprovementIndex < 0 || action.ImprovementIndex >= _session.World.PlanetImprovements.Count)
                    {
                        reason = "the construction region or improvement is invalid.";
                        return false;
                    }
                    return true;

                case ActionType.RecruitingUnit:
                case ActionType.MovingOrExploring:
                    Unit unit = _session.Services.Units.GetUnitById(action.ID);
                    if (unit == null || unit.Planet != action.PlanetCode || unit.Status != UnitStatus.Busy)
                    {
                        reason = "the unit could not be found on the expected planet.";
                        return false;
                    }
                    if (action.ActionType == ActionType.MovingOrExploring)
                    {
                        if (!IsValidRegion(planet, action.TargetReg))
                        {
                            reason = "the unit's destination region is invalid.";
                            return false;
                        }

                        int habitatIndex = planet.Habitat[action.TargetReg];
                        if (habitatIndex == Constants.NON_EXISTING_HABTITAT ||
                            (habitatIndex < 0 && unit.Type != UnitTypeEnum.Explorers) ||
                            (habitatIndex >= 0 && habitatIndex >= _session.World.HabitatTypes.Count) ||
                            (habitatIndex < 0 && -(long)habitatIndex >= _session.World.HabitatTypes.Count))
                        {
                            reason = "the destination region has invalid habitat data.";
                            return false;
                        }
                    }
                    return true;

                case ActionType.BuildingShip:
                    Ship ship = _session.Services.Ships.GetShipById(action.ID);
                    if (ship == null || ship.Status != ShipStatus.UnderConstruction ||
                        !IsValidPlanetIndex(ship.AssignedPlanet) || ship.AssignedPlanet != action.PlanetCode)
                    {
                        reason = "the ship or its assigned planet could not be found.";
                        return false;
                    }
                    return true;

                default:
                    return false;
            }
        }

        private bool IsValidPlanetIndex(int planetIndex)
        {
            return planetIndex >= 0 && planetIndex < _session.World.Planets.Length && _session.World.Planets[planetIndex] != null;
        }

        private static bool IsValidRegion(Planet planet, int regionIndex)
        {
            return regionIndex >= 0 &&
                   regionIndex < planet.Habitat.Count &&
                   regionIndex < planet.HabitatPopulated.Count &&
                   regionIndex < planet.Improvements.Count &&
                   regionIndex < planet.OccupiedByUnit.Count &&
                   regionIndex < planet.RegionBonusRegions.Count;
        }

        private void HandleBuildingAction(TurnAction ta, Unit builder, List<string> summary)
        {
            _session.World.Planets[ta.PlanetCode].Improvements[ta.TargetReg] =
                ta.ImprovementIndex;

            builder.Status = UnitStatus.Idle;

            var improvement = _session.World.PlanetImprovements[ta.ImprovementIndex];

            string planetName = _session.World.Planets[ta.PlanetCode].Name;

            summary.Add(
                $"Your builder has finished {improvement.Name} at {planetName},\n" +
                $"it will produce {Functions.FormatYield(improvement.FoodProd, improvement.MatProd, improvement.SciProd, improvement.EnergyProd)}.\n" +
                $"{improvement.AllowedUnit} can occupy the building to increase production."
            );
        }

        private void HandleRecruitingAction(
            TurnAction ta,
            Unit selectedUnit,
            List<string> summary)
        {
            string unitName = selectedUnit.Name;
            string planetName = _session.World.Planets[ta.PlanetCode].Name;
            selectedUnit.Status = UnitStatus.Idle;

            summary.Add(
                $"A new unit of {unitName} has been recruited\n" +
                $"at {planetName} and is now ready for action!"
            );
        }

        private void HandleMovementAction(
            TurnAction ta,
            Unit selectedUnit,
            List<string> summary)
        {
            string unitName = selectedUnit.Name;
            string planetName = _session.World.Planets[ta.PlanetCode].Name;

            int targetRegion = ta.TargetReg;

            if (selectedUnit.Type == UnitTypeEnum.Explorers &&
                _session.World.Planets[ta.PlanetCode].Habitat[targetRegion] < 0)
            {
                HandleExplorerDiscovery(ta, targetRegion, planetName, summary);
            }
            else
            {
                int habitatIndex =
                    _session.World.Planets[ta.PlanetCode].Habitat[targetRegion];

                var habitat = _session.World.HabitatTypes[habitatIndex];

                summary.Add(
                    $"{unitName} has arrived at {habitat.Name} " +
                    $"(Region {targetRegion}) on {planetName}!\n" +
                    $"They are now ready to work or move again."
                );
            }
            selectedUnit.Status = UnitStatus.Idle;
        }

        private void HandleBuildingShipAction(Ship ship, List<string> messages)
        {
            string shipName = ship.Name;
            string planetName = _session.World.Planets[ship.AssignedPlanet].Name;

            ship.Status = ShipStatus.Docked;
            ship.CurrentPosition = _session.Services.Ships.GetPlanetPosition(ship.AssignedPlanet);

            messages.Add($"{ship.Name} built on {planetName}.");
        }

        private void HandleExplorerDiscovery(
            TurnAction ta,
            int targetRegion,
            string planetName,
            List<string> summary)
        {
            var planet = _session.World.Planets[ta.PlanetCode];

            int hab = planet.Habitat[targetRegion];

            planet.Habitat[targetRegion] = Math.Abs(hab);

            var habitat = _session.World.HabitatTypes[Math.Abs(hab)];

            if (Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned)
                >= habitat.PopNeeded)
            {
                summary.Add($"A new habitat {habitat.Name} has been discovered at {planetName},\nit will yield {Functions.FormatYield(habitat.FoodProd, habitat.MatProd, habitat.SciProd, habitat.EnergyProd)}.\nIt has been automatically populated with {habitat.PopNeeded} colonists\nYour explorer is now free to explore more!");
                planet.HabitatPopulated[targetRegion] = true;
            }
            else
            {
                summary.Add($"A new habitat {habitat.Name} has been discovered at {planetName},\nit would yield {Functions.FormatYield(habitat.FoodProd, habitat.MatProd, habitat.SciProd, habitat.EnergyProd)}\nif populated with {habitat.PopNeeded} colonists that are not currently available.\nYour explorer is now free to explore more!");
            }

            int regionBonusIndex =
                planet.RegionBonusRegions[targetRegion];

            if (regionBonusIndex >= 0 &&
                regionBonusIndex < _session.Services.RegionBonuses.RegionBonusTypes.Count)
            {
                var regionBonus =
                    _session.Services.RegionBonuses.RegionBonusTypes[regionBonusIndex];

                summary.Add(
                    $"A {regionBonus.Name} was discovered in the {habitat.Name} at {planetName}!" +
                    $"\nIt will provide +{regionBonus.BaseBonus} {regionBonus.BonusType} to the region's production."
                );
            }
        }

        private void ProcessShips(List<string> summary)
        {
            var shipMessages =
                _session.Services.Ships.ProcessEndTurn(_session.State.Turn);

            foreach (var msg in shipMessages)
            {
                summary.Add(msg);
            }
        }

        private void CheckRegionsPopulation(List<string> summary)
        {
            foreach (var planet in _session.World.Planets)
            {
                if (planet.IsColonyOfOther(EmpireId)) continue;

                while (planet.Population < Functions.GetPlanetPopulation(planet, PopulationAllocationType.Assigned))
                {
                    // Specialists are lost first, then regions
                    if (TryRemoveSpecialist(planet, summary))
                        continue;

                    int highestPopulatedIndex = planet.HabitatPopulated
                        .Select((populated, index) => new { populated, index })
                        .Where(x => x.populated)
                        .Select(x => x.index)
                        .DefaultIfEmpty(-1) // in case no true values are found
                        .Max();
                    if (highestPopulatedIndex < 0)
                        break; // Nothing left to unpopulate

                    Unit evicted = _session.Services.Units.UnpopulateRegion(planet, highestPopulatedIndex);
                    summary.Add($"Warning! Region {highestPopulatedIndex} ({GameData.HabitatTypes[planet.Habitat[highestPopulatedIndex]].Name}) at {planet.Name} is now unpopulated\n due to population loss.");

                    if (evicted != null)
                        summary.Add($"{evicted.Name} left region {highestPopulatedIndex} at {planet.Name} and is now idle.");
                }
            }
        }

        // Removes one specialist from the most staffed resource; on a tie, food is the last one to go
        private static bool TryRemoveSpecialist(Planet planet, List<string> summary)
        {
            ResourceType[] order = [ResourceType.Science, ResourceType.Materials, ResourceType.Energy, ResourceType.Food];
            ResourceType resource = order.MaxBy(r => planet.Specialists[(int)r]);
            if (planet.Specialists[(int)resource] == 0)
                return false;

            planet.Specialists[(int)resource]--;
            summary.Add($"Warning! A {resource} specialist at {planet.Name} has been lost due to population loss.");
            return true;
        }

        private void ProcessShortages(List<string> summary)
        {
            foreach (var planet in _session.World.Planets)
            {
                if (planet.StatusFor(EmpireId) != PlanetStatus.Owned)
                    continue;

                if (planet.Food < 0)
                {
                    int populationLoss = Functions.GetFamineLoss(planet.Population, planet.Food);
                    planet.Population -= populationLoss;
                    planet.Food = 0; // the deficit has been paid with colonists

                    summary.Add($"Food shortage at {planet.Name}! Population decreased by {populationLoss}.");
                }

                if (planet.Energy < 0)
                {
                    int energyShortage = -planet.Energy;
                    int productionLoss = (int)Math.Ceiling(energyShortage / 10.0);
                    planet.Mat = Math.Max(0, planet.Mat - productionLoss);

                    summary.Add($"Energy shortage at {planet.Name}! Material production decreased by {productionLoss}.");
                }
            }
        }

        private void CheckResearchWarnings(List<string> summary)
        {
            if (_session.Services.Technology?.CurrentResearch == -1 &&
                !_techResearchedThisTurn &&
                (_session.Services.Technology?.HasAvailableTechs() ?? false))
            {
                summary.Add(
                    "Warning! No research in progress.\n" +
                    "Visit the Tech Tree to start a new research project."
                );
            }
        }

        private string BuildSummaryText(List<string> summary)
        {
            if (summary.Count > 0)
            {
                return $"Turn {_session.State.Turn - 1} Summary:\n\n" +
                       string.Join("\n\n", summary);
            }

            return $"Turn {_session.State.Turn - 1} completed. No actions finished this turn.";
        }

        private void LogTurnToFile(string summaryText)
        {
            try
            {
                string filePath = Constants.TURN_LOG_FILE;
                string logEntry = $"{summaryText}\n\n";

                if (_session.State.Turn == 2 || !System.IO.File.Exists(filePath))
                {
                    System.IO.File.WriteAllText(filePath, logEntry);
                }
                else
                {
                    string existingContent =
                        System.IO.File.ReadAllText(filePath);

                    string newContent = logEntry + existingContent;

                    System.IO.File.WriteAllText(filePath, newContent);
                }
            }
            catch
            {
            }
        }
    }
}