using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    public class SimulationReport
    {
        public int StartTurn { get; set; }
        public int EndTurn { get; set; }
        public int OwnedPlanets { get; set; }
        public int ExploredPlanets { get; set; }
        public int TotalPopulation { get; set; }
        public int TotalFood { get; set; }
        public int TotalMaterials { get; set; }
        public int TotalEnergy { get; set; }
        public int GlobalScience { get; set; }
        public List<string> Log { get; } = [];

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Simulation turns {StartTurn} -> {EndTurn}");
            sb.AppendLine($"Owned: {OwnedPlanets} | Explored: {ExploredPlanets} | Population: {TotalPopulation}");
            sb.AppendLine($"Food: {TotalFood} | Materials: {TotalMaterials} | Energy: {TotalEnergy} | Science: {GlobalScience}");

            if (Log.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Recent AI actions:");
                foreach (string line in Log)
                    sb.AppendLine(line);
            }

            return sb.ToString();
        }
    }

    public class AdvancedAISimulator
    {
        private const int FoodReserve = 20;
        private const int EnergyReserve = 12;
        private const int MaterialReserve = 30;

        private readonly ISimulationContext _context;
        private GameSession Game => _context.Session;
        private readonly Random _rand;
        private readonly bool _writeConsole;
        private SimulationReport _report;
        private bool _techResearchedThisTurn;

        public AdvancedAISimulator(ISimulationContext context, int? seed = null, bool writeConsole = true)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _rand = seed.HasValue ? new Random(seed.Value) : new Random();
            _writeConsole = writeConsole;
        }

        public SimulationReport RunSimulation(int turns)
        {
            if (turns <= 0)
                throw new ArgumentOutOfRangeException(nameof(turns), "Simulation must run for at least one turn.");

            EnsurePlayableGame();

            _report = new SimulationReport { StartTurn = Game.State.Turn };
            Log("=== AI SIMULATION START ===");

            for (int i = 0; i < turns; i++)
            {
                PlanTurn();
                ProcessTurn();
                CaptureStats();
            }

            Log("=== AI SIMULATION END ===");
            if (_writeConsole)
            {
                Console.WriteLine(_report.ToString());
                Game.Services.Messages?.Dismiss();
                Game.Services.Messages?.Show(_report.ToString(), MessageType.Info, null, "AI SIMULATION");
            }
            return _report;
        }

        private void EnsurePlayableGame()
        {
            bool missingManagers =
                Game.Services.Ships == null ||
                Game.Services.Units == null ||
                Game.Services.Production == null ||
                Game.Services.Technology == null ||
                Game.World.Planets == null ||
                Game.World.Planets.Length == 0;

            bool noOwnedPlanet =
                Game.World.Planets == null ||
                !Game.World.Planets.Any(p => p != null && p.Status == PlanetStatus.Owned);

            if (missingManagers || noOwnedPlanet)
            {
                _context.ResetForSimulation();
                Game.Services.Messages?.Dismiss();
            }
        }

        private void PlanTurn()
        {
            StartResearchIfNeeded();

            for (int planetId = 0; planetId < Game.World.Planets.Length; planetId++)
            {
                Planet planet = Game.World.Planets[planetId];
                if (planet == null || planet.Status != PlanetStatus.Owned)
                    continue;

                PopulateUsefulRegions(planetId);
                MoveExplorersOnPlanet(planetId);
                AssignWorkersToImprovements(planetId);
                BuildImprovementIfPossible(planetId);
                LaunchAvailableShips(planetId);
                RecruitOrBuildIfPossible(planetId);
            }
        }

        private void StartResearchIfNeeded()
        {
            if (Game.Services.Technology.CurrentResearch != -1)
                return;

            Tech chosen = Game.World.Technologies
                .Where(t => t.CanResearchTech(Game.World.Technologies, Game.Services.Technology.GlobalScience))
                .OrderBy(t => GetResearchPriority(t.ID))
                .ThenBy(t => t.Cost)
                .FirstOrDefault();

            if (chosen == null)
                return;

            chosen.IsInProgress = true;
            Game.Services.Technology.CurrentResearch = chosen.ID;
            Game.Services.Technology.GlobalScience -= chosen.MinScience;
            Log($"Turn {Game.State.Turn}: researching {chosen.Name}");
        }

        private static int GetResearchPriority(int techId)
        {
            int[] pathToColonies = [0, 3, 9, 1, 2, 4, 13, 5, 6, 8, 15, 16, 14];
            int index = Array.IndexOf(pathToColonies, techId);
            return index >= 0 ? index : 100 + techId;
        }

        private void PopulateUsefulRegions(int planetId)
        {
            Planet planet = Game.World.Planets[planetId];
            PlanetNeeds needs = GetPlanetNeeds(planetId);

            foreach (int region in GetExploredRegions(planet)
                         .Where(r => !planet.HabitatPopulated[r])
                         .OrderByDescending(r => ScoreHabitatForNeeds(planet.Habitat[r], needs))
                         .ThenBy(r => Game.World.HabitatTypes[planet.Habitat[r]].PopNeeded))
            {
                int popNeeded = Game.World.HabitatTypes[planet.Habitat[region]].PopNeeded;
                if (Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned) < popNeeded)
                    continue;

                if (ShouldReserveColonistsForColony(planetId, popNeeded))
                    continue;

                planet.HabitatPopulated[region] = true;
                Log($"Turn {Game.State.Turn}: populated {planet.Name} region {region}");
                return;
            }
        }

        private void MoveExplorersOnPlanet(int planetId)
        {
            Planet planet = Game.World.Planets[planetId];
            foreach (Unit explorer in Game.Services.Units.GetUnitsOnPlanet(planetId)
                         .Where(u => u.Type == UnitTypeEnum.Explorers && u.Status == UnitStatus.Idle))
            {
                int target = FindNeighborRegion(planet, explorer.Region, unexplored: true);
                if (target < 0)
                    target = FindNeighborRegion(planet, explorer.Region, unexplored: false);

                if (target < 0)
                    continue;

                explorer.Region = target;
                explorer.Status = UnitStatus.Busy;
                Game.World.TurnActions.Add(new TurnAction
                {
                    ActionTurn = Game.State.Turn,
                    TurnFinal = Game.State.Turn + (planet.Habitat[target] < 0 ? Functions.GetTurnsToExplore(target) : 1),
                    PlanetCode = planetId,
                    ID = explorer.ID,
                    ActionType = ActionType.MovingOrExploring,
                    TargetReg = target
                });

                Log($"Turn {Game.State.Turn}: explorer sent to {planet.Name} region {target}");
                return;
            }
        }

        private int FindNeighborRegion(Planet planet, int currentRegion, bool unexplored)
        {
            var candidates = new List<int>();
            for (int i = 0; i < Constants.HEX_NEIGHBOR_COUNT; i++)
            {
                int neighbor = Game.World.Neighbors[currentRegion * Constants.HEX_NEIGHBOR_COUNT + i];
                if (neighbor < 0 || neighbor > Constants.MAX_PLANET_DIMENS)
                    continue;

                bool isUnexplored = planet.Habitat[neighbor] < 0;
                bool isRealRegion = planet.Habitat[neighbor] != Constants.NON_EXISTING_HABTITAT;
                if (unexplored == isUnexplored && isRealRegion)
                    candidates.Add(neighbor);
            }

            return candidates.Count == 0 ? -1 : candidates[_rand.Next(candidates.Count)];
        }

        private void BuildImprovementIfPossible(int planetId)
        {
            Planet planet = Game.World.Planets[planetId];
            if (planet.Mat < MaterialReserve || IsPlanetBuilding(planetId) || ShouldSaveMaterialsForColonyShip(planetId))
                return;

            PlanetNeeds needs = GetPlanetNeeds(planetId);
            var bestBuild = GetBuildCandidates(planet, needs)
                .OrderByDescending(candidate => candidate.Score)
                .ThenBy(candidate => Game.World.PlanetImprovements[candidate.ImprovementIndex].MatCost)
                .DefaultIfEmpty(new BuildCandidate(-1, -1, 0))
                .FirstOrDefault();

            if (bestBuild.ImprovementIndex < 0)
                return;

            PlanetImprovement improvement = Game.World.PlanetImprovements[bestBuild.ImprovementIndex];
            planet.Mat -= improvement.MatCost;
            Game.World.TurnActions.Add(new TurnAction
            {
                ActionTurn = Game.State.Turn,
                TurnFinal = Game.State.Turn + improvement.TurnsToBuild,
                PlanetCode = planetId,
                ID = -1,
                ActionType = ActionType.Building,
                TargetReg = bestBuild.Region,
                ImprovementIndex = bestBuild.ImprovementIndex
            });

            Log($"Turn {Game.State.Turn}: building {improvement.Name} on {planet.Name}");
        }

        private IEnumerable<BuildCandidate> GetBuildCandidates(Planet planet, PlanetNeeds needs)
        {
            for (int region = 0; region <= Constants.MAX_PLANET_DIMENS; region++)
            {
                if (planet.Habitat[region] < 0 || planet.Improvements[region] != -1)
                    continue;

                HabitatTypeEnum habitatType = Game.World.HabitatTypes[planet.Habitat[region]].Type;

                foreach (var candidate in Game.World.PlanetImprovements
                             .Select((improvement, index) => new BuildCandidate(region, index, ScoreImprovement(improvement, needs, planet.HabitatPopulated[region]))))
                {
                    PlanetImprovement improvement = Game.World.PlanetImprovements[candidate.ImprovementIndex];
                    if (improvement.AllowedHabitat != habitatType ||
                        improvement.MatCost > planet.Mat ||
                        improvement.RequiredTech != -1 && !Game.World.Technologies[improvement.RequiredTech].IsResearched ||
                        candidate.Score <= 0)
                    {
                        continue;
                    }

                    yield return candidate;
                }
            }
        }

        private bool IsPlanetBuilding(int planetId)
        {
            return Game.World.TurnActions.Any(ta =>
                ta.PlanetCode == planetId &&
                (ta.ActionType == ActionType.Building || ta.ActionType == ActionType.BuildingShip || ta.ActionType == ActionType.RecruitingUnit));
        }

        private void LaunchAvailableShips(int planetId)
        {
            foreach (Ship ship in Game.Services.Ships.GetShipsOnPlanet(planetId).Where(s => s.Status == ShipStatus.Docked).ToList())
            {
                if (ship.TypeIndex == ShipTypeEnum.Probe && TryLaunchProbe(planetId, ship))
                    return;

                if (ship.TypeIndex == ShipTypeEnum.ColonyShip && TryLaunchColony(planetId, ship))
                    return;
            }
        }

        private bool TryLaunchProbe(int planetId, Ship ship)
        {
            var target = Game.World.Planets
                .Select((planet, index) => new { planet, index })
                .Where(x => x.index != planetId && x.planet != null && x.planet.Status == PlanetStatus.Unexplored)
                .OrderBy(x => Vector2.Distance(GetPlanetPos(planetId), GetPlanetPos(x.index)))
                .FirstOrDefault();

            if (target == null)
                return false;

            int turns = GetTravelTurns(ship.TypeIndex, planetId, target.index);
            int energy = turns * GameData.ShipTypesByType[ship.TypeIndex].EnergyperTurn;   // one-way: probes are single use

            if (Game.World.Planets[planetId].Energy < energy)
                return false;

            Game.Services.Ships.LaunchProbeShip(ship, new LaunchData
            {
                Turn = Game.State.Turn,
                TurnsNeeded = turns,
                EnergyNeeded = energy,
                TargetPlanet = target.index
            });
            Game.Services.Messages?.Dismiss();
            Log($"Turn {Game.State.Turn}: probe launched to {target.planet.Name}");
            return true;
        }

        private bool TryLaunchColony(int planetId, Ship ship)
        {
            Planet origin = Game.World.Planets[planetId];
            if (origin.Food < Constants.COLONY_FOOD_CARGO ||
                origin.Mat < Constants.COLONY_MATERIAL_CARGO)
            {
                return false;
            }

            var target = Game.World.Planets
                .Select((planet, index) => new { planet, index })
                .Where(x => x.index != planetId && x.planet != null && x.planet.Status == PlanetStatus.Explored)
                .OrderByDescending(x => ScorePlanetForColonization(x.planet))
                .ThenBy(x => Vector2.Distance(GetPlanetPos(planetId), GetPlanetPos(x.index)))
                .FirstOrDefault();

            if (target == null)
                return false;

            FreePopulationForColony(planetId);
            if (Functions.GetPlanetPopulation(origin, PopulationAllocationType.Unassigned) < Constants.COLONY_POPULATION_COST)
                return false;

            int turns = GetTravelTurns(ship.TypeIndex, planetId, target.index);
            int energy = turns * GameData.ShipTypesByType[ship.TypeIndex].EnergyperTurn;
            if (origin.Energy < energy)
                return false;

            Game.Services.Ships.LaunchColonyShip(ship, target.index, Game.State.Turn, energy, turns);
            Game.Services.Messages?.Dismiss();
            Log($"Turn {Game.State.Turn}: colony ship launched to {target.planet.Name}");
            return true;
        }

        private void RecruitOrBuildIfPossible(int planetId)
        {
            if (Game.State.RecruitedThisTurn[planetId] || IsPlanetBuilding(planetId))
                return;

            Planet planet = Game.World.Planets[planetId];
            PlanetNeeds needs = GetPlanetNeeds(planetId);

            if (NeedsColonyShip() && CanBuildShip(planetId, ShipTypeEnum.ColonyShip))
            {
                BuildShip(planetId, ShipTypeEnum.ColonyShip);
                return;
            }

            if (NeedsProbe() && CanBuildShip(planetId, ShipTypeEnum.Probe))
            {
                BuildShip(planetId, ShipTypeEnum.Probe);
                return;
            }

            UnitTypeEnum? neededWorker = FindNeededWorkerType(planetId, needs);
            if (neededWorker.HasValue && CanRecruitUnit(planet, neededWorker.Value))
            {
                UnitTypeEnum workerType = neededWorker.Value;
                Game.Services.Units.RecruitUnit(planetId, workerType, Game.State.Turn);
                Game.State.RecruitedThisTurn[planetId] = true;
                Log($"Turn {Game.State.Turn}: recruiting {GameData.UnitTypesByType[workerType].Name} on {planet.Name}");
                return;
            }

            UnitTypeEnum explorerType = UnitTypeEnum.Explorers;
            int desiredExplorers = HasUnexploredRegions(planet) ? 2 : 1;
            if (CanRecruitUnit(planet, explorerType) &&
                Game.Services.Units.GetUnitsOnPlanet(planetId).Count(u => u.Type == UnitTypeEnum.Explorers) < desiredExplorers)
            {
                Game.Services.Units.RecruitUnit(planetId, explorerType, Game.State.Turn);
                Game.State.RecruitedThisTurn[planetId] = true;
                Log($"Turn {Game.State.Turn}: recruiting explorer on {planet.Name}");
            }
        }

        private bool NeedsColonyShip()
        {
            bool hasExploredTarget = Game.World.Planets.Any(p => p != null && p.Status == PlanetStatus.Explored);
            bool hasColonyShip = Game.Services.Ships.Ships.Any(s => s.TypeIndex == ShipTypeEnum.ColonyShip);
            return hasExploredTarget && !hasColonyShip;
        }

        private bool NeedsProbe()
        {
            bool hasUnexploredTarget = Game.World.Planets.Any(p => p != null && p.Status == PlanetStatus.Unexplored);
            int probes = Game.Services.Ships.Ships.Count(s => s.TypeIndex == ShipTypeEnum.Probe);
            int desiredProbes = Game.World.Planets.Count(p => p != null && p.Status == PlanetStatus.Owned) + 1;
            return hasUnexploredTarget && probes < Math.Min(3, desiredProbes);
        }

        private bool CanBuildShip(int planetId, ShipTypeEnum type)
        {
            ShipType shipType = GameData.ShipTypesByType[type];
            return (shipType.RequiredTech == -1 || Game.World.Technologies[shipType.RequiredTech].IsResearched) &&
                   Game.World.Planets[planetId].Mat >= shipType.MatCost;
        }

        private bool ShouldSaveMaterialsForColonyShip(int planetId)
        {
            if (!NeedsColonyShip())
                return false;

            ShipType colonyShip = GameData.ShipTypesByType[ShipTypeEnum.ColonyShip];
            bool hasTech = colonyShip.RequiredTech == -1 || Game.World.Technologies[colonyShip.RequiredTech].IsResearched;
            return hasTech && Game.World.Planets[planetId].Mat < colonyShip.MatCost;
        }

        private bool ShouldReserveColonistsForColony(int planetId, int populationNeeded)
        {
            if (!HasExploredColonizationTarget())
                return false;

            ShipType colonyShip = GameData.ShipTypesByType[ShipTypeEnum.ColonyShip];
            bool canBuildOrHasColonyShip =
                colonyShip.RequiredTech == -1 ||
                Game.World.Technologies[colonyShip.RequiredTech].IsResearched ||
                Game.Services.Ships.Ships.Any(s => s.TypeIndex == ShipTypeEnum.ColonyShip);

            if (!canBuildOrHasColonyShip)
                return false;

            int freePopulationAfterAssignment = Functions.GetPlanetPopulation(Game.World.Planets[planetId], PopulationAllocationType.Unassigned) - populationNeeded;
            return freePopulationAfterAssignment < Constants.COLONY_POPULATION_COST;
        }

        private bool HasExploredColonizationTarget()
        {
            return Game.World.Planets.Any(p => p != null && p.Status == PlanetStatus.Explored);
        }

        private void FreePopulationForColony(int planetId)
        {
            Planet planet = Game.World.Planets[planetId];
            PlanetNeeds needs = GetPlanetNeeds(planetId);

            while (Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned) < Constants.COLONY_POPULATION_COST)
            {
                int region = Enumerable.Range(1, Constants.MAX_PLANET_DIMENS)
                    .Where(r => planet.HabitatPopulated[r])
                    .OrderBy(r => ScoreHabitatForNeeds(planet.Habitat[r], needs))
                    .FirstOrDefault(-1);

                if (region < 0)
                    return;

                ReleaseWorkerFromRegion(planet, region);
                planet.HabitatPopulated[region] = false;
                Log($"Turn {Game.State.Turn}: freed colonists from {planet.Name} region {region} for colony launch");
            }
        }

        private void ReleaseWorkerFromRegion(Planet planet, int region)
        {
            int occupiedUnitId = planet.OccupiedByUnit[region];
            if (occupiedUnitId < 0)
                return;

            Unit unit = Game.Services.Units.GetUnitById(occupiedUnitId);
            if (unit != null)
                unit.Status = UnitStatus.Idle;

            planet.OccupiedByUnit[region] = -1;
        }

        private void BuildShip(int planetId, ShipTypeEnum type)
        {
            ShipType shipType = GameData.ShipTypesByType[type];
            Game.Services.Ships.StartBuildingShip(planetId, shipType, Game.State.Turn);
            Game.State.RecruitedThisTurn[planetId] = true;
            Log($"Turn {Game.State.Turn}: building {shipType.Name} on {Game.World.Planets[planetId].Name}");
        }

        private bool CanRecruitUnit(Planet planet, UnitTypeEnum unitType)
        {
            UnitType unitData = GameData.UnitTypesByType[unitType];
            return (unitData.RequiredTech == -1 || Game.World.Technologies[unitData.RequiredTech].IsResearched) &&
                   planet.Food >= unitData.FoodCost &&
                   planet.Mat >= unitData.MatCost &&
                   Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned) >= unitData.PopCost;
        }

        private void AssignWorkersToImprovements(int planetId)
        {
            Planet planet = Game.World.Planets[planetId];
            PlanetNeeds needs = GetPlanetNeeds(planetId);

            foreach (Unit unit in Game.Services.Units.GetUnitsOnPlanet(planetId)
                         .Where(u => u.Status == UnitStatus.Idle && u.Type != UnitTypeEnum.Explorers)
                         .OrderByDescending(u => ScoreUnitForNeeds(GameData.UnitTypesByType[u.Type], needs)))
            {
                int bestRegion = Enumerable.Range(0, Constants.MAX_PLANET_DIMENS + 1)
                    .Where(region => planet.HabitatPopulated[region])
                    .Where(region => planet.Improvements[region] >= 0)
                    .Where(region => planet.OccupiedByUnit[region] == -1)
                    .Where(region => Game.World.PlanetImprovements[planet.Improvements[region]].AllowedUnit == unit.Type)
                    .OrderByDescending(region => ScoreImprovement(Game.World.PlanetImprovements[planet.Improvements[region]], needs, true))
                    .FirstOrDefault(-1);

                if (bestRegion < 0)
                    continue;

                planet.OccupiedByUnit[bestRegion] = unit.ID;
                unit.Region = bestRegion;
                unit.Status = UnitStatus.InImprovement;
                Log($"Turn {Game.State.Turn}: assigned {unit.Name} to {planet.Name} region {bestRegion}");
            }
        }

        private UnitTypeEnum? FindNeededWorkerType(int planetId, PlanetNeeds needs)
        {
            Planet planet = Game.World.Planets[planetId];
            var idleAndAssigned = Game.Services.Units.GetUnitsOnPlanet(planetId)
                .Where(u => u.Status == UnitStatus.Idle || u.Status == UnitStatus.InImprovement)
                .Select(u => u.Type)
                .ToList();

            return Enumerable.Range(0, Constants.MAX_PLANET_DIMENS + 1)
                .Where(region => planet.HabitatPopulated[region])
                .Where(region => planet.Improvements[region] >= 0)
                .Where(region => planet.OccupiedByUnit[region] == -1)
                .Select(region => Game.World.PlanetImprovements[planet.Improvements[region]].AllowedUnit)
                .Distinct()
                .Where(type => !idleAndAssigned.Contains(type))
                .Where(type => CanRecruitUnit(planet, type))
                .OrderByDescending(type => ScoreUnitForNeeds(GameData.UnitTypesByType[type], needs))
                .Select(type => (UnitTypeEnum?)type)
                .FirstOrDefault();
        }

        private void ProcessTurn()
        {
            Game.State.AdvanceTurn();

            for (int i = 0; i < Game.State.RecruitedThisTurn.Length; i++)
                Game.State.RecruitedThisTurn[i] = false;

            ApplyProduction();

            var summary = new List<string>();
            ProcessResearch(summary);
            ProcessTurnActions(summary);
            ProcessShips(summary);
            CheckResearchWarnings(summary);
            if (Game.Settings.EventsEnabled)
                Game.Services.Events?.TryTriggerEvent(summary);
            ProcessShortages(summary);
            CheckRegionPopulation(summary);

            string summaryText = BuildSummaryText(summary);
            Log(summaryText);
            LogTurnToFile(summaryText);
        }

        private void ApplyProduction()
        {
            for (int p = 0; p < Game.World.Planets.Length; p++)
            {
                Planet planet = Game.World.Planets[p];
                if (planet == null || planet.Status != PlanetStatus.Owned)
                    continue;

                ProductionBreakdown production = Game.Services.Production.CalculateProduction(p);
                planet.Food += production.Food;
                planet.Mat += production.Materials;
                planet.Energy += production.Energy;

                int foodDelta = Game.Services.Production.CalculateProduction(p, ResourceType.Food);
                planet.Population += Functions.CalculatePopulationChange(planet, foodDelta);
            }
        }

        private void ProcessResearch(List<string> summary)
        {
            int scienceProduced = Game.Services.Production.CalculateProduction(-1, ResourceType.Science);
            Game.Services.Technology.ProcessTurnResearch(scienceProduced, summary, out _techResearchedThisTurn);
        }

        private void ProcessTurnActions(List<string> summary)
        {
            for (int i = Game.World.TurnActions.Count - 1; i >= 0; i--)
            {
                TurnAction action = Game.World.TurnActions[i];
                if (Game.State.Turn < action.TurnFinal)
                    continue;

                switch (action.ActionType)
                {
                    case ActionType.Building:
                        Game.World.Planets[action.PlanetCode].Improvements[action.TargetReg] = action.ImprovementIndex;
                        PlanetImprovement improvement = Game.World.PlanetImprovements[action.ImprovementIndex];
                        summary.Add(
                            $"Your builder has finished {improvement.Name} at {Game.World.Planets[action.PlanetCode].Name},\n" +
                            $"it will produce {improvement.FoodProd} food, " +
                            $"{improvement.MatProd} materials, " +
                            $"{improvement.SciProd} science,\n" +
                            $"a {improvement.AllowedUnit} can occupy the building to increase production."
                        );
                        break;

                    case ActionType.RecruitingUnit:
                        Unit recruited = Game.Services.Units.GetUnitById(action.ID);
                        if (recruited != null)
                        {
                            recruited.Status = UnitStatus.Idle;
                            summary.Add(
                                $"A new unit of {recruited.Name} has been recruited\n" +
                                $"at {Game.World.Planets[action.PlanetCode].Name} and is now ready for action!"
                            );
                        }
                        break;

                    case ActionType.MovingOrExploring:
                        CompleteUnitMovement(action, summary);
                        break;

                    case ActionType.BuildingShip:
                        Ship ship = Game.Services.Ships.GetShipById(action.ID);
                        if (ship != null)
                        {
                            ship.Status = ShipStatus.Docked;
                            ship.CurrentPosition = Game.Services.Ships.GetPlanetPosition(ship.AssignedPlanet);
                            summary.Add($"{ship.Name} built on {Game.World.Planets[ship.AssignedPlanet].Name}.");
                        }
                        break;
                }

                Game.World.TurnActions.RemoveAt(i);
            }
        }

        private void CompleteUnitMovement(TurnAction action, List<string> summary)
        {
            Unit unit = Game.Services.Units.GetUnitById(action.ID);
            if (unit == null)
                return;

            Planet planet = Game.World.Planets[action.PlanetCode];
            int region = action.TargetReg;

            if (unit.Type == UnitTypeEnum.Explorers && planet.Habitat[region] < 0)
            {
                int habitatIndex = Math.Abs(planet.Habitat[region]);
                planet.Habitat[region] = habitatIndex;
                HabitatType habitat = Game.World.HabitatTypes[habitatIndex];

                if (Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned) >= habitat.PopNeeded &&
                    !ShouldReserveColonistsForColony(action.PlanetCode, habitat.PopNeeded))
                {
                    planet.HabitatPopulated[region] = true;
                    summary.Add($"A new habitat {habitat.Name} has been discovered at {planet.Name},\nit will yield {habitat.FoodProd} food, {habitat.MatProd} materials, and {habitat.SciProd} science.\nIt has been automatically populated with {habitat.PopNeeded} colonists\nYour explorer is now free to explore more!");
                }
                else
                {
                    summary.Add($"A new habitat {habitat.Name} has been discovered at {planet.Name},\nit would yield {habitat.FoodProd} food, {habitat.MatProd} materials, and {habitat.SciProd} science\nif populated with {habitat.PopNeeded} colonists that are not currently available.\nYour explorer is now free to explore more!");
                }

                int regionBonusIndex = planet.RegionBonusRegions[region];
                if (regionBonusIndex >= 0)
                {
                    var regionBonus = Game.Services.RegionBonuses.RegionBonusTypes[regionBonusIndex];
                    summary.Add(
                        $"A {regionBonus.Name} was discovered in the {habitat.Name} at {planet.Name}!" +
                        $"\nIt will provide +{regionBonus.BaseBonus} {regionBonus.BonusType} to the region's production."
                    );
                }
            }
            else
            {
                int habitatIndex = planet.Habitat[region];
                HabitatType habitat = Game.World.HabitatTypes[habitatIndex];

                summary.Add(
                    $"{unit.Name} has arrived at {habitat.Name} " +
                    $"(Region {region}) on {planet.Name}!\n" +
                    $"They are now ready to work or move again."
                );
            }

            unit.Region = region;
            unit.Status = UnitStatus.Idle;
        }

        private void ProcessShips(List<string> summary)
        {
            summary.AddRange(Game.Services.Ships.ProcessEndTurn(Game.State.Turn));
        }

        private void ProcessShortages(List<string> summary)
        {
            foreach (Planet planet in Game.World.Planets.Where(p => p != null && p.Status == PlanetStatus.Owned))
            {
                if (planet.Food < 0)
                {
                    int foodShortage = -planet.Food;
                    int populationLoss = (int)Math.Ceiling(foodShortage / 10.0);
                    planet.Population = Math.Max(0, planet.Population - populationLoss);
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

        private void CheckRegionPopulation(List<string> summary)
        {
            foreach (Planet planet in Game.World.Planets.Where(p => p != null && p.Status == PlanetStatus.Owned))
            {
                while (planet.Population < Functions.GetPlanetPopulation(planet, PopulationAllocationType.Assigned))
                {
                    int region = planet.HabitatPopulated
                        .Select((populated, index) => new { populated, index })
                        .Where(x => x.populated)
                        .Select(x => x.index)
                        .DefaultIfEmpty(-1)
                        .Max();

                    if (region < 0)
                        break;

                    ReleaseWorkerFromRegion(planet, region);
                    planet.HabitatPopulated[region] = false;
                    summary.Add($"Warning! Region {region} ({GameData.HabitatTypes[planet.Habitat[region]].Name}) at {planet.Name} is now unpopulated\n due to population loss.");
                }
            }
        }

        private void CheckResearchWarnings(List<string> summary)
        {
            if (Game.Services.Technology?.CurrentResearch == -1 &&
                !_techResearchedThisTurn &&
                (Game.Services.Technology?.HasAvailableTechs() ?? false))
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
                return $"Turn {Game.State.Turn - 1} Summary:\n\n" +
                       string.Join("\n\n", summary);
            }

            return $"Turn {Game.State.Turn - 1} completed. No actions finished this turn.";
        }

        private void LogTurnToFile(string summaryText)
        {
            try
            {
                string filePath = Constants.TURN_LOG_FILE;
                string logEntry = $"{summaryText}\n\n";

                if (Game.State.Turn == 2 || !System.IO.File.Exists(filePath))
                {
                    System.IO.File.WriteAllText(filePath, logEntry);
                    return;
                }

                string existingContent = System.IO.File.ReadAllText(filePath);
                System.IO.File.WriteAllText(filePath, logEntry + existingContent);
            }
            catch
            {
            }
        }

        private void CaptureStats()
        {
            _report.EndTurn = Game.State.Turn;
            _report.OwnedPlanets = Game.World.Planets.Count(p => p != null && p.Status == PlanetStatus.Owned);
            _report.ExploredPlanets = Game.World.Planets.Count(p => p != null && p.Status != PlanetStatus.Unexplored);
            _report.TotalPopulation = Game.World.Planets.Sum(p => p?.Population ?? 0);
            _report.TotalFood = Game.World.Planets.Sum(p => p?.Food ?? 0);
            _report.TotalMaterials = Game.World.Planets.Sum(p => p?.Mat ?? 0);
            _report.TotalEnergy = Game.World.Planets.Sum(p => p?.Energy ?? 0);
            _report.GlobalScience = Game.Services.Technology.GlobalScience;
        }

        private IEnumerable<int> GetExploredRegions(Planet planet)
        {
            for (int i = 0; i <= Constants.MAX_PLANET_DIMENS; i++)
            {
                if (planet.Habitat[i] >= 0)
                    yield return i;
            }
        }

        private int GetTravelTurns(ShipTypeEnum shipType, int origin, int target)
        {
            float distance = Vector2.Distance(GetPlanetPos(origin), GetPlanetPos(target));
            int speed = GameData.ShipTypesByType[shipType].Speed;
            return Math.Max(1, (int)Math.Ceiling(distance / speed));
        }

        private Vector2 GetPlanetPos(int id)
        {
            Planet planet = Game.World.Planets[id];
            return new Vector2(planet.XPos, planet.YPos);
        }

        private static int ScoreHabitat(int habitatIndex)
        {
            HabitatType habitat = GameData.HabitatTypes[Math.Abs(habitatIndex)];
            return habitat.FoodProd * 3 + habitat.MatProd * 2 + habitat.SciProd + habitat.EnergyProd;
        }

        private PlanetNeeds GetPlanetNeeds(int planetId)
        {
            ProductionBreakdown production = Game.Services.Production.CalculateProduction(planetId);
            Planet planet = Game.World.Planets[planetId];

            bool needsExpansionScience = !Game.World.Technologies[9].IsResearched;

            return new PlanetNeeds(
                Food: production.Food < 0 || planet.Food < FoodReserve,
                Materials: production.Materials < 0 || planet.Mat < MaterialReserve,
                Energy: production.Energy < 0 || planet.Energy < EnergyReserve,
                Science: needsExpansionScience || Game.Services.Technology.CurrentResearch >= 0);
        }

        private static int ScoreHabitatForNeeds(int habitatIndex, PlanetNeeds needs)
        {
            HabitatType habitat = GameData.HabitatTypes[Math.Abs(habitatIndex)];
            int score = ScoreHabitat(habitatIndex);

            if (needs.Food)
                score += habitat.FoodProd * 5;
            if (needs.Materials)
                score += habitat.MatProd * 4;
            if (needs.Energy)
                score += habitat.EnergyProd * 6;
            if (needs.Science)
                score += habitat.SciProd * 3;

            score -= habitat.PopNeeded / 10;
            return score;
        }

        private static int ScoreImprovement(PlanetImprovement improvement, PlanetNeeds needs, bool isPopulated)
        {
            int score =
                improvement.FoodProd * (needs.Food ? 8 : 3) +
                improvement.MatProd * (needs.Materials ? 7 : 4) +
                improvement.EnergyProd * (needs.Energy ? 9 : 2) +
                improvement.SciProd * (needs.Science ? 6 : 2);

            if (!isPopulated)
                score -= 4;

            return score;
        }

        private static int ScoreUnitForNeeds(UnitType unitType, PlanetNeeds needs)
        {
            return
                unitType.ExtraFoodProd * (needs.Food ? 8 : 3) +
                unitType.ExtraMatProd * (needs.Materials ? 7 : 4) +
                unitType.ExtraSciProd * (needs.Science ? 6 : 2) +
                unitType.ExtraEnergyProd * (needs.Energy ? 9 : 2) -
                unitType.FoodMaint * 2 -
                unitType.MatMaint * 2;
        }

        private static bool HasUnexploredRegions(Planet planet)
        {
            return planet.Habitat.Any(h => h < 0 && h != Constants.NON_EXISTING_HABTITAT);
        }

        private static int ScorePlanetForColonization(Planet planet)
        {
            int temperatureScore = 100 - Math.Abs(28 - planet.Temperature);
            int sizeScore = planet.Dimens * 2;
            return temperatureScore + sizeScore;
        }

        private readonly record struct PlanetNeeds(bool Food, bool Materials, bool Energy, bool Science);

        private readonly record struct BuildCandidate(int Region, int ImprovementIndex, int Score);

        private void Log(string message)
        {
            _report?.Log.Add(message);
            if (_writeConsole)
                Console.WriteLine("[AI] " + message);
        }
    }
}
