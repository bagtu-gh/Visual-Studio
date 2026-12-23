namespace BroadenHorizons
{
    /// <summary>Outcome of a planet command: it worked, or the reason it was refused (ready to show to the player).</summary>
    public readonly record struct CommandResult(bool Success, string Message = null)
    {
        public static CommandResult Ok() => new CommandResult(true);
        public static CommandResult Fail(string message) => new CommandResult(false, message);
    }

    /// <summary>What a click on a destination region means for the selected unit.</summary>
    public enum UnitOrder
    {
        Build,
        Occupy,
        Explore,
        Move
    }

    /// <summary>
    /// The rules for what the player can order on a planet: recruiting, building, occupying, moving, exploring
    /// and populating regions. It has no UI: each command validates, applies the change and reports the result,
    /// and the planet screen decides what to show. Any other caller (for example the AI simulator) gets the same rules.
    /// </summary>
    public sealed class PlanetActions
    {
        public const string OnlyOneRecruitPerTurn = "Only one unit/ship can be recruited per turn on this planet";
        public const string NotEnoughResources = "The planet does not have enough resources";

        // Resolved on every use: the game can be re-created or loaded at any time
        private readonly Func<GameSession> _sessionProvider;

        public PlanetActions(Func<GameSession> sessionProvider)
        {
            _sessionProvider = sessionProvider ?? throw new ArgumentNullException(nameof(sessionProvider));
        }

        // ---------------------------------------------------------------- Recruiting

        public CommandResult CanRecruitUnit(int planetIndex, int unitTypeIndex)
        {
            GameSession s = _sessionProvider();
            if (s.State.RecruitedThisTurn[planetIndex])
                return CommandResult.Fail(OnlyOneRecruitPerTurn);

            UnitType unit = s.World.UnitTypes[unitTypeIndex];
            Planet planet = s.World.Planets[planetIndex];
            bool affordable = planet.Food >= unit.FoodCost &&
                              planet.Mat >= unit.MatCost &&
                              Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned) >= unit.PopCost;
            if (affordable) return CommandResult.Ok();

            // Never free colonists automatically: tell the player what can be done
            return Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned) < unit.PopCost
                ? CommandResult.Fail($"Not enough free colonists ({unit.PopCost} needed).\nDismiss specialists or stop production in a region.")
                : CommandResult.Fail(NotEnoughResources);
        }

        public CommandResult RecruitUnit(int planetIndex, int unitTypeIndex)
        {
            CommandResult check = CanRecruitUnit(planetIndex, unitTypeIndex);
            if (!check.Success) return check;

            GameSession s = _sessionProvider();
            s.Services.Units.RecruitUnit(planetIndex, unitTypeIndex, s.State.Turn);
            s.State.RecruitedThisTurn[planetIndex] = true;
            return CommandResult.Ok();
        }

        public CommandResult CanRecruitShip(int planetIndex, int shipTypeIndex)
        {
            GameSession s = _sessionProvider();
            if (s.State.RecruitedThisTurn[planetIndex])
                return CommandResult.Fail(OnlyOneRecruitPerTurn);

            ShipType ship = s.World.ShipTypes[shipTypeIndex];
            return s.World.Planets[planetIndex].Mat >= ship.MatCost
                ? CommandResult.Ok()
                : CommandResult.Fail(NotEnoughResources);
        }

        public CommandResult RecruitShip(int planetIndex, int shipTypeIndex)
        {
            CommandResult check = CanRecruitShip(planetIndex, shipTypeIndex);
            if (!check.Success) return check;

            GameSession s = _sessionProvider();
            s.Services.Ships.StartBuildingShip(planetIndex, s.World.ShipTypes[shipTypeIndex], s.State.Turn);
            s.State.RecruitedThisTurn[planetIndex] = true;
            return CommandResult.Ok();
        }

        // ---------------------------------------------------------------- Orders for a selected unit

        /// <summary>Decides what clicking a destination region means for this unit.</summary>
        public UnitOrder GetOrderFor(Unit unit, int region)
        {
            GameSession s = _sessionProvider();
            Planet planet = s.World.Planets[unit.Planet];
            int habitat = planet.Habitat[region];
            int improvement = planet.Improvements[region];

            if (region == unit.Region && unit.Type == UnitTypeEnum.Builders && habitat >= 0 && improvement == -1)
                return UnitOrder.Build;

            if (region == unit.Region && improvement >= 0 && planet.HabitatPopulated[region] && planet.OccupiedByUnit[region] == -1 &&
                unit.Type == s.World.PlanetImprovements[improvement].AllowedUnit)
                return UnitOrder.Occupy;

            if (unit.Type == UnitTypeEnum.Explorers && habitat < 0)
                return UnitOrder.Explore;

            return UnitOrder.Move;
        }

        /// <summary>Improvements the builder could start on this region (researched and matching the habitat).</summary>
        public List<int> GetBuildableImprovements(int planetIndex, int region)
        {
            GameSession s = _sessionProvider();
            Planet planet = s.World.Planets[planetIndex];
            HabitatTypeEnum habitat = s.World.HabitatTypes[Math.Abs(planet.Habitat[region])].Type;

            var buildable = new List<int>();
            for (int i = 0; i < s.World.PlanetImprovements.Count; i++)
            {
                PlanetImprovement improvement = s.World.PlanetImprovements[i];
                if (improvement.RequiredTech != -1 && !s.World.Technologies[improvement.RequiredTech].IsResearched) continue;
                if (improvement.AllowedHabitat != habitat) continue;
                buildable.Add(i);
            }
            return buildable;
        }

        public CommandResult CanBuildImprovement(int planetIndex, int improvementIndex)
        {
            GameSession s = _sessionProvider();
            PlanetImprovement improvement = s.World.PlanetImprovements[improvementIndex];
            return s.World.Planets[planetIndex].Mat >= improvement.MatCost
                ? CommandResult.Ok()
                : CommandResult.Fail($"You don't have {improvement.MatCost} materials for building a {improvement.Name}");
        }

        /// <summary>Pays for the improvement and puts the builder to work on it.</summary>
        public CommandResult StartBuilding(Unit builder, int region, int improvementIndex)
        {
            CommandResult check = CanBuildImprovement(builder.Planet, improvementIndex);
            if (!check.Success) return check;

            GameSession s = _sessionProvider();
            PlanetImprovement improvement = s.World.PlanetImprovements[improvementIndex];
            s.World.Planets[builder.Planet].Mat -= improvement.MatCost;
            builder.Status = UnitStatus.Busy;
            s.World.TurnActions.Add(new TurnAction
            {
                ActionTurn = s.State.Turn,
                TurnFinal = s.State.Turn + improvement.TurnsToBuild,
                PlanetCode = builder.Planet,
                ID = builder.ID,
                ActionType = ActionType.Building,
                TargetReg = region,
                ImprovementIndex = improvementIndex
            });
            return CommandResult.Ok();
        }

        /// <summary>The unit starts working the improvement of its region and stops being busy with other orders.</summary>
        public void OccupyImprovement(Unit unit, int region)
        {
            GameSession s = _sessionProvider();
            s.World.Planets[unit.Planet].OccupiedByUnit[region] = unit.ID;
            unit.Status = UnitStatus.InImprovement;
            for (int i = s.World.TurnActions.Count - 1; i >= 0; i--)
            {
                if (s.World.TurnActions[i].PlanetCode == unit.Planet && s.World.TurnActions[i].ID == unit.ID)
                    s.World.TurnActions.RemoveAt(i);
            }
        }

        public void StartExploring(Unit unit, int region)
        {
            SendUnit(unit, region, Functions.GetTurnsToExplore(region));
        }

        public void MoveUnit(Unit unit, int region)
        {
            SendUnit(unit, region, 1);
        }

        private void SendUnit(Unit unit, int region, int turns)
        {
            GameSession s = _sessionProvider();
            s.Services.Units.ReleaseOccupiedRegion(unit);   // leaving an improvement frees it
            unit.Region = region;
            unit.Status = UnitStatus.Busy;
            s.World.TurnActions.Add(new TurnAction
            {
                ActionTurn = s.State.Turn,
                TurnFinal = s.State.Turn + turns,
                PlanetCode = unit.Planet,
                ID = unit.ID,
                ActionType = ActionType.MovingOrExploring,
                TargetReg = region
            });
        }

        // ---------------------------------------------------------------- Specialists

        public CommandResult CanAddSpecialist(int planetIndex)
        {
            Planet planet = _sessionProvider().World.Planets[planetIndex];
            return Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned) >= Constants.SPECIALIST_POP
                ? CommandResult.Ok()
                : CommandResult.Fail($"A specialist needs {Constants.SPECIALIST_POP} free colonists.");
        }

        public CommandResult AddSpecialist(int planetIndex, ResourceType resource)
        {
            CommandResult check = CanAddSpecialist(planetIndex);
            if (check.Success)
                _sessionProvider().World.Planets[planetIndex].Specialists[(int)resource]++;
            return check;
        }

        public void RemoveSpecialist(int planetIndex, ResourceType resource)
        {
            int[] specialists = _sessionProvider().World.Planets[planetIndex].Specialists;
            if (specialists[(int)resource] > 0)
                specialists[(int)resource]--;
        }

        // ---------------------------------------------------------------- Populating regions

        public CommandResult CanPopulateRegion(int planetIndex, int region)
        {
            GameSession s = _sessionProvider();
            Planet planet = s.World.Planets[planetIndex];
            int needed = s.World.HabitatTypes[planet.Habitat[region]].PopNeeded;
            int free = Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned);
            return free >= needed
                ? CommandResult.Ok()
                : CommandResult.Fail($"Not enough free colonists to populate this region,\nit requires {needed} colonists but only {free} are available.");
        }

        public void SetRegionPopulated(int planetIndex, int region, bool populated)
        {
            GameSession s = _sessionProvider();
            Planet planet = s.World.Planets[planetIndex];
            if (populated)
                planet.HabitatPopulated[region] = true;
            else
                s.Services.Units.UnpopulateRegion(planet, region);   // also evicts the unit working there
        }
    }
}
