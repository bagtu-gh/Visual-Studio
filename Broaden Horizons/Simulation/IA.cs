using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    /// <summary>State of the empire at the end of a simulated turn.</summary>
    public sealed record SimulationSample(
        int Turn, int Planets, int Population, int Food, int Materials, int Energy,
        int FoodPerTurn, int MaterialsPerTurn, int SciencePerTurn, int EnergyPerTurn,
        int Improvements, int Technologies, int Score, int Megaprojects);

    public sealed class SimulationReport
    {
        private const int ReportStep = 10;

        public Difficulty Difficulty { get; init; }
        public List<SimulationSample> Samples { get; } = [];
        public string CsvPath { get; private set; }

        public void SaveCsv(string path)
        {
            var csv = new StringBuilder("turn;planets;population;food;materials;energy;food_turn;materials_turn;science_turn;energy_turn;improvements;technologies;score;megaprojects\n");
            foreach (SimulationSample s in Samples)
                csv.AppendLine($"{s.Turn};{s.Planets};{s.Population};{s.Food};{s.Materials};{s.Energy};{s.FoodPerTurn};{s.MaterialsPerTurn};{s.SciencePerTurn};{s.EnergyPerTurn};{s.Improvements};{s.Technologies};{s.Score};{s.Megaprojects}");

            try
            {
                File.WriteAllText(path, csv.ToString());
                CsvPath = path;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                CsvPath = null; // the report on screen is still available
            }
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"AI SIMULATION: {Samples.Count} turns, {Difficulty}");
            sb.AppendLine("Stored resources, with production per turn in brackets");
            sb.AppendLine();

            foreach (SimulationSample s in Samples.Where(s => s.Turn % ReportStep == 0 || s == Samples[^1]))
            {
                sb.AppendLine($"Turn {s.Turn}: score {s.Score} | planets {s.Planets} | population {s.Population} | improvements {s.Improvements} | techs {s.Technologies} | megaprojects {s.Megaprojects}");
                sb.AppendLine($"    Food {s.Food} ({s.FoodPerTurn:+0;-0;0}) | Materials {s.Materials} ({s.MaterialsPerTurn:+0;-0;0}) | Energy {s.Energy} ({s.EnergyPerTurn:+0;-0;0}) | Science ({s.SciencePerTurn:+0;-0;0})");
            }

            sb.AppendLine();
            sb.AppendLine("Victory targets for this difficulty:");
            foreach (int limit in ScoreRules.TurnLimits)
            {
                int target = ScoreRules.TargetScore(Difficulty, limit);
                SimulationSample reached = Samples.FirstOrDefault(s => s.Score >= target);
                string result = reached != null ? $"reached at turn {reached.Turn}"
                    : $"not reached in {Samples.Count} turns";
                sb.AppendLine($"    {limit} turn game, {target} points: {result}");
            }

            if (CsvPath != null)
            {
                sb.AppendLine();
                sb.AppendLine("Every turn saved in:");
                sb.AppendLine(CsvPath);
            }

            return sb.ToString().TrimEnd();
        }
    }

    /// <summary>
    /// Developer tool that plays a new game by itself. It only issues the orders a player can give and resolves turns with the
    /// real rules, so the figures follow any change in the game. It does not use freighters or terraformers.
    /// </summary>
    public sealed class AdvancedAISimulator
    {
        private const int FoodSurplusWanted = 4;
        private const int EnergyReserve = 20;
        private const int MaxProbes = 3;

        // Expansion first, then production, then whatever is cheapest
        private static readonly int[] ResearchOrder = [0, 3, 13, 9, 1, 2, 4, 17, 5, 18, 14, 8, 19, 6, 15, 22, 16, 23];

        private readonly ISimulationContext _context;
        private readonly PlanetActions _actions;
        private GameSession Game => _context.Session;

        public AdvancedAISimulator(ISimulationContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _actions = new PlanetActions(() => _context.Session);
        }

        /// <summary>Starts a new game with the current settings and plays it for the given number of turns.</summary>
        public SimulationReport RunSimulation(int turns)
        {
            if (turns <= 0)
                throw new ArgumentOutOfRangeException(nameof(turns), "Simulation must run for at least one turn.");

            _context.ResetForSimulation();
            Game.Services.Messages?.Dismiss();

            // No victory or defeat while simulating: the report says when each target would have been reached
            int turnLimit = Game.Settings.TurnLimit;
            Game.Settings.TurnLimit = 0;

            var report = new SimulationReport { Difficulty = Game.Settings.Difficulty };
            try
            {
                for (int i = 0; i < turns; i++)
                {
                    PlanTurn();
                    Game.Services.EndTurn.ResolveTurn();
                    Game.Services.Messages?.Dismiss();
                    report.Samples.Add(TakeSample());
                }
            }
            finally
            {
                Game.Settings.TurnLimit = turnLimit;
            }

            report.SaveCsv(Path.Combine(Constants.DATA_DIRECTORY, $"simulation_{turns}.csv"));
            return report;
        }

        private SimulationSample TakeSample()
        {
            var owned = Game.World.Planets.Where(p => p.Status == PlanetStatus.Owned).ToList();
            int PerTurn(ResourceType type) => Game.Services.Production.CalculateProduction(-1, type);

            return new SimulationSample(
                Game.State.Turn - 1,
                owned.Count,
                owned.Sum(p => p.Population),
                owned.Sum(p => p.Food),
                owned.Sum(p => p.Mat),
                owned.Sum(p => p.Energy),
                PerTurn(ResourceType.Food),
                PerTurn(ResourceType.Materials),
                PerTurn(ResourceType.Science),
                PerTurn(ResourceType.Energy),
                owned.Sum(p => p.Improvements.Count(i => i >= 0)),
                Game.World.Technologies.Count(t => t.IsResearched),
                ScoreBreakdown.Calculate(Game.World.Planets, Game.World.Technologies, Game.State).Total,
                Game.State.ProjectDone.Count(done => done));
        }

        // ---------------------------------------------------------------- Planning

        private void PlanTurn()
        {
            StartResearchIfNeeded();
            StartProjectIfAffordable();

            for (int i = 0; i < Game.World.Planets.Length; i++)
            {
                if (Game.World.Planets[i].Status != PlanetStatus.Owned) continue;

                // Specialists are reassigned every turn, after everything else has taken its colonists
                Array.Clear(Game.World.Planets[i].Specialists);

                LaunchShips(i);
                PopulateRegions(i);
                Recruit(i);
                OrderUnits(i);
                AssignSpecialists(i);
                Game.Services.Messages?.Dismiss();
            }
        }

        private void StartResearchIfNeeded()
        {
            if (Game.Services.Technology.CurrentResearch != -1) return;

            Tech chosen = Game.World.Technologies
                .Where(t => t.CanResearchTech(Game.World.Technologies, Game.Services.Technology.GlobalScience))
                .OrderBy(t => Array.IndexOf(ResearchOrder, t.ID) is var rank && rank >= 0 ? rank : ResearchOrder.Length)
                .ThenBy(t => t.Cost)
                .FirstOrDefault();

            if (chosen == null) return;

            Game.Services.Technology.HandleTechClick(chosen.ID);
            Game.Services.Messages.Dismiss(true); // answer "yes" to the confirmation
        }

        // Starts the next megaproject once half of its food and materials are already in store
        private void StartProjectIfAffordable()
        {
            if (Game.State.ActiveProject >= 0) return;

            var owned = Game.World.Planets.Where(p => p.Status == PlanetStatus.Owned).ToList();
            for (int i = 0; i < MegaprojectRules.All.Count; i++)
            {
                Megaproject project = MegaprojectRules.All[i];
                if (Game.State.ProjectDone[i] || !MegaprojectManager.IsUnlocked(Game.World.Technologies, i)) continue;
                if (owned.Sum(p => p.Food) < project.Food / 2 || owned.Sum(p => p.Mat) < project.Materials / 2) return;

                Game.State.ActiveProject = i;
                return;
            }
        }

        private bool IsResearched(int techId) => techId < 0 || Game.World.Technologies[techId].IsResearched;

        private int FreeColonists(Planet planet) => Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned);

        private bool HasColonyTarget() => Game.World.Planets.Any(p => p.Status == PlanetStatus.Explored);

        private void PopulateRegions(int planetIndex)
        {
            Planet planet = Game.World.Planets[planetIndex];
            bool foodNeeded = Game.Services.Production.CalculateProduction(planetIndex, ResourceType.Food) < FoodSurplusWanted;

            var candidates = Enumerable.Range(0, Constants.MAX_PLANET_DIMENS + 1)
                .Where(r => planet.Habitat[r] >= 0 && !planet.HabitatPopulated[r])
                .OrderByDescending(r => ScoreRegion(planet, r, foodNeeded))
                .ToList();

            foreach (int region in candidates)
            {
                if (_actions.CanPopulateRegion(planetIndex, region).Success)
                    _actions.SetRegionPopulated(planetIndex, region, true);
            }
        }

        private int ScoreRegion(Planet planet, int region, bool foodNeeded)
        {
            HabitatType habitat = Game.World.HabitatTypes[planet.Habitat[region]];
            int score = habitat.FoodProd * (foodNeeded ? 8 : 3) + habitat.MatProd * 3 + habitat.SciProd * 2 + habitat.EnergyProd * 3;
            return planet.Improvements[region] >= 0 ? score + 10 : score;
        }

        private void AssignSpecialists(int planetIndex)
        {
            Planet planet = Game.World.Planets[planetIndex];
            while (_actions.CanAddSpecialist(planetIndex).Success)
            {
                ResourceType wanted =
                    Game.Services.Production.CalculateProduction(planetIndex, ResourceType.Food) < FoodSurplusWanted ? ResourceType.Food
                    : planet.Energy < EnergyReserve ? ResourceType.Energy
                    : planet.Specialists[(int)ResourceType.Materials] <= planet.Specialists[(int)ResourceType.Science] ? ResourceType.Materials
                    : ResourceType.Science;
                _actions.AddSpecialist(planetIndex, wanted);
            }
        }

        // ---------------------------------------------------------------- Recruiting

        private void Recruit(int planetIndex)
        {
            if (Game.State.RecruitedThisTurn[planetIndex]) return;

            Planet planet = Game.World.Planets[planetIndex];
            var ships = Game.Services.Ships.Ships;

            if (HasColonyTarget() && ships.All(s => s.TypeIndex != ShipTypeEnum.ColonyShip) &&
                TryRecruitShip(planetIndex, ShipTypeEnum.ColonyShip))
                return;

            if (Game.World.Planets.Any(p => p.Status == PlanetStatus.Unexplored) &&
                ships.Count(s => s.TypeIndex == ShipTypeEnum.Probe) < MaxProbes &&
                TryRecruitShip(planetIndex, ShipTypeEnum.Probe))
                return;

            var units = Game.Services.Units.GetUnitsOnPlanet(planetIndex);

            if (HasUnexploredRegions(planet) && units.All(u => u.Type != UnitTypeEnum.Explorers) &&
                TryRecruitUnit(planetIndex, UnitTypeEnum.Explorers))
                return;

            if (units.All(u => u.Type != UnitTypeEnum.Builders) && TryRecruitUnit(planetIndex, UnitTypeEnum.Builders))
                return;

            // A worker for an improvement that nobody in the planet can staff
            var waiting = StaffableRegions(planet)
                .Select(r => Game.World.PlanetImprovements[planet.Improvements[r]].AllowedUnit)
                .GroupBy(type => type);

            foreach (var group in waiting)
            {
                int available = units.Count(u => u.Type == group.Key && u.Status != UnitStatus.InImprovement);
                if (available < group.Count() && TryRecruitUnit(planetIndex, group.Key))
                    return;
            }
        }

        private bool TryRecruitShip(int planetIndex, ShipTypeEnum type)
        {
            int index = Game.World.ShipTypes.FindIndex(s => s.Type == type);
            return index >= 0 && IsResearched(Game.World.ShipTypes[index].RequiredTech) &&
                   _actions.RecruitShip(planetIndex, index).Success;
        }

        private bool TryRecruitUnit(int planetIndex, UnitTypeEnum type)
        {
            int index = Game.World.UnitTypes.FindIndex(u => u.Type == type);
            return index >= 0 && IsResearched(Game.World.UnitTypes[index].RequiredTech) &&
                   _actions.RecruitUnit(planetIndex, index).Success;
        }

        // ---------------------------------------------------------------- Units

        private void OrderUnits(int planetIndex)
        {
            Planet planet = Game.World.Planets[planetIndex];
            var claimed = new HashSet<int>(); // regions already chosen for a unit this turn

            foreach (Unit unit in Game.Services.Units.GetUnitsOnPlanet(planetIndex).Where(u => u.Status == UnitStatus.Idle).ToList())
            {
                if (unit.Type == UnitTypeEnum.Explorers)
                    OrderExplorer(unit, planet, claimed);
                else if (unit.Type == UnitTypeEnum.Builders)
                    OrderBuilder(unit, planet, claimed);
                else
                    OrderWorker(unit, planet, claimed);
            }
        }

        private void OrderExplorer(Unit unit, Planet planet, HashSet<int> claimed)
        {
            var path = FindPath(planet, unit.Region, r => planet.Habitat[r] < 0 && !claimed.Contains(r), throughUnexplored: false);
            if (path == null) return;

            int step = path.Value.Step;
            claimed.Add(path.Value.Goal);
            if (planet.Habitat[step] < 0)
                _actions.StartExploring(unit, step);
            else
                _actions.MoveUnit(unit, step);
        }

        private void OrderBuilder(Unit unit, Planet planet, HashSet<int> claimed)
        {
            bool CanBuildAt(int r) => planet.Habitat[r] >= 0 && planet.HabitatPopulated[r] && planet.Improvements[r] < 0 &&
                !claimed.Contains(r) && !IsBeingBuilt(unit.Planet, r) && BestImprovement(unit.Planet, r) >= 0;

            var path = CanBuildAt(unit.Region) ? (unit.Region, unit.Region) : FindPath(planet, unit.Region, CanBuildAt, throughUnexplored: false);
            if (path == null) return;

            var (step, goal) = path.Value;
            claimed.Add(goal);
            if (step == unit.Region)
                _actions.StartBuilding(unit, step, BestImprovement(unit.Planet, step));
            else
                _actions.MoveUnit(unit, step);
        }

        private void OrderWorker(Unit unit, Planet planet, HashSet<int> claimed)
        {
            bool Suits(int r) => !claimed.Contains(r) && planet.HabitatPopulated[r] && planet.Improvements[r] >= 0 &&
                planet.OccupiedByUnit[r] < 0 && Game.World.PlanetImprovements[planet.Improvements[r]].AllowedUnit == unit.Type;

            var path = Suits(unit.Region) ? (unit.Region, unit.Region) : FindPath(planet, unit.Region, Suits, throughUnexplored: false);
            if (path == null) return;

            var (step, goal) = path.Value;
            claimed.Add(goal);
            if (step == unit.Region)
                _actions.OccupyImprovement(unit, step);
            else
                _actions.MoveUnit(unit, step);
        }

        private bool IsBeingBuilt(int planetIndex, int region) => Game.World.TurnActions.Any(a =>
            a.ActionType == ActionType.Building && a.PlanetCode == planetIndex && a.TargetReg == region);

        /// <summary>Most useful improvement that can be paid for, or -1.</summary>
        private int BestImprovement(int planetIndex, int region)
        {
            Planet planet = Game.World.Planets[planetIndex];
            bool energyNeeded = planet.Energy < EnergyReserve ||
                                Game.Services.Production.CalculateProduction(planetIndex, ResourceType.Energy) <= 0;

            int Score(int i)
            {
                PlanetImprovement improvement = Game.World.PlanetImprovements[i];
                return improvement.FoodProd * 4 + improvement.MatProd * 4 + improvement.SciProd * 3 +
                       improvement.EnergyProd * (energyNeeded ? 8 : 2);
            }

            // Materials for a colony ship are not spent while there is somewhere to send it
            int reserve = HasColonyTarget() && IsResearched(Game.World.ShipTypes[1].RequiredTech) &&
                          Game.Services.Ships.Ships.All(s => s.TypeIndex != ShipTypeEnum.ColonyShip)
                ? Game.World.ShipTypes[1].MatCost
                : 0;

            return _actions.GetBuildableImprovements(planetIndex, region)
                .Where(i => planet.Mat - Game.World.PlanetImprovements[i].MatCost >= reserve && Score(i) > 0)
                .OrderByDescending(Score)
                .DefaultIfEmpty(-1)
                .First();
        }

        private static bool HasUnexploredRegions(Planet planet) =>
            planet.Habitat.Any(h => h < 0 && h != Constants.NON_EXISTING_HABTITAT);

        private static IEnumerable<int> StaffableRegions(Planet planet) =>
            Enumerable.Range(0, Constants.MAX_PLANET_DIMENS + 1)
                .Where(r => planet.HabitatPopulated[r] && planet.Improvements[r] >= 0 && planet.OccupiedByUnit[r] < 0);

        /// <summary>Breadth first search: the nearest region that matches and the first move towards it.</summary>
        private (int Step, int Goal)? FindPath(Planet planet, int start, Func<int, bool> isGoal, bool throughUnexplored)
        {
            var firstStep = new Dictionary<int, int> { [start] = start };
            var queue = new Queue<int>();
            queue.Enqueue(start);

            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                for (int i = 0; i < Constants.HEX_NEIGHBOR_COUNT; i++)
                {
                    int next = Game.World.Neighbors[current * Constants.HEX_NEIGHBOR_COUNT + i];
                    if (next < 0 || next > Constants.MAX_PLANET_DIMENS || firstStep.ContainsKey(next) ||
                        planet.Habitat[next] == Constants.NON_EXISTING_HABTITAT)
                        continue;

                    firstStep[next] = current == start ? next : firstStep[current];
                    if (isGoal(next)) return (firstStep[next], next);
                    if (throughUnexplored || planet.Habitat[next] >= 0) queue.Enqueue(next);
                }
            }

            return null;
        }

        // ---------------------------------------------------------------- Ships

        private void LaunchShips(int planetIndex)
        {
            foreach (Ship ship in Game.Services.Ships.GetShipsOnPlanet(planetIndex).Where(s => s.Status == ShipStatus.Docked).ToList())
            {
                if (ship.TypeIndex == ShipTypeEnum.Probe)
                    TryLaunchProbe(planetIndex, ship);
                else if (ship.TypeIndex == ShipTypeEnum.ColonyShip)
                    TryLaunchColony(planetIndex, ship);
                Game.Services.Messages?.Dismiss();
            }
        }

        private (int Turns, int Energy) Trip(Ship ship, int from, int to)
        {
            ShipType type = GameData.ShipTypesByType[ship.TypeIndex];
            Planet origin = Game.World.Planets[from], target = Game.World.Planets[to];
            float distance = Vector2.Distance(new Vector2(origin.XPos, origin.YPos), new Vector2(target.XPos, target.YPos));
            int turns = Math.Max(1, (int)Math.Ceiling(distance / type.Speed));
            return (turns, turns * type.EnergyperTurn);
        }

        private void TryLaunchProbe(int planetIndex, Ship ship)
        {
            int target = Enumerable.Range(0, Game.World.Planets.Length)
                .Where(i => Game.World.Planets[i].Status == PlanetStatus.Unexplored)
                .OrderBy(i => Trip(ship, planetIndex, i).Energy)
                .DefaultIfEmpty(-1)
                .First();
            if (target < 0) return;

            var (turns, energy) = Trip(ship, planetIndex, target);
            if (Game.World.Planets[planetIndex].Energy < energy) return;

            Game.Services.Ships.LaunchProbeShip(ship, new LaunchData
            {
                Turn = Game.State.Turn,
                TurnsNeeded = turns,
                EnergyNeeded = energy,
                TargetPlanet = target
            });
        }

        private void TryLaunchColony(int planetIndex, Ship ship)
        {
            Planet origin = Game.World.Planets[planetIndex];
            if (origin.Food < Constants.COLONY_FOOD_CARGO || origin.Mat < Constants.COLONY_MATERIAL_CARGO) return;

            // Best affordable destination: temperate and large
            int target = Enumerable.Range(0, Game.World.Planets.Length)
                .Where(i => Game.World.Planets[i].Status == PlanetStatus.Explored && Trip(ship, planetIndex, i).Energy <= origin.Energy)
                .OrderByDescending(i => Game.World.Planets[i].Dimens * 2 - Math.Abs(28 - Game.World.Planets[i].Temperature))
                .DefaultIfEmpty(-1)
                .First();
            if (target < 0) return;

            // Stop regions, last ones first, until the colonists are free
            for (int r = Constants.MAX_PLANET_DIMENS; r > 0 && FreeColonists(origin) < Constants.COLONY_POPULATION_COST; r--)
            {
                if (origin.HabitatPopulated[r])
                    _actions.SetRegionPopulated(planetIndex, r, false);
            }
            if (FreeColonists(origin) < Constants.COLONY_POPULATION_COST) return;

            var (turns, energy) = Trip(ship, planetIndex, target);
            Game.Services.Ships.LaunchColonyShip(ship, target, Game.State.Turn, energy, turns);
        }
    }
}
