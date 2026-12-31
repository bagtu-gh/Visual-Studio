using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    /// <summary>
    /// Plays the turn of one rival empire, with the same rules and commands as the player. The decisions come
    /// from the resource simulator (Simulation/IA.cs), which stays separate so that each can change on its own.
    /// </summary>
    public sealed class OpponentAI
    {
        /// <summary>What a rival does at each difficulty. No level gets extra resources.</summary>
        private readonly record struct Skill(
            int TurnsPerPlan,        // orders are given once every this many turns
            int MaxProbes,
            int MaxColonyShips,      // colony ships it can have at once
            bool Specialists,
            bool Megaprojects,
            int ExplorersPerPlanet,
            int BuildersPerPlanet);

        private static Skill SkillFor(Difficulty difficulty) => difficulty switch
        {
            Difficulty.Easy => new Skill(3, 1, 1, false, false, 1, 1),
            Difficulty.Hard => new Skill(1, 5, 3, true, true, 3, 3),
            _ => new Skill(2, 2, 1, true, true, 1, 1)
        };

        private Skill Level => SkillFor(Game.Settings.Difficulty);
        // The human empire only has an AI in the debug auto play, where it plays without a style
        private RivalProfile Style => Me == Planet.HumanEmpire ? Balanced : RivalStyles.Profile(Game.State.Style);
        private static readonly RivalProfile Balanced = new("balanced", []);

        /// <summary>What rivals do at a difficulty, for the preferences screen.</summary>
        public static string[] Describe(Difficulty difficulty)
        {
            Skill skill = SkillFor(difficulty);
            return
            [
                skill.TurnsPerPlan == 1 ? "Give orders every turn" : $"Give orders every {skill.TurnsPerPlan} turns",
                skill.MaxColonyShips == 1 ? "One colony ship at a time" : $"Up to {skill.MaxColonyShips} colony ships at once",
                skill.Specialists ? "Use specialists" : "No specialists",
                skill.Megaprojects ? "Build megaprojects" : "No megaprojects",
                skill.BuildersPerPlanet == 1 ? "One builder per planet" : $"Up to {skill.BuildersPerPlanet} builders per planet"
            ];
        }

        private const int EnergyReserve = 20;
        // Expansion first, then production, then whatever is cheapest
        private static readonly int[] ResearchOrder = [0, 3, 13, 9, 1, 2, 4, 17, 5, 18, 14, 8, 19, 6, 15, 22, 16, 23];
        // Research methods first: more science early means reaching colonization sooner
        private static readonly int[] HardResearchOrder = [0, 2, 3, 9, 13, 1, 4, 17, 5, 18, 14, 8, 19, 6, 15, 22, 16, 23];

        private readonly Func<GameSession> _sessionProvider;
        private readonly PlanetActions _actions;
        private List<string> _log = [];
        private GameSession Game => _sessionProvider();
        private int Me => Game.State.EmpireId;

        public OpponentAI(Func<GameSession> sessionProvider)
        {
            _sessionProvider = sessionProvider;
            _actions = new PlanetActions(sessionProvider);
        }

        /// <summary>Gives this turn's orders and returns a short description of the main ones.</summary>
        public List<string> PlanTurn()
        {
            _log = [];
            // Slower rivals spread their turns so that they do not all think at once
            if ((Game.State.Turn + Me) % Level.TurnsPerPlan != 0 && Game.State.Turn > 1) return _log;

            StartResearchIfNeeded();
            if (Level.Megaprojects) StartProjectIfAffordable();

            for (int i = 0; i < Game.World.Planets.Length; i++)
            {
                if (Game.World.Planets[i].StatusFor(Me) != PlanetStatus.Owned) continue;

                // Specialists are reassigned every turn, after everything else has taken its colonists
                Array.Clear(Game.World.Planets[i].Specialists);

                LaunchShips(i);
                PopulateRegions(i);
                Recruit(i);
                OrderUnits(i);
                if (Level.Specialists) AssignSpecialists(i);
            }

            return _log;
        }

        private void StartResearchIfNeeded()
        {
            if (Game.Services.Technology.CurrentResearch != -1) return;

            // The style's technologies come first; hard rivals still open with research methods
            bool hard = Game.Settings.Difficulty == Difficulty.Hard;
            int[] order = [.. (hard ? new[] { 0, 2 } : []).Concat(Style.Research)
                .Concat(hard ? HardResearchOrder : ResearchOrder).Distinct()];
            Tech chosen = Game.World.Technologies
                .Where(t => t.CanResearchTech(Game.World.Technologies, Game.Services.Technology.GlobalScience))
                .OrderBy(t => Array.IndexOf(order, t.ID) is var rank && rank >= 0 ? rank : order.Length)
                .ThenBy(t => t.Cost)
                .FirstOrDefault();

            if (chosen == null) return;

            Game.Services.Technology.StartResearch(chosen.ID);
            _log.Add($"Researching {chosen.Name}");
        }

        // Starts the next megaproject once half of its food and materials are already in store
        private void StartProjectIfAffordable()
        {
            if (Game.State.ActiveProject >= 0) return;

            var owned = Game.World.Planets.Where(p => p.StatusFor(Me) == PlanetStatus.Owned).ToList();
            for (int i = 0; i < MegaprojectRules.All.Count; i++)
            {
                Megaproject project = MegaprojectRules.All[i];
                if (Game.State.ProjectDone[i] || !MegaprojectManager.IsUnlocked(Game.World.Technologies, i)) continue;
                if (owned.Sum(p => p.Food) < project.Food * Style.ProjectStartShare ||
                    owned.Sum(p => p.Mat) < project.Materials * Style.ProjectStartShare) return;

                Game.State.ActiveProject = i;
                _log.Add($"Started the megaproject {project.Name}");
                return;
            }
        }

        private bool IsResearched(int techId) => techId < 0 || Game.World.Technologies[techId].IsResearched;

        private int FreeColonists(Planet planet) => Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned);

        private bool HasColonyTarget() => Game.World.Planets.Any(IsColonyTarget);

        private bool IsColonyTarget(Planet planet) =>
            planet.StatusFor(Me) == PlanetStatus.Explored && !planet.IsColonyOfOther(Me);

        private void PopulateRegions(int planetIndex)
        {
            Planet planet = Game.World.Planets[planetIndex];
            bool foodNeeded = Game.Services.Production.CalculateProduction(planetIndex, ResourceType.Food) < Style.FoodSurplusWanted;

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
                    Game.Services.Production.CalculateProduction(planetIndex, ResourceType.Food) < Style.FoodSurplusWanted ? ResourceType.Food
                    : planet.Energy < EnergyReserve ? ResourceType.Energy
                    : planet.Specialists[(int)ResourceType.Materials] * Style.ScienceSpecialists <=
                      planet.Specialists[(int)ResourceType.Science] * Style.MaterialsSpecialists ? ResourceType.Materials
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

            int colonyShips = ships.Count(s => s.TypeIndex == ShipTypeEnum.ColonyShip);
            if (colonyShips < Level.MaxColonyShips + Style.ExtraColonyShips && colonyShips < Game.World.Planets.Count(IsColonyTarget) &&
                TryRecruitShip(planetIndex, ShipTypeEnum.ColonyShip))
                return;

            if (Game.World.Planets.Any(p => p.StatusFor(Me) == PlanetStatus.Unexplored) &&
                ships.Count(s => s.TypeIndex == ShipTypeEnum.Probe) < Level.MaxProbes + Style.ExtraProbes &&
                TryRecruitShip(planetIndex, ShipTypeEnum.Probe))
                return;

            var units = Game.Services.Units.GetUnitsOnPlanet(planetIndex);

            // The first explorer and builder are always worth it; more only while there is work for them
            int explorers = units.Count(u => u.Type == UnitTypeEnum.Explorers);
            if (HasUnexploredRegions(planet) && explorers < Level.ExplorersPerPlanet + Style.ExtraExplorers &&
                (explorers == 0 || planet.Habitat.Count(h => h < 0 && h != Constants.NON_EXISTING_HABTITAT) > 4 * explorers) &&
                TryRecruitUnit(planetIndex, UnitTypeEnum.Explorers))
                return;

            int builders = units.Count(u => u.Type == UnitTypeEnum.Builders);
            if (builders < Level.BuildersPerPlanet + Style.ExtraBuilders && (builders == 0 || RegionsToImprove(planetIndex) > 3 * builders) &&
                TryRecruitUnit(planetIndex, UnitTypeEnum.Builders))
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

        private int RegionsToImprove(int planetIndex)
        {
            Planet planet = Game.World.Planets[planetIndex];
            return Enumerable.Range(0, planet.Habitat.Count).Count(r => planet.Habitat[r] >= 0 && planet.HabitatPopulated[r] &&
                planet.Improvements[r] < 0 && !IsBeingBuilt(planetIndex, r) && BestImprovement(planetIndex, r) >= 0);
        }

        private bool TryRecruitShip(int planetIndex, ShipTypeEnum type)
        {
            int index = Game.World.ShipTypes.FindIndex(s => s.Type == type);
            bool started = index >= 0 && IsResearched(Game.World.ShipTypes[index].RequiredTech) &&
                           _actions.RecruitShip(planetIndex, index).Success;
            if (started)
                _log.Add($"Building a {Game.World.ShipTypes[index].Name} on {Game.World.Planets[planetIndex].Name}");
            return started;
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
                .Where(i => Game.World.Planets[i].StatusFor(Me) == PlanetStatus.Unexplored)
                .OrderBy(i => Trip(ship, planetIndex, i).Energy)
                .DefaultIfEmpty(-1)
                .First();
            if (target < 0) return;

            var (turns, energy) = Trip(ship, planetIndex, target);
            if (Game.World.Planets[planetIndex].Energy < energy) return;

            _log.Add($"Probe sent to {Game.World.Planets[target].Name}");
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
                .Where(i => IsColonyTarget(Game.World.Planets[i]) &&
                    !Game.Services.Ships.Ships.Any(s => s.TypeIndex == ShipTypeEnum.ColonyShip &&
                                                        s.Status == ShipStatus.InTransit && s.TargetPlanet == i) && Trip(ship, planetIndex, i).Energy <= origin.Energy)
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
            if (Game.Services.Ships.LaunchColonyShip(ship, target, Game.State.Turn, energy, turns).Launched)
                _log.Add($"Colony ship sent to {Game.World.Planets[target].Name}");
        }
    }
}
