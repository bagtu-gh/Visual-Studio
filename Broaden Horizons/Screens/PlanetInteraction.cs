namespace BroadenHorizons.Screens
{
    /// <summary>
    /// What the player does on the planet screen once something has been clicked: it owns the selection
    /// (unit, region, valid destinations), opens the confirmation dialogs and calls <see cref="PlanetActions"/>,
    /// which holds the rules. The screen only works out WHAT was clicked (a menu row or the region area).
    /// </summary>
    internal sealed class PlanetInteraction
    {
        private readonly BH _game;

        private int _selectedUnitId = -1;
        private int _selectedRegion = -1;
        private List<int> _possibleDestinations = [];

        public PlanetInteraction(BH game)
        {
            _game = game;
        }

        public int SelectedRegion => _selectedRegion;
        public int SelectedUnitId => _selectedUnitId;
        public List<int> PossibleDestinations => _possibleDestinations;

        public void Reset()
        {
            _selectedUnitId = -1;
            _selectedRegion = -1;
            _possibleDestinations.Clear();
        }

        private void ClearUnitSelection()
        {
            _selectedUnitId = -1;
            _selectedRegion = -1;
            _possibleDestinations.Clear();
        }

        private PlanetActions Actions => _game._planetActions;

        private void Info(string text, string title = "INFO")
        {
            _game._messageManager.Show(text, MessageType.Info, null, title);
        }

        // ================================================================ Left menu: units and ships on the planet

        public void OnUnitMenuRowClicked(int row)
        {
            int planetIndex = _game.CurrentPlanet;
            List<Unit> units = _game._unitManager.GetUnitsOnPlanet(planetIndex);
            List<Ship> ships = _game._shipManager.GetShipsOnPlanet(planetIndex);
            if (row < 0 || row >= units.Count + ships.Count) return;

            ClearUnitSelection();
            if (row < units.Count)
            {
                _selectedUnitId = units[row].ID;
                _game._unitManager.HandleUnitClicked(
                    units[row],
                    planetIndex,
                    _game.TurnActions,
                    _game.UnitTypes,
                    _game.PlanetImprovements,
                    _game.Planets[planetIndex],
                    _game.Neighbors,
                    _game.HabitatTypes,
                    ref _selectedUnitId,
                    ref _possibleDestinations,
                    _game._messageManager);
            }
            else
            {
                _game._shipManager.HandleShipClicked(ships[row - units.Count], _game.TurnActions, _game.Planets, _game._messageManager);
            }
        }

        // ================================================================ Right menu: recruitable units and ships

        /// <param name="index">Row of the menu: first the available unit types, then the available ship types.</param>
        public void OnRecruitMenuRowClicked(int index)
        {
            List<int> unitTypes = UnitManager.GetAvailableUnitTypes(_game.Techs);
            if (index >= 0 && index < unitTypes.Count)
            {
                RecruitUnitFlow(unitTypes[index]);
                return;
            }

            List<int> shipTypes = _game._shipManager.GetAvailableShipTypes();
            int firstShipRow = unitTypes.Count;
            if (index >= firstShipRow && index < firstShipRow + shipTypes.Count)
                RecruitShipFlow(shipTypes[index - firstShipRow]);
        }

        private void RecruitUnitFlow(int unitTypeIndex)
        {
            int planetIndex = _game.CurrentPlanet;
            UnitType unit = _game.UnitTypes[unitTypeIndex];

            CommandResult check = Actions.CanRecruitUnit(planetIndex, unitTypeIndex);
            if (!check.Success)
            {
                Info(check.Message);
                _game.requireMouseRelease = true;
                return;
            }

            _game._messageManager.Show($"Recruit {unit.Name}?\nIt will cost {unit.FoodCost} food, {unit.MatCost} materials\nand {unit.PopCost} population and take {unit.RecruitTurns} turns to be available", MessageType.Confirm, result =>
            {
                if (result) Actions.RecruitUnit(planetIndex, unitTypeIndex);
            }, "CONFIRMATION");
            _game.requireMouseRelease = true;
        }

        private void RecruitShipFlow(int shipTypeIndex)
        {
            int planetIndex = _game.CurrentPlanet;
            ShipType shipType = _game.Ships[shipTypeIndex];

            CommandResult check = Actions.CanRecruitShip(planetIndex, shipTypeIndex);
            if (!check.Success)
            {
                Info(check.Message);
                _game.requireMouseRelease = true;
                return;
            }

            _game._messageManager.Show($"Recruit {shipType.Name}?\nIt will cost {shipType.MatCost} materials\nand take {shipType.TurnsToBuild} turns to be available", MessageType.Confirm, result =>
            {
                if (result) Actions.RecruitShip(planetIndex, shipTypeIndex);
            }, "CONFIRMATION");
            _game.requireMouseRelease = true;
        }

        // ================================================================ Specialists

        public void OnSpecialistsClicked()
        {
            int planetIndex = _game.CurrentPlanet;
            Planet planet = _game.Planets[planetIndex];
            ClearUnitSelection();

            ResourceType[] resources = Enum.GetValues<ResourceType>();
            bool canAdd = Actions.CanAddSpecialist(planetIndex).Success;

            // First the "add" options, then the "dismiss" ones, in resource order
            List<string> options = resources.Select(r => $"Add {r} specialist (now {planet.Specialists[(int)r]})")
                .Concat(resources.Select(r => $"Dismiss {r} specialist"))
                .ToList();
            List<bool> selectable = resources.Select(_ => canAdd)
                .Concat(resources.Select(r => planet.Specialists[(int)r] > 0))
                .ToList();

            int free = Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned);
            _game._messageManager.ShowSelection($"Specialists - free colonists: {free}", options, selected =>
            {
                _game.requireMouseRelease = true;
                if (selected < 0) return; // cancelled

                ResourceType resource = resources[selected % resources.Length];
                if (selected < resources.Length) Actions.AddSpecialist(planetIndex, resource);
                else Actions.RemoveSpecialist(planetIndex, resource);
            }, selectable);
            _game.requireMouseRelease = true;
        }

        // ================================================================ The planet itself

        /// <summary>A click on the planet surface: give an order to the selected unit, or populate/unpopulate a region.</summary>
        public void OnRegionAreaClicked()
        {
            int clickedReg = Functions.GetClickedReg(_game.RegionDatas, (int)_game.mousePos.X, (int)_game.mousePos.Y);
            Planet planet = _game.Planets[_game.CurrentPlanet];
            if (_selectedUnitId != -1)
            {
                // The gold region outline marks a region selected for population
                // management. Once a unit is selected, region clicks are order
                // targets, so let the destination highlighting show the order state.
                _selectedRegion = -1;
                OrderSelectedUnit(clickedReg);
            }
            else
            {
                _selectedRegion = (clickedReg != -1 && planet.Habitat[clickedReg] >= 0) ? clickedReg : -1;
                TogglePopulation(clickedReg);
            }
        }

        // ---------------------------------------------------------------- Orders for the selected unit

        private void OrderSelectedUnit(int clickedReg)
        {
            if (clickedReg == -1 || !_possibleDestinations.Contains(clickedReg))
            {
                ClearUnitSelection();
                return;
            }

            Unit unit = _game._unitManager.GetUnitById(_selectedUnitId);
            if (unit == null || unit.Planet != _game.CurrentPlanet)
            {
                ClearUnitSelection();
                return;
            }

            switch (Actions.GetOrderFor(unit, clickedReg))
            {
                case UnitOrder.Build: BuildImprovementFlow(unit, clickedReg); break;
                case UnitOrder.Occupy: OccupyFlow(unit, clickedReg); break;
                case UnitOrder.Explore: ExploreFlow(unit, clickedReg); break;
                default: MoveFlow(unit, clickedReg); break;
            }
        }

        private void BuildImprovementFlow(Unit builder, int region)
        {
            int planetIndex = _game.CurrentPlanet;
            string habitatName = _game.HabitatTypes[Math.Abs(_game.Planets[planetIndex].Habitat[region])].Name;
            List<int> options = Actions.GetBuildableImprovements(planetIndex, region);

            if (options.Count == 0)
            {
                Info($"No improvement available for {habitatName}");
                _game.requireMouseRelease = true;
            }
            else if (options.Count == 1)
            {
                // Only one choice: go straight to the confirmation, which describes the improvement in full
                int improvementIndex = options[0];
                PlanetImprovement improvement = _game.PlanetImprovements[improvementIndex];

                CommandResult check = Actions.CanBuildImprovement(planetIndex, improvementIndex);
                if (!check.Success)
                {
                    Info(check.Message);
                    _game.requireMouseRelease = true;
                    return;
                }

                _game._messageManager.Show($"Build {improvement.Name}? It will take {improvement.TurnsToBuild} turns to complete\nand it will cost {improvement.MatCost} materials.\nUpon completion, it will yield {Functions.FormatYield(improvement.FoodProd, improvement.MatProd, improvement.SciProd, improvement.EnergyProd)}", MessageType.Confirm, result =>
                {
                    if (result) StartBuilding(builder, region, improvementIndex, $"Started building {improvement.Name} on {habitatName}\nit will be available on turn {_game.State.Turn + improvement.TurnsToBuild}.");
                });
                _game.requireMouseRelease = true;
            }
            else
            {
                List<string> optionStrings = [.. options.Select(idx =>
                {
                    PlanetImprovement improvement = _game.PlanetImprovements[idx];
                    string yield = Functions.FormatYield(
                        improvement.FoodProd, improvement.MatProd, improvement.SciProd, improvement.EnergyProd);
                    return $"{improvement.Name} (Cost: {improvement.MatCost} mat, Turns: {improvement.TurnsToBuild}, {yield})";
                })];

                _game._messageManager.ShowSelection($"Choose improvement to build on {habitatName}:", optionStrings, selectedIndex =>
                {
                    if (selectedIndex < 0) return; // cancelled

                    int improvementIndex = options[selectedIndex];
                    PlanetImprovement improvement = _game.PlanetImprovements[improvementIndex];

                    CommandResult check = Actions.CanBuildImprovement(planetIndex, improvementIndex);
                    if (!check.Success)
                    {
                        Info(check.Message);
                        _game.requireMouseRelease = true;
                        return;
                    }

                    _game._messageManager.Show($"Build {improvement.Name}? It will take {improvement.TurnsToBuild} turns to complete.\nUpon completion, it will yield {Functions.FormatYield(improvement.FoodProd, improvement.MatProd, improvement.SciProd, improvement.EnergyProd)}.", MessageType.Confirm, confirmResult =>
                    {
                        if (confirmResult) StartBuilding(builder, region, improvementIndex, $"Started building {improvement.Name} on {habitatName},\nit will cost {improvement.MatCost} materials and take {improvement.TurnsToBuild} turns.\nUpon completion, it will yield {Functions.FormatYield(improvement.FoodProd, improvement.MatProd, improvement.SciProd, improvement.EnergyProd)}");
                    }, "CONFIRMATION");
                    _game.requireMouseRelease = true;
                });
                _game.requireMouseRelease = true;
            }
        }

        private void StartBuilding(Unit builder, int region, int improvementIndex, string startedMessage)
        {
            CommandResult result = Actions.StartBuilding(builder, region, improvementIndex);
            Info(result.Success ? startedMessage : result.Message);
            if (result.Success) ClearUnitSelection();
        }

        private void OccupyFlow(Unit unit, int region)
        {
            PlanetImprovement improvement = _game.PlanetImprovements[_game.Planets[_game.CurrentPlanet].Improvements[region]];
            UnitType unitType = GameData.UnitTypesByType[unit.Type];

            _game._messageManager.Show($"Occupy {improvement.Name}?\nIt will provide extra {Functions.FormatYield(unitType.ExtraFoodProd, unitType.ExtraMatProd, unitType.ExtraSciProd, unitType.ExtraEnergyProd)}.\nThe unit will keep consuming its maintenance.", MessageType.Confirm, result =>
            {
                if (result)
                {
                    Actions.OccupyImprovement(unit, region);
                    _possibleDestinations.Clear();
                    Info($"Occupied {improvement.Name} with {unitType.Name},\ngaining extra {Functions.FormatYield(unitType.ExtraFoodProd, unitType.ExtraMatProd, unitType.ExtraSciProd, unitType.ExtraEnergyProd)}.\nThe unit will keep consuming its maintenance.");
                }
            }, "CONFIRMATION");
            _possibleDestinations.Clear();
            _game.requireMouseRelease = true;
        }

        private void ExploreFlow(Unit unit, int region)
        {
            int turns = Functions.GetTurnsToExplore(region);
            _game._messageManager.Show($"Do you want to explore region {region}? It will take {turns} turns.", MessageType.Confirm, result =>
            {
                if (result)
                {
                    Actions.StartExploring(unit, region);
                    Info($"Exploring a new region, it will be available on turn {turns + _game.State.Turn}");
                    ClearUnitSelection();
                }
            }, "CONFIRMATION");
            _game.requireMouseRelease = true;
        }

        private void MoveFlow(Unit unit, int region)
        {
            Planet planet = _game.Planets[_game.CurrentPlanet];
            bool leavesImprovement = unit.Status == UnitStatus.InImprovement &&
                unit.Region >= 0 && unit.Region < planet.Improvements.Count &&
                planet.Improvements[unit.Region] >= 0;
            string message = leavesImprovement
                ? $"Move {unit.Name} to region {region} will make it\nleave the improvement {_game.PlanetImprovements[planet.Improvements[unit.Region]].Name}. Are you sure?"
                : $"Move to region {region}?";

            _game._messageManager.Show(message, MessageType.Confirm, result =>
            {
                if (result)
                {
                    Actions.MoveUnit(unit, region);
                    ClearUnitSelection();
                }
            }, leavesImprovement ? "WARNING" : "CONFIRMATION", leavesImprovement);
            _game.requireMouseRelease = true;
        }

        // ---------------------------------------------------------------- Populating regions

        private void TogglePopulation(int clickedReg)
        {
            int planetIndex = _game.CurrentPlanet;
            Planet planet = _game.Planets[planetIndex];
            if (clickedReg == -1 || planet.Habitat[clickedReg] < 0) return;

            _game.tooltipText = "";
            int popNeeded = GameData.HabitatTypes[planet.Habitat[clickedReg]].PopNeeded;

            if (planet.HabitatPopulated[clickedReg])
            {
                // Warn before confirming if a unit is going to be evicted
                Unit occupant = _game._unitManager.GetUnitById(planet.OccupiedByUnit[clickedReg]);
                string evictionWarning = occupant != null ? $"\n{occupant.Name} will leave the region and become idle." : "";

                _game._messageManager.Show($"Do you want to stop production in region {clickedReg}?\nThis will free up {popNeeded} colonists.{evictionWarning}", MessageType.Confirm, result =>
                {
                    if (result) Actions.SetRegionPopulated(planetIndex, clickedReg, false);
                    _selectedRegion = -1;
                }, "CONFIRMATION");
                _game.requireMouseRelease = true;
                return;
            }

            CommandResult check = Actions.CanPopulateRegion(planetIndex, clickedReg);
            if (check.Success)
            {
                _game._messageManager.Show($"Do you want to start production in region {clickedReg}?\nThis will assign {popNeeded} colonists to this region.", MessageType.Confirm, result =>
                {
                    if (result) Actions.SetRegionPopulated(planetIndex, clickedReg, true);
                    _selectedRegion = -1;
                }, "CONFIRMATION");
            }
            else
            {
                Info(check.Message, "WARNING");
            }
            _game.requireMouseRelease = true;
        }
    }
}
