using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using System.Linq;
using MonoGame.Extended.BitmapFonts;
using System.Collections.Generic;

namespace BroadenHorizons.Screens
{
    public class PlanetScreen
    {
        private readonly BH _game;
        private bool showRegionNumber = true;
        private int SelectedUnitID = -1;
        private int SelectedRegion = -1;
        private List<int> PossibleDestinations = [];
        private List<int> availableUnitIndices = [];
        private List<int> availableImprovementIndices = [];

        public PlanetScreen(BH game)
        {
            _game = game;
        }

        /// <summary>Clears unit/region selection (called when a game is started or loaded).</summary>
        public void ResetSelection()
        {
            SelectedUnitID = -1;
            SelectedRegion = -1;
            PossibleDestinations.Clear();
            availableUnitIndices.Clear();
            availableImprovementIndices.Clear();
        }

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            if (_game.requireMouseRelease)
            {
                if (mouse.LeftButton == ButtonState.Released)
                {
                    _game.requireMouseRelease = false;
                }
            }
            else
            {
                // Tooltip handling for resources and regions
                _game.tooltipText = "";

                // Handle top bar tooltips
                if (_game._topBar.HandleTopBarTooltips(TopBarRenderer.TopBarMode.Planet, _game.mousePos, _game.State.Turn, _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction, _game._productionManager.GetProductionTooltip, null, GetPopulationTooltip, _game.CurrentPlanet, out string tt, out Vector2 tp))
                {
                    _game.tooltipText = tt;
                }
                else
                {
                    // Check for mouseover on explored regions
                    int clickedReg = Functions.GetClickedReg(_game.RegionDatas, (int)_game.mousePos.X, (int)_game.mousePos.Y);
                    if (clickedReg != -1 && _game.Planets[_game.CurrentPlanet].Habitat[clickedReg] >= 0)
                    {
                        _game.tooltipText = _game._productionManager.GetRegTooltip(_game.CurrentPlanet, clickedReg);
                    }
                }

                if (keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape))
                {
                    _game.CurrentState = BH.GameState.GalaxyMap;
                    _game.CurrentPlanet = -1;
                    SelectedUnitID = -1;
                    SelectedRegion = -1;
                    PossibleDestinations.Clear();
                    availableImprovementIndices.Clear();
                }

                if (keyboard.IsKeyDown(Keys.Tab) && !_game.WasKeyDown(Keys.Tab))
                {
                    showRegionNumber = !showRegionNumber;
                }

                if (mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released)
                {
                    List<Unit> unitsOnPlanet = _game._unitManager.GetUnitsOnPlanet(_game.CurrentPlanet);
                    List<Ship> shipsOnPlanet = _game._shipManager.GetShipsOnPlanet(_game.CurrentPlanet);
                    //Available menu clicked
                    if (mouse.X >= Constants.UNIT_MENU_X && mouse.X <= Constants.UNIT_MENU_ROW_HEIGHT + Constants.UNIT_MENU_X - Constants.UNIT_MENU_PADDING)
                    {
                        //Unit or ship clicked
                        int totalUnits = unitsOnPlanet.Count;
                        int totalShips = shipsOnPlanet.Count;
                        for (int i = 0; i < totalUnits + totalShips; i++)
                        {
                            if (mouse.Y >= Constants.UNIT_MENU_START_Y + Constants.UNIT_MENU_ROW_HEIGHT * i && mouse.Y <= Constants.UNIT_MENU_START_Y + Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING + Constants.UNIT_MENU_ROW_HEIGHT * i)
                            {
                                //Unit clicked
                                if (i < totalUnits)
                                {
                                    SelectedUnitID = -1;
                                    PossibleDestinations.Clear();
                                    SelectedUnitID = unitsOnPlanet[i].ID;
                                    _game._unitManager.HandleUnitClicked(
                                        unitsOnPlanet[i],
                                        _game.CurrentPlanet,
                                        _game.TurnActions,
                                        _game.UnitTypes,
                                        _game.PlanetImprovements,
                                        _game.Planets[_game.CurrentPlanet],
                                        _game.Neighbors,
                                        _game.HabitatTypes,
                                        ref SelectedUnitID,
                                        ref PossibleDestinations,
                                        _game._messageManager
                                    );
                                    break;
                                }
                                else //Ship clicked
                                {
                                    SelectedUnitID = -1;
                                    PossibleDestinations.Clear();
                                    Ship ship = shipsOnPlanet[i - totalUnits];
                                    _game._shipManager.HandleShipClicked(
                                        ship,
                                        _game.TurnActions,
                                        _game.Planets,
                                        _game._messageManager
                                    );
                                }
                            }
                        }
                    }
                    //Recruit menu clicked
                    else if (mouse.X >= Constants.RECRUIT_MENU_X && mouse.X <= Constants.RECRUIT_MENU_X + 200 && _game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned)
                    {
                        if (mouse.Y < Constants.UNIT_MENU_START_Y)
                            return;
                        int index = (mouse.Y - Constants.UNIT_MENU_START_Y) / Constants.UNIT_MENU_ROW_HEIGHT;
                        //Available units to recruit
                        availableUnitIndices.Clear();
                        availableUnitIndices = UnitManager.GetAvailableUnitTypes(_game.Techs);

                        if (index >= 0 && index < availableUnitIndices.Count)
                        {
                            int unitIndex = availableUnitIndices[index];
                            UnitType unit = _game.UnitTypes[unitIndex];
                            if (_game.hasRecruitedThisTurn[_game.CurrentPlanet])
                            {
                                _game._messageManager.Show("Only one unit/ship can be recruited per turn on this planet", MessageType.Info, null, "INFO");
                            }
                            else if (_game.Planets[_game.CurrentPlanet].Food >= unit.FoodCost &&
                                     _game.Planets[_game.CurrentPlanet].Mat >= unit.MatCost &&
                                     Functions.GetPlanetPopulation(_game.Planets[_game.CurrentPlanet], PopulationAllocationType.Unassigned) >= unit.PopCost)
                            {
                                _game._messageManager.Show($"Recruit {unit.Name}?\nIt will cost {unit.FoodCost} food, {unit.MatCost} materials\nand {unit.PopCost} population and take {unit.RecruitTurns} turns to be available", MessageType.Confirm, result =>
                                {
                                    if (result)
                                    {
                                        UnitType unit = _game.UnitTypes[unitIndex];
                                        _game._unitManager.RecruitUnit(_game.CurrentPlanet, unitIndex, _game.State.Turn);
                                        _game.hasRecruitedThisTurn[_game.CurrentPlanet] = true;
                                    }
                                }, "CONFIRMATION");
                            }
                            else
                            {
                                _game._messageManager.Show("The planet does not have enough resources", MessageType.Info, null, "INFO");
                            }
                            return;
                        }
                        //Available ships to recruit
                        int lastIndex = availableUnitIndices.Count;
                        availableUnitIndices.Clear();
                        List<int> availableShips = _game._shipManager.GetAvailableShipTypes();

                        if (index >= lastIndex && index < lastIndex + availableShips.Count)
                        {
                            int shipIndex = availableShips[index - lastIndex];
                            ShipType shipType = GameData.ShipTypes[shipIndex];

                            if (_game.hasRecruitedThisTurn[_game.CurrentPlanet])
                            {
                                _game._messageManager.Show("Only one unit/ship can be recruited per turn on this planet", MessageType.Info, null, "INFO");
                                _game.requireMouseRelease = true;
                            }
                            else if (_game.Planets[_game.CurrentPlanet].Mat >= shipType.MatCost)
                            {
                                _game._messageManager.Show($"Recruit {shipType.Name}?\nIt will cost {shipType.MatCost} materials\nand take {shipType.TurnsToBuild} turns to be available", MessageType.Confirm, result =>
                                {
                                    if (result)
                                    {
                                        _game._shipManager.StartBuildingShip(_game.CurrentPlanet, shipType, _game.State.Turn);
                                        _game.hasRecruitedThisTurn[_game.CurrentPlanet] = true;
                                    }
                                }, "CONFIRMATION");
                                _game.requireMouseRelease = true;
                            }
                            else
                            {
                                _game._messageManager.Show("The planet does not have enough resources", MessageType.Info, null, "INFO");
                                _game.requireMouseRelease = true;
                            }
                        }
                    }
                    //Region clicked
                    else
                    {
                        int clickedReg = Functions.GetClickedReg(_game.RegionDatas, (int)_game.mousePos.X, (int)_game.mousePos.Y);
                        if (clickedReg != -1 && _game.Planets[_game.CurrentPlanet].Habitat[clickedReg] >= 0)
                        {
                            SelectedRegion = clickedReg;
                        }
                        else
                        {
                            SelectedRegion = -1;
                        }

                        if (SelectedUnitID != -1)
                        {
                            if (clickedReg != -1 && PossibleDestinations.Contains(clickedReg))
                            {
                                int n = _game.CurrentPlanet;
                                Unit selectedUnit = _game._unitManager.GetUnitById(SelectedUnitID);
                                if (selectedUnit == null || selectedUnit.Planet != n)
                                {
                                    SelectedUnitID = -1;
                                    PossibleDestinations.Clear();
                                    return;
                                }
                                int currentReg = selectedUnit.Region;
                                UnitTypeEnum unitCode = selectedUnit.Type;
                                int hab = _game.Planets[n].Habitat[clickedReg];
                                int imp = _game.Planets[n].Improvements[clickedReg];
                                //Build Improvement
                                if (clickedReg == currentReg && unitCode == UnitTypeEnum.Builders && hab >= 0 && imp == -1)
                                {
                                    availableImprovementIndices.Clear();
                                    string habitatName = _game.HabitatTypes[Math.Abs(_game.Planets[n].Habitat[clickedReg])].Name;
                                    for (int j = 0; j < _game.PlanetImprovements.Count; j++)
                                    {
                                        PlanetImprovement improvement = _game.PlanetImprovements[j];
                                        if (improvement.RequiredTech != -1 && !_game.Techs[improvement.RequiredTech].IsResearched) continue;
                                        if (improvement.AllowedHabitat != _game.HabitatTypes[Math.Abs(_game.Planets[n].Habitat[clickedReg])].Type) continue;
                                        availableImprovementIndices.Add(j);
                                    }

                                    if (availableImprovementIndices.Count == 0)
                                    {
                                        _game._messageManager.Show($"No improvement available for {habitatName}", MessageType.Info, null, "INFO");
                                        _game.requireMouseRelease = true;
                                    }
                                    else if (availableImprovementIndices.Count == 1)
                                    {
                                        int improvementIdxSingle = availableImprovementIndices[0];
                                        PlanetImprovement improvement = _game.PlanetImprovements[improvementIdxSingle];
                                        if (_game.Planets[n].Mat >= improvement.MatCost)
                                        {
                                            _game._messageManager.Show($"Build {improvement.Name}? It will take {improvement.TurnsToBuild} turns to complete\nand it will cost {improvement.MatCost} materials.\nUpon completion, it will yield {improvement.FoodProd} food, {improvement.MatProd} materials,\nand {improvement.SciProd} science", MessageType.Confirm, result =>
                                            {
                                                if (result)
                                                {
                                                    _game.Planets[n].Mat -= improvement.MatCost;
                                                    selectedUnit.Status = UnitStatus.Busy;
                                                    _game.TurnActions.Add(new TurnAction { ActionTurn = _game.State.Turn, TurnFinal = _game.State.Turn + improvement.TurnsToBuild, PlanetCode = n, ID = selectedUnit.ID, ActionType = ActionType.Building, TargetReg = clickedReg, ImprovementIndex = improvementIdxSingle });
                                                    _game._messageManager.Show($"Started building {improvement.Name} on {_game.HabitatTypes[_game.Planets[n].Habitat[clickedReg]].Name}\n it will available on turn {_game.State.Turn + improvement.TurnsToBuild}.", MessageType.Info, null, "INFO");
                                                    SelectedUnitID = -1;
                                                    PossibleDestinations.Clear();
                                                }
                                            });
                                            _game.requireMouseRelease = true;
                                        }
                                        else
                                        {
                                            _game._messageManager.Show($"You don't have {improvement.MatCost} materials for building a {improvement.Name}", MessageType.Info, null, "INFO");
                                            _game.requireMouseRelease = true;
                                        }
                                    }
                                    else if (availableImprovementIndices.Count > 1)
                                    {
                                        habitatName = GameData.HabitatTypes[hab].Name;
                                        List<string> optionStrings = availableImprovementIndices.Select(idx =>
                                            $"{_game.PlanetImprovements[idx].Name} (Cost: {_game.PlanetImprovements[idx].MatCost} mat, Turns: {_game.PlanetImprovements[idx].TurnsToBuild})"
                                        ).ToList();

                                        _game._messageManager.ShowSelection($"Choose improvement to build on {habitatName}:", optionStrings, selectedIndex =>
                                        {
                                            if (selectedIndex >= 0) // Valid selection (not cancel)
                                            {
                                                int improvementIdx = availableImprovementIndices[selectedIndex];
                                                PlanetImprovement improvement = _game.PlanetImprovements[improvementIdx];
                                                if (_game.Planets[n].Mat >= improvement.MatCost)
                                                {
                                                    _game._messageManager.Show($"Build {improvement.Name}? It will take {improvement.TurnsToBuild} turns to complete.", MessageType.Confirm, confirmResult =>
                                                    {
                                                        if (confirmResult)
                                                        {
                                                            _game.Planets[n].Mat -= improvement.MatCost;
                                                            selectedUnit.Status = UnitStatus.Busy;
                                                            _game.TurnActions.Add(new TurnAction
                                                            {
                                                                ActionTurn = _game.State.Turn,
                                                                TurnFinal = _game.State.Turn + improvement.TurnsToBuild,
                                                                PlanetCode = n,
                                                                ID = selectedUnit.ID,
                                                                ActionType = ActionType.Building,
                                                                TargetReg = clickedReg,
                                                                ImprovementIndex = improvementIdx
                                                            });
                                                            _game._messageManager.Show($"Started building {improvement.Name} on {_game.HabitatTypes[_game.Planets[n].Habitat[clickedReg]].Name},\nit will cost {improvement.MatCost} materials and take {improvement.TurnsToBuild} turns.\nUpon completion, it will yield {improvement.FoodProd} food, {improvement.MatProd} materials,\nand {improvement.SciProd} science", MessageType.Info, null, "INFO");
                                                            SelectedUnitID = -1;
                                                            PossibleDestinations.Clear();
                                                        }
                                                    }, "CONFIRMATION");
                                                    _game.requireMouseRelease = true;
                                                }
                                                else
                                                {
                                                    _game._messageManager.Show($"You don't have {improvement.MatCost} materials for building a {improvement.Name}", MessageType.Info, null, "INFO");
                                                    _game.requireMouseRelease = true;
                                                }
                                            }
                                            else
                                            {
                                                // Optional: Cancel does nothing, or show "Selection cancelled"
                                            }
                                        });
                                        _game.requireMouseRelease = true;
                                    }
                                }
                                else if (clickedReg == currentReg && imp >= 0 && _game.Planets[n].OccupiedByUnit[clickedReg] == -1 && unitCode == _game.PlanetImprovements[imp].AllowedUnit)
                                {
                                    PlanetImprovement improvement = _game.PlanetImprovements[imp];
                                    UnitType unitType = GameData.UnitTypesByType[unitCode];
                                    _game._messageManager.Show($"Occupy {improvement.Name}?\nIt will provide extra {unitType.ExtraFoodProd} food, {unitType.ExtraMatProd} materials, {unitType.ExtraSciProd} science.\nThe unit will remain here without consuming resources.", MessageType.Confirm, result =>
                                    {
                                        if (result)
                                        {
                                            _game.Planets[n].OccupiedByUnit[clickedReg] = selectedUnit.ID;
                                            selectedUnit.Status = UnitStatus.InImprovement;
                                            for (int j = _game.TurnActions.Count - 1; j >= 0; j--)
                                            {
                                                if (_game.TurnActions[j].PlanetCode == n && _game.TurnActions[j].ID == selectedUnit.ID)
                                                {
                                                    _game.TurnActions.RemoveAt(j);
                                                }
                                            }
                                            PossibleDestinations.Clear();
                                            _game._messageManager.Show($"Occupied {improvement.Name} with {unitType.Name},\ngaining extra {unitType.ExtraFoodProd} food, {unitType.ExtraMatProd} materials, {unitType.ExtraSciProd} science.\nThe unit will remain here without consuming resources.", MessageType.Info, null, "INFO");
                                        }
                                    }, "CONFIRMATION");
                                    PossibleDestinations.Clear();
                                    _game.requireMouseRelease = true;
                                }
                                else if (unitCode == UnitTypeEnum.Explorers && hab < 0) // Explorer moving to unexplored region
                                {
                                    _game._messageManager.Show($"Do you want to explore region {clickedReg}? It will take {Functions.GetTurnsToExplore(clickedReg)} turns.", MessageType.Confirm, result =>
                                    {
                                        if (result)
                                        {
                                            _game._unitManager.ReleaseOccupiedRegion(selectedUnit);
                                            selectedUnit.Region = clickedReg;
                                            selectedUnit.Status = UnitStatus.Busy;
                                            _game.TurnActions.Add(new TurnAction { ActionTurn = _game.State.Turn, TurnFinal = _game.State.Turn + Functions.GetTurnsToExplore(clickedReg), PlanetCode = n, ID = selectedUnit.ID, ActionType = ActionType.MovingOrExploring, TargetReg = clickedReg });
                                            _game._messageManager.Show($"Exploring a new region, it will be available on turn {Functions.GetTurnsToExplore(clickedReg) + _game.State.Turn}", MessageType.Info, null, "INFO");
                                            SelectedUnitID = -1;
                                            PossibleDestinations.Clear();
                                        }
                                    }, "CONFIRMATION");
                                    _game.requireMouseRelease = true;
                                }
                                else // Regular movement to a explored region
                                {
                                    _game._messageManager.Show($"Move to region {clickedReg}?", MessageType.Confirm, result =>
                                    {
                                        if (result)
                                        {
                                            _game._unitManager.ReleaseOccupiedRegion(selectedUnit);
                                            selectedUnit.Region = clickedReg;
                                            selectedUnit.Status = UnitStatus.Busy;
                                            _game.TurnActions.Add(new TurnAction { ActionTurn = _game.State.Turn, TurnFinal = _game.State.Turn + 1, PlanetCode = n, ID = selectedUnit.ID, ActionType = ActionType.MovingOrExploring, TargetReg = clickedReg });
                                            //messageManager.Show($"Moving to habitat {clickedReg}", MessageType.Info);
                                            SelectedUnitID = -1;
                                            PossibleDestinations.Clear();
                                        }
                                    }, "CONFIRMATION");
                                    _game.requireMouseRelease = true;
                                }
                            }
                            else
                            {
                                SelectedUnitID = -1;
                                PossibleDestinations.Clear();
                            }
                        }
                        else // Allow to populate or unpopulate regions
                        {
                            int regionToToggle = Functions.GetClickedReg(_game.RegionDatas, (int)_game.mousePos.X, (int)_game.mousePos.Y);
                            if (regionToToggle != -1 && _game.Planets[_game.CurrentPlanet].Habitat[regionToToggle] >= 0)
                            {
                                _game.tooltipText = "";
                                if (_game.Planets[_game.CurrentPlanet].HabitatPopulated[regionToToggle])
                                {
                                    _game._messageManager.Show($"Do you want to stop production in region {regionToToggle}?\nThis will free up {GameData.HabitatTypes[_game.Planets[_game.CurrentPlanet].Habitat[regionToToggle]].PopNeeded} colonists.", MessageType.Confirm, result =>
                                    {
                                        if (result)
                                        {
                                            _game.Planets[_game.CurrentPlanet].HabitatPopulated[regionToToggle] = false;
                                            //_game.messageManager.Show($"Region {regionToToggle} has stopped production,\n{GameData.HabitatTypes[_game.Planets[_game.CurrentPlanet].Habitat[regionToToggle]].PopNeeded} colonists are now available for other regions.", MessageType.Info);
                                        }
                                        SelectedRegion = -1;
                                    }, "CONFIRMATION");
                                    _game.requireMouseRelease = true;
                                }
                                else
                                {
                                    if (Functions.GetPlanetPopulation(_game.Planets[_game.CurrentPlanet], PopulationAllocationType.Unassigned) >= GameData.HabitatTypes[_game.Planets[_game.CurrentPlanet].Habitat[regionToToggle]].PopNeeded)
                                    {
                                        _game._messageManager.Show($"Do you want to start production in region {regionToToggle}?\nThis will assign {GameData.HabitatTypes[_game.Planets[_game.CurrentPlanet].Habitat[regionToToggle]].PopNeeded} colonists to this region.", MessageType.Confirm, result =>
                                        {
                                            if (result)
                                            {
                                                _game.Planets[_game.CurrentPlanet].HabitatPopulated[regionToToggle] = true;
                                                //_game.messageManager.Show($"Region {regionToToggle} has started production with {GameData.HabitatTypes[_game.Planets[_game.CurrentPlanet].Habitat[regionToToggle]].PopNeeded} colonists.", MessageType.Info);
                                            }
                                            SelectedRegion = -1;
                                        }, "CONFIRMATION");
                                        _game.requireMouseRelease = true;
                                    }
                                    else
                                    {
                                        _game._messageManager.Show($"Not enough free colonists to populate this region,\nit requires {GameData.HabitatTypes[_game.Planets[_game.CurrentPlanet].Habitat[regionToToggle]].PopNeeded} colonists but only {Functions.GetPlanetPopulation(_game.Planets[_game.CurrentPlanet], PopulationAllocationType.Unassigned)} are available.", MessageType.Info, null, "WARNING");
                                        _game.requireMouseRelease = true;
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        public string GetPopulationTooltip(int planetIndex)
        {
            Planet planet = _game.Planets[planetIndex];
            List<string> tooltipLines = new List<string>{
                "Summary:"
            };

            bool hasExplored = false;
            for (int i = 0; i <= Constants.MAX_PLANET_DIMENS; i++)
            {
                if (planet.Habitat[i] >= 0)
                {
                    hasExplored = true;
                    string habitatName = GameData.HabitatTypes[planet.Habitat[i]].Name;
                    if (planet.HabitatPopulated[i])
                    {
                        tooltipLines.Add($"Region {i}: {habitatName} ({GameData.HabitatTypes[planet.Habitat[i]].PopNeeded})");
                    }
                    else
                    {
                        tooltipLines.Add($"Region {i}: {habitatName} (0, requires {GameData.HabitatTypes[planet.Habitat[i]].PopNeeded})");
                    }
                }
            }

            if (!hasExplored)
            {
                tooltipLines.Add("No explored regions yet.");
            }
            TemperatureRange dataList = Functions.GetTemperatureRangeData(planet.Temperature);
            int DeltaFood = _game._productionManager.CalculateProduction(planetIndex, ResourceType.Food);
            double result = (DeltaFood >= 0) ? (1 + DeltaFood * Constants.POPULATION_FOOD_GROWTH) : (0.5 + DeltaFood * Constants.POPULATION_FOOD_GROWTH);
            int foodConsumption = _game._productionManager.CalculatePopulationFoodConsumption(planetIndex);
            tooltipLines.Add($"Food consumption: -{foodConsumption} food ({Constants.POPULATION_FOOD_CONSUMPTION} pop per food)");
            tooltipLines.Add($"Modifiers:\nBase: {Constants.POPULATION_BASE_GROWTH:P0}\nTemp factor: {dataList.PopulationModifier:P0}\nFood factor: {result:P0}");

            return string.Join("\n", tooltipLines);
        }

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(Color.Black);

            // Draw top info bar
            Color backColor = new Color(45, 60, 110);
            _game._spriteBatch.DrawRectangle(_game._pixel, new Rectangle(0, Constants.TOP_BAR_HEIGHT, Constants.SCREEN_WIDTH, Constants.SCREEN_HEIGHT), backColor);
            _game._topBar.DrawTopBar(_game._spriteBatch, TopBarRenderer.TopBarMode.Planet, _game.State.Turn, _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction, _game.CurrentPlanet);

            float xOffset = _game._bitmapFontBig.MeasureString(_game.Planets[_game.CurrentPlanet].Name.ToUpper()).Width / 2;
            _game._spriteBatch.DrawString(_game._bitmapFontBig, _game.Planets[_game.CurrentPlanet].Name.ToUpper(), new Vector2(Constants.SCREEN_WIDTH / 2 - xOffset, Constants.TOP_BAR_HEIGHT + 10), Color.White);

            // Draw planet surface
            for (int i = 0; i <= Constants.MAX_PLANET_DIMENS; i++)
            {
                if (i == 0 || _game.Planets[_game.CurrentPlanet].Habitat[i] != Constants.NON_EXISTING_HABTITAT)
                {
                    int hab = _game.Planets[_game.CurrentPlanet].Habitat[i];
                    Vector2 center = new(_game.RegionDatas[i].XC, _game.RegionDatas[i].YC);

                    Color lineColor = Color.White;

                    if (i == SelectedRegion)
                    {
                        lineColor = new Color(255, 215, 0); // bright gold
                        UIHelpers.DrawHex(_game._spriteBatch, _game._pixel, center, Constants.HEX_SIZE / 2f + 4f, new Color(255, 215, 0, 220));
                    }
                    else if (PossibleDestinations.Contains(i))
                    {
                        lineColor = Color.Red;
                    }

                    UIHelpers.DrawHex(_game._spriteBatch, _game._pixel, center, Constants.HEX_SIZE / 2f, lineColor);
                    //_spriteBatch.DrawString(_font, HabitatTypes[hab].Name, center, Color.White);

                    if (hab >= 0)
                    {
                        Texture2D texture = _game.Textures[_game.HabitatTypes[Math.Abs(hab)].TextureId];
                        Color textureColor = _game.Planets[_game.CurrentPlanet].HabitatPopulated[i] ? Color.White : Color.Gray;
                        float textureScale = (float)Math.Round(Constants.HEX_SIZE / (decimal)texture.Width, 3);
                        _game._spriteBatch.Draw(texture, new Vector2(center.X - Constants.HEX_SIZE / 2, center.Y - Constants.HEX_SIZE / 2 * 1.1547f), null, textureColor, 0f, Vector2.Zero, textureScale, SpriteEffects.None, 0f);

                        int imp = _game.Planets[_game.CurrentPlanet].Improvements[i];
                        if (imp >= 0)
                        {
                            PlanetImprovement improvement = _game.PlanetImprovements[imp];
                            Texture2D textureImp = _game.Textures[improvement.TextureId];
                            float improvementIconSize = Constants.HEX_SIZE * 0.32f;
                            float improvementScale = Math.Min(improvementIconSize / textureImp.Width, improvementIconSize / textureImp.Height);
                            Vector2 improvementPosition = new Vector2(
                                center.X - textureImp.Width * improvementScale / 2f + Constants.HEX_SIZE * 0.12f,
                                center.Y - textureImp.Height * improvementScale / 2f + Constants.HEX_SIZE * 0.02f);
                            _game._spriteBatch.Draw(textureImp, improvementPosition, null, Color.White * 0.8f, 0f, Vector2.Zero, improvementScale, SpriteEffects.None, 0f);
                        }

                        _game._regionBonusManager.DrawRegionBonus(_game.Planets[_game.CurrentPlanet], i, center, _game._spriteBatch, _game.Textures);
                    }
                    else
                    {
                        _game._spriteBatch.Draw(_game.Textures[TextureId.Unexplored], new Vector2(center.X - _game.Textures[TextureId.Unexplored].Width * 0.04f, center.Y - _game.Textures[TextureId.Unexplored].Height * 0.04f), null, Color.White, 0f, Vector2.Zero, Constants.UNEXPLORED_SCALE, SpriteEffects.None, 0f);
                    }
                    if (showRegionNumber)
                    {
                        Color txtRegColor;
                        if (i == SelectedRegion)
                        {
                            txtRegColor = Color.Gold;
                        }
                        else if (hab >= 0)
                            if (_game.Planets[_game.CurrentPlanet].HabitatPopulated[i])
                            {
                                txtRegColor = Color.Yellow;
                            }
                            else
                            {
                                txtRegColor = Color.Red;
                            }
                        else
                            txtRegColor = Color.DarkGray;
                        _game._spriteBatch.DrawString(_game._bitmapFont, i.ToString(), new Vector2(center.X - Constants.HEX_SIZE / 3, center.Y + Constants.HEX_SIZE / 10), txtRegColor);
                    }
                }
            }
            // Draw available units
            List<Unit> unitsOnPlanet = _game._unitManager.GetUnitsOnPlanet(_game.CurrentPlanet);
            int totalUnits = unitsOnPlanet.Count;
            _game._spriteBatch.DrawString(_game._bitmapFont, $"Available Units/Ships", new Vector2(Constants.UNIT_MENU_X, Constants.TOP_BAR_HEIGHT + Constants.UNIT_MENU_PADDING), Color.White);
            for (int i = 0; i < totalUnits; i++)
            {
                Unit unit = unitsOnPlanet[i];
                UnitTypeEnum unitCode = unit.Type;
                int region = unit.Region;
                if (region >= _game.RegionDatas.Length) continue;

                Vector2 regCenter = new Vector2(_game.RegionDatas[region].XC, _game.RegionDatas[region].YC);
                UnitType unitType = GameData.UnitTypesByType[unitCode];
                Texture2D unitTexture = _game.Textures[unitType.TextureId];
                float unitScale = ((float)Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / unitTexture.Height;

                // Draw units icon on grid (grayed out if inactive)
                float gridScale = unitScale * Constants.UNIT_GRID_SCALE;
                Color gridColor = (unit.Status != UnitStatus.Idle) ? Color.Gray * 0.7f : Color.White;
                _game._spriteBatch.Draw(unitTexture, regCenter, null, gridColor, 0f, Vector2.Zero, gridScale, SpriteEffects.None, 0f);

                // Draw units in menu (grayed out if inactive)
                _game._spriteBatch.Draw(unitTexture, new Vector2(Constants.UNIT_MENU_X, Constants.UNIT_MENU_START_Y + i * Constants.UNIT_MENU_ROW_HEIGHT), null, gridColor, 0f, Vector2.Zero, unitScale, SpriteEffects.None, 0f);
                float yOffset = _game._bitmapFont.MeasureString(unitType.Name).Height / 2;
                Color textColor = (unit.Status != UnitStatus.Idle) ? Color.Gray : Color.White;
                _game._spriteBatch.DrawString(_game._bitmapFont, $"{unitType.Name} ({region})", new Vector2(Constants.UNIT_MENU_X + unitTexture.Width * unitScale + Constants.UNIT_MENU_PADDING, Constants.UNIT_MENU_START_Y + (Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / 2 - yOffset + i * Constants.UNIT_MENU_ROW_HEIGHT), textColor);
            }
            // Draw available ships
            List<Ship> shipsOnPlanet = _game._shipManager.GetShipsOnPlanet(_game.CurrentPlanet);
            int totalShips = shipsOnPlanet.Count;
            for (int i = 0; i < totalShips; i++)
            {
                int pos = totalUnits + i;
                Ship ship = shipsOnPlanet[i];
                ShipType shipType = GameData.ShipTypesByType[ship.TypeIndex];
                Texture2D shipTexture = _game.Textures[shipType.TextureId];
                float shipScale = ((float)Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / shipTexture.Height;
                Color gridColor = (ship.Status == ShipStatus.UnderConstruction || ship.Status == ShipStatus.InTransit) ? Color.Gray : Color.White;

                // Draw ships in menu (grayed out if inactive)
                _game._spriteBatch.Draw(shipTexture, new Vector2(Constants.UNIT_MENU_X, Constants.UNIT_MENU_START_Y + pos * Constants.UNIT_MENU_ROW_HEIGHT), null, gridColor, 0f, Vector2.Zero, shipScale, SpriteEffects.None, 0f);
                float yOffset = _game._bitmapFont.MeasureString(shipType.Name).Height / 2;
                Color textColor = (ship.Status == ShipStatus.UnderConstruction || ship.Status == ShipStatus.InTransit) ? Color.Gray : Color.White;
                _game._spriteBatch.DrawString(_game._bitmapFont, $"{shipType.Name}", new Vector2(Constants.UNIT_MENU_X + shipTexture.Width * shipScale + Constants.UNIT_MENU_PADDING, Constants.UNIT_MENU_START_Y + (Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / 2 - yOffset + pos * Constants.UNIT_MENU_ROW_HEIGHT), textColor);
            }
            //Draw recruit units menu
            if (_game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned)
            {
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Recruitable Units/Ships", new Vector2(Constants.RECRUIT_MENU_X, Constants.TOP_BAR_HEIGHT + Constants.UNIT_MENU_PADDING), Color.White);

                int unitPos = 0;
                for (int i = 0; i < _game.UnitTypes.Count; i++)
                {
                    UnitType unit = _game.UnitTypes[i];
                    if (unit.RequiredTech != -1 && !_game.Techs[unit.RequiredTech].IsResearched) continue;
                    Vector2 pos = new Vector2(Constants.RECRUIT_MENU_X, Constants.UNIT_MENU_START_Y + unitPos * Constants.UNIT_MENU_ROW_HEIGHT);
                    float iconScale = ((float)Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / _game.Textures[unit.TextureId].Height;
                    _game._spriteBatch.Draw(_game.Textures[unit.TextureId], pos, null, Color.White, 0f, Vector2.Zero, iconScale, SpriteEffects.None, 0f);
                    float TextX = _game.Textures[unit.TextureId].Width * iconScale + Constants.UNIT_MENU_PADDING;
                    float TextY1 = (Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / 2 - _game._bitmapFont.MeasureString("X").Height;
                    float TextY2 = (Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / 2;
                    _game._spriteBatch.DrawString(_game._bitmapFont, unit.Name, pos + new Vector2(TextX, TextY1), Color.White);
                    _game._spriteBatch.DrawString(_game._bitmapFont, $"Food: {unit.FoodCost} Mat: {unit.MatCost} Pop: {unit.PopCost}",
                                                     pos + new Vector2(TextX, TextY2), Color.White);
                    unitPos++;
                }
                //Draw recruit ships menu
                foreach (int ship in _game._shipManager.GetAvailableShipTypes())
                {
                    Vector2 pos = new Vector2(Constants.RECRUIT_MENU_X, Constants.UNIT_MENU_START_Y + unitPos * Constants.UNIT_MENU_ROW_HEIGHT);
                    float shipScale = ((float)Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / _game.Textures[_game.Ships[ship].TextureId].Height;
                    _game._spriteBatch.Draw(_game.Textures[_game.Ships[ship].TextureId], pos, null, Color.White, 0f, Vector2.Zero, shipScale, SpriteEffects.None, 0f);
                    float TextX = _game.Textures[_game.Ships[ship].TextureId].Width * shipScale + Constants.UNIT_MENU_PADDING;
                    float TextY1 = (Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / 2 - _game._bitmapFont.MeasureString("X").Height;
                    float TextY2 = (Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / 2;
                    _game._spriteBatch.DrawString(_game._bitmapFont, _game.Ships[ship].Name, pos + new Vector2(TextX, TextY1), Color.White);
                    _game._spriteBatch.DrawString(_game._bitmapFont, $"Material: {_game.Ships[ship].MatCost}", pos + new Vector2(TextX, TextY2), Color.White);
                }
            }
            // Draw tooltip
            UIHelpers.DrawTooltip(_game._spriteBatch, _game.tooltipText, _game.mousePos, _game._bitmapFontTooltip, _game._pixel);
        }
    }
}
