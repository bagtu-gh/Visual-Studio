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
        private readonly PlanetInteraction _interaction;

        // Vertical scroll (in pixels) of the left (units/ships on the planet) and right (recruitable) menus
        private float _unitMenuScroll;
        private float _recruitMenuScroll;
        private int _menuPlanet = -1;

        private static readonly Rectangle SpecialistsButton = new Rectangle(320, Constants.TOP_BAR_HEIGHT + 10, 200, 40);

        private const int RECRUIT_PANEL_X = Constants.RECRUIT_MENU_X - 5;   // clipping and mouse wheel zone
        private const int RECRUIT_CLICK_WIDTH = 200;
        private const int SCROLLBAR_INSET = Constants.SCROLLBAR_WIDTH + 2;   // from the right edge of its panel
        private const int MENU_ROW_CONTENT = Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING;

        public PlanetScreen(BH game)
        {
            _game = game;
            _interaction = new PlanetInteraction(game);
        }

        /// <summary>Clears unit/region selection (called when a game is started or loaded).</summary>
        public void ResetSelection()
        {
            _interaction.Reset();
            _unitMenuScroll = 0f;
            _recruitMenuScroll = 0f;
            _menuPlanet = -1;
        }

        private static float MenuViewportHeight => Constants.SCREEN_HEIGHT - Constants.UNIT_MENU_START_Y;

        private static float MaxMenuScroll(int rows) =>
            Math.Max(0f, rows * Constants.UNIT_MENU_ROW_HEIGHT - MenuViewportHeight);

        private int RecruitRowCount() =>
            _game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned
                ? UnitManager.GetAvailableUnitTypes(_game.Techs).Count + _game._shipManager.GetAvailableShipTypes().Count
                : 0;

        /// <summary>Mouse wheel scrolling of the two side menus, and keeping the offsets valid as their content changes.</summary>
        private void UpdateMenuScroll(MouseState mouse)
        {
            if (_game.CurrentPlanet < 0 || _game.CurrentPlanet >= _game.Planets.Length) return;

            // A different planet was opened: start both menus at the top
            if (_menuPlanet != _game.CurrentPlanet)
            {
                _menuPlanet = _game.CurrentPlanet;
                _unitMenuScroll = 0f;
                _recruitMenuScroll = 0f;
            }

            int leftRows = _game._unitManager.GetUnitsOnPlanet(_game.CurrentPlanet).Count +
                           _game._shipManager.GetShipsOnPlanet(_game.CurrentPlanet).Count;
            int rightRows = RecruitRowCount();

            int wheel = mouse.ScrollWheelValue - _game._prevMouse.ScrollWheelValue;
            if (wheel != 0 && mouse.Y >= Constants.UNIT_MENU_START_Y)
            {
                // one wheel notch = one row
                float delta = wheel / (float)Constants.MOUSE_WHEEL_NOTCH * Constants.UNIT_MENU_ROW_HEIGHT;
                if (mouse.X < Constants.UNIT_MENU_PANEL_WIDTH)
                    _unitMenuScroll -= delta;
                else if (mouse.X >= RECRUIT_PANEL_X)
                    _recruitMenuScroll -= delta;
            }

            _unitMenuScroll = MathHelper.Clamp(_unitMenuScroll, 0f, MaxMenuScroll(leftRows));
            _recruitMenuScroll = MathHelper.Clamp(_recruitMenuScroll, 0f, MaxMenuScroll(rightRows));
        }

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            UpdateMenuScroll(mouse);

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

                    string recruitInfo = GetRecruitTooltip(mouse);
                    if (recruitInfo != null)
                        _game.tooltipText = recruitInfo;
                }

                if (keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape))
                {
                    _game.CurrentState = BH.GameState.GalaxyMap;
                    _game.CurrentPlanet = -1;
                    _interaction.Reset();
                    return; // leaving the planet: nothing else on this screen may run this frame
                }

                if (keyboard.IsKeyDown(Keys.Tab) && !_game.WasKeyDown(Keys.Tab))
                {
                    showRegionNumber = !showRegionNumber;
                }

                if (mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released)
                {
                    HandleClick(mouse);
                }
            }
        }

        // Works out WHAT was clicked (a row of one of the two menus, or the planet surface).
        // What the click means, and the rules behind it, are in PlanetInteraction and PlanetActions.
        private void HandleClick(MouseState mouse)
        {
            if (SpecialistsButton.Contains(mouse.Position) && _game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned)
            {
                _interaction.OnSpecialistsClicked();
            }
            // Left menu (units and ships on the planet): only the icon column reacts
            else if (mouse.X >= Constants.UNIT_MENU_X && mouse.X <= Constants.UNIT_MENU_X + MENU_ROW_CONTENT)
            {
                int rows = _game._unitManager.GetUnitsOnPlanet(_game.CurrentPlanet).Count +
                           _game._shipManager.GetShipsOnPlanet(_game.CurrentPlanet).Count;
                for (int i = 0; i < rows; i++)
                {
                    float rowTop = Constants.UNIT_MENU_START_Y + Constants.UNIT_MENU_ROW_HEIGHT * i - _unitMenuScroll;
                    // rows scrolled above the menu area are clipped, so they must not react to clicks either
                    if (mouse.Y >= Constants.UNIT_MENU_START_Y && mouse.Y >= rowTop && mouse.Y <= rowTop + MENU_ROW_CONTENT)
                    {
                        _interaction.OnUnitMenuRowClicked(i);
                        break;
                    }
                }
            }
            // Right menu (recruitable units and ships), only on your own planets
            else if (mouse.X >= Constants.RECRUIT_MENU_X && mouse.X <= Constants.RECRUIT_MENU_X + RECRUIT_CLICK_WIDTH && _game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned)
            {
                if (mouse.Y < Constants.UNIT_MENU_START_Y) return;
                int index = (int)((mouse.Y - Constants.UNIT_MENU_START_Y + _recruitMenuScroll) / Constants.UNIT_MENU_ROW_HEIGHT);
                _interaction.OnRecruitMenuRowClicked(index);
            }
            // The planet surface
            else
            {
                _interaction.OnRegionAreaClicked();
            }
        }

        // What the unit or ship under the mouse in the recruit menu does, or null
        private string GetRecruitTooltip(MouseState mouse)
        {
            if (_game.Planets[_game.CurrentPlanet].Status != PlanetStatus.Owned ||
                mouse.X < Constants.RECRUIT_MENU_X || mouse.Y < Constants.UNIT_MENU_START_Y)
                return null;

            // Same row order as drawing and clicking: units first, then ships
            int row = (int)((mouse.Y - Constants.UNIT_MENU_START_Y + _recruitMenuScroll) / Constants.UNIT_MENU_ROW_HEIGHT);
            var units = UnitManager.GetAvailableUnitTypes(_game.Techs);
            if (row < units.Count)
                return UnitInfo.Describe(_game.UnitTypes[units[row]]);

            var ships = _game._shipManager.GetAvailableShipTypes();
            return row - units.Count < ships.Count ? UnitInfo.Describe(_game.Ships[ships[row - units.Count]]) : null;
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
            int foodConsumption = _game._productionManager.CalculatePopulationFoodConsumption(planetIndex);
            tooltipLines.Add($"Food consumption: -{foodConsumption} food ({Constants.POPULATION_FOOD_CONSUMPTION} pop per food)");
            tooltipLines.Add($"Growth: {Constants.GROWTH_PER_SURPLUS_FOOD} per surplus food x {dataList.PopulationModifier:P0} (temperature)");

            tooltipLines.Insert(0,
                $"Specialists: {planet.Specialists.Sum()} ({planet.Specialists.Sum() * Constants.SPECIALIST_POP} colonists)");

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

            if (_game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned)
            {
                UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, SpecialistsButton,
                    $"Specialists ({_game.Planets[_game.CurrentPlanet].Specialists.Sum()})",
                    SpecialistsButton.Contains(_game.mousePos) ? Constants.MenuSelectedColor : Constants.MenuNonSelectedColor,
                    _game._bitmapFont);
            }

            // Draw planet surface
            for (int i = 0; i <= Constants.MAX_PLANET_DIMENS; i++)
            {
                if (i == 0 || _game.Planets[_game.CurrentPlanet].Habitat[i] != Constants.NON_EXISTING_HABTITAT)
                {
                    int hab = _game.Planets[_game.CurrentPlanet].Habitat[i];
                    Vector2 center = new(_game.RegionDatas[i].XC, _game.RegionDatas[i].YC);

                    float tileWidth = Constants.HEX_SIZE * Constants.HEX_TILE_SCALE;

                    if (hab >= 0)
                    {
                        Texture2D texture = _game.Textures[_game.HabitatTypes[Math.Abs(hab)].TextureId];
                        Color textureColor = _game.Planets[_game.CurrentPlanet].HabitatPopulated[i] ? Color.White : Color.Gray;
                        _game._spriteBatch.Draw(texture, center, null, textureColor, 0f, new Vector2(texture.Width / 2f, texture.Height / 2f),
                            tileWidth / texture.Width, SpriteEffects.None, 0f);
                        // The frame goes over the picture, so every habitat has the same border
                        UIHelpers.DrawHexFrame(_game._spriteBatch, center, tileWidth);

                        _game._regionBonusManager.DrawRegionBonus(_game.Planets[_game.CurrentPlanet], i, center, _game._spriteBatch, _game.Textures);
                    }
                    else
                    {
                        UIHelpers.DrawHexFrame(_game._spriteBatch, center, tileWidth);
                        _game._spriteBatch.Draw(_game.Textures[TextureId.Unexplored], new Vector2(center.X - _game.Textures[TextureId.Unexplored].Width * 0.04f, center.Y - _game.Textures[TextureId.Unexplored].Height * 0.04f), null, Color.White, 0f, Vector2.Zero, Constants.UNEXPLORED_SCALE, SpriteEffects.None, 0f);
                    }
                }
            }

            // Highlights go over the habitat pictures, which fill their hexagons completely
            DrawRegionHighlights(_game.Planets[_game.CurrentPlanet]);

            // Draw available units
            List<Unit> unitsOnPlanet = _game._unitManager.GetUnitsOnPlanet(_game.CurrentPlanet);
            int totalUnits = unitsOnPlanet.Count;
            List<Ship> shipsOnPlanet = _game._shipManager.GetShipsOnPlanet(_game.CurrentPlanet);
            int totalShips = shipsOnPlanet.Count;
            _game._spriteBatch.DrawString(_game._bitmapFont, $"Available Units/Ships", new Vector2(Constants.UNIT_MENU_X, Constants.TOP_BAR_HEIGHT + Constants.UNIT_MENU_PADDING), Color.White);

            // Contents of each region, drawn after all the hexagons so no border crosses an icon
            Planet shownPlanet = _game.Planets[_game.CurrentPlanet];
            for (int i = 0; i <= Constants.MAX_PLANET_DIMENS; i++)
            {
                if (i == 0 || shownPlanet.Habitat[i] != Constants.NON_EXISTING_HABTITAT)
                    DrawRegionContents(shownPlanet, i, unitsOnPlanet);
            }

            // Left menu: units, then ships, scrollable with the mouse wheel
            BeginMenuClip(0, Constants.UNIT_MENU_PANEL_WIDTH);
            for (int i = 0; i < totalUnits + totalShips; i++)
            {
                float rowTop = Constants.UNIT_MENU_START_Y + i * Constants.UNIT_MENU_ROW_HEIGHT - _unitMenuScroll;
                if (rowTop + Constants.UNIT_MENU_ROW_HEIGHT < Constants.UNIT_MENU_START_Y || rowTop > Constants.SCREEN_HEIGHT) continue;

                Texture2D texture;
                string label;
                Color iconColor;
                Color textColor;
                if (i < totalUnits)
                {
                    Unit unit = unitsOnPlanet[i];
                    UnitType unitType = GameData.UnitTypesByType[unit.Type];
                    bool inactive = unit.Status != UnitStatus.Idle;
                    texture = _game.Textures[unitType.TextureId];
                    label = $"{unitType.Name} ({unit.Region})";
                    iconColor = inactive ? Color.Gray * 0.7f : Color.White;
                    textColor = inactive ? Color.Gray : Color.White;
                }
                else
                {
                    Ship ship = shipsOnPlanet[i - totalUnits];
                    ShipType shipType = GameData.ShipTypesByType[ship.TypeIndex];
                    bool inactive = ship.Status == ShipStatus.UnderConstruction || ship.Status == ShipStatus.InTransit;
                    texture = _game.Textures[shipType.TextureId];
                    label = string.IsNullOrEmpty(ship.Name) ? shipType.Name : ship.Name;
                    iconColor = inactive ? Color.Gray : Color.White;
                    textColor = inactive ? Color.Gray : Color.White;
                }
                DrawMenuRow(texture, new Vector2(Constants.UNIT_MENU_X, rowTop), iconColor, label, textColor);
            }
            DrawMenuScrollBar(Constants.UNIT_MENU_PANEL_WIDTH - SCROLLBAR_INSET, totalUnits + totalShips, _unitMenuScroll);
            EndMenuClip();

            //Draw recruit units menu
            if (_game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned)
            {
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Recruitable Units/Ships", new Vector2(Constants.RECRUIT_MENU_X, Constants.TOP_BAR_HEIGHT + Constants.UNIT_MENU_PADDING), Color.White);

                // Units first, then ships (same order the click handling uses)
                Planet planet = _game.Planets[_game.CurrentPlanet];
                var recruitRows = new List<(Texture2D icon, string name, string cost, bool affordable)>();
                foreach (int unitIndex in UnitManager.GetAvailableUnitTypes(_game.Techs))
                {
                    UnitType unit = _game.UnitTypes[unitIndex];
                    bool affordable = planet.Food >= unit.FoodCost &&
                                      planet.Mat >= unit.MatCost &&
                                      Functions.GetPlanetPopulation(planet, PopulationAllocationType.Unassigned) >= unit.PopCost;
                    recruitRows.Add((_game.Textures[unit.TextureId], unit.Name, $"Food: {unit.FoodCost} Mat: {unit.MatCost} Pop: {unit.PopCost}", affordable));
                }
                foreach (int shipIndex in _game._shipManager.GetAvailableShipTypes())
                {
                    ShipType ship = _game.Ships[shipIndex];
                    recruitRows.Add((_game.Textures[ship.TextureId], ship.Name, $"Material: {ship.MatCost}", planet.Mat >= ship.MatCost));
                }

                BeginMenuClip(RECRUIT_PANEL_X, Constants.SCREEN_WIDTH - RECRUIT_PANEL_X);
                for (int i = 0; i < recruitRows.Count; i++)
                {
                    float rowTop = Constants.UNIT_MENU_START_Y + i * Constants.UNIT_MENU_ROW_HEIGHT - _recruitMenuScroll;
                    if (rowTop + Constants.UNIT_MENU_ROW_HEIGHT < Constants.UNIT_MENU_START_Y || rowTop > Constants.SCREEN_HEIGHT) continue;
                    DrawRecruitRow(recruitRows[i].icon, new Vector2(Constants.RECRUIT_MENU_X, rowTop), recruitRows[i].name, recruitRows[i].cost, recruitRows[i].affordable);
                }
                DrawMenuScrollBar(Constants.SCREEN_WIDTH - SCROLLBAR_INSET, recruitRows.Count, _recruitMenuScroll);
                EndMenuClip();
            }
            // Draw tooltip
            UIHelpers.DrawTooltip(_game._spriteBatch, _game.tooltipText, _game.mousePos, _game._bitmapFontTooltip, _game._pixel);
        }

        // ---------- Region contents ----------

        private void DrawRegionHighlights(Planet planet)
        {
            Unit selectedUnit = _interaction.SelectedUnitId >= 0
                ? _game._unitManager.GetUnitById(_interaction.SelectedUnitId)
                : null;

            foreach (int region in _interaction.PossibleDestinations)
            {
                if (region != _interaction.SelectedRegion)
                {
                    Color? highlightColor = GetDestinationHighlightColor(planet, selectedUnit, region);
                    if (highlightColor.HasValue)
                    {
                        UIHelpers.DrawHex(_game._spriteBatch, _game._pixel, RegionCenter(region),
                            Constants.HEX_SIZE / 2f, highlightColor.Value);
                    }
                }
            }

            if (selectedUnit?.Type == UnitTypeEnum.Builders)
                DrawBuildableRegions(planet, selectedUnit);

            if (selectedUnit?.Status == UnitStatus.InImprovement &&
                planet.OccupiedByUnit[selectedUnit.Region] == selectedUnit.ID)
            {
                UIHelpers.DrawHex(_game._spriteBatch, _game._pixel, RegionCenter(selectedUnit.Region),
                    Constants.HEX_SIZE / 2f, Constants.REGION_HIGHLIGHT_LEAVE_IMPROVEMENT);
            }

            int selected = _interaction.SelectedRegion;
            if (selected < 0 || (selected > 0 && planet.Habitat[selected] == Constants.NON_EXISTING_HABTITAT)) return;

            UIHelpers.DrawHex(_game._spriteBatch, _game._pixel, RegionCenter(selected),
                Constants.HEX_SIZE / 2f + 4f, Constants.REGION_HIGHLIGHT_SELECTED);
            UIHelpers.DrawHex(_game._spriteBatch, _game._pixel, RegionCenter(selected),
                Constants.HEX_SIZE / 2f, Constants.REGION_HIGHLIGHT_SELECTED);
        }

        private Color? GetDestinationHighlightColor(Planet planet, Unit unit, int region)
        {
            if (unit == null) return null;

            if (unit.Type == UnitTypeEnum.Explorers)
            {
                return planet.Habitat[region] < 0
                    ? Constants.REGION_HIGHLIGHT_EXPLORE
                    : Constants.REGION_HIGHLIGHT_MOVE;
            }

            if (region != unit.Region)
                return Constants.REGION_HIGHLIGHT_MOVE;

            if (unit.Type == UnitTypeEnum.Builders)
            {
                int planetIndex = _game.CurrentPlanet;
                bool canBuild = _game._planetActions.GetBuildableImprovements(planetIndex, region)
                    .Any(index => _game._planetActions.CanBuildImprovement(planetIndex, index).Success);
                return canBuild ? Constants.REGION_HIGHLIGHT_ACTION : null;
            }

            return _game._planetActions.GetOrderFor(unit, region) == UnitOrder.Occupy
                ? Constants.REGION_HIGHLIGHT_ACTION
                : null;
        }

        // With a builder selected, every region still waiting for an improvement gets an inner outline, so the
        // colour of a possible destination stays visible around it
        private void DrawBuildableRegions(Planet planet, Unit builder)
        {
            for (int region = 0; region <= Constants.MAX_PLANET_DIMENS; region++)
            {
                if (planet.Habitat[region] < 0 || planet.Improvements[region] >= 0 || region == _interaction.SelectedRegion)
                    continue;

                bool underConstruction = _game.TurnActions.Any(action => action.ActionType == ActionType.Building &&
                    action.PlanetCode == builder.Planet && action.TargetReg == region);
                if (underConstruction || _game._planetActions.GetBuildableImprovements(builder.Planet, region).Count == 0)
                    continue;

                UIHelpers.DrawHex(_game._spriteBatch, _game._pixel, RegionCenter(region),
                    Constants.HEX_SIZE / 2f - 7f, Constants.REGION_HIGHLIGHT_BUILDABLE);
            }
        }

        private Vector2 RegionCenter(int region) => new(_game.RegionDatas[region].XC, _game.RegionDatas[region].YC);

        // Every element has its own slot in the hexagon (see the HEX_* constants), so they never overlap
        private void DrawRegionContents(Planet planet, int region, List<Unit> unitsOnPlanet)
        {
            Vector2 center = new(_game.RegionDatas[region].XC, _game.RegionDatas[region].YC);
            int habitat = planet.Habitat[region];
            int improvementIndex = habitat >= 0 ? planet.Improvements[region] : -1;
            var here = unitsOnPlanet.Where(u => u.Region == region).ToList();
            Unit worker = improvementIndex >= 0 ? here.FirstOrDefault(u => u.Status == UnitStatus.InImprovement) : null;
            var others = here.Where(u => u != worker).ToList();

            if (improvementIndex >= 0)
            {
                Vector2 middle = center + new Vector2(0, Constants.HEX_MAIN_Y);
                Vector2 side = new(worker != null ? Constants.HEX_MAIN_SPACING / 2f : 0, 0);
                DrawHexIcon(_game.Textures[_game.PlanetImprovements[improvementIndex].TextureId], middle - side, Constants.HEX_MAIN_SIZE, Color.White);
                if (worker != null)
                    DrawHexIcon(UnitTexture(worker), middle + side, Constants.HEX_MAIN_SIZE, Color.White);
            }

            // Units go lower when the middle holds an improvement or the unexplored mark
            DrawUnitRow(center, others, improvementIndex >= 0 || habitat < 0);

            if (showRegionNumber)
                DrawRegionNumber(planet, region, center);
        }

        private Texture2D UnitTexture(Unit unit) => _game.Textures[GameData.UnitTypesByType[unit.Type].TextureId];

        private void DrawUnitRow(Vector2 center, List<Unit> units, bool lower)
        {
            if (units.Count == 0) return;

            int size = lower ? Constants.HEX_LOWER_SIZE
                : units.Count > 2 ? Constants.HEX_CROWDED_UNIT_SIZE
                : Constants.HEX_LONE_UNIT_SIZE;
            float y = lower ? Constants.HEX_LOWER_Y : Constants.HEX_MAIN_Y;
            float step = size * 0.9f;
            int slots = Math.Min(units.Count, 3);
            int shown = units.Count > 3 ? 2 : units.Count; // the third slot then counts the rest

            for (int j = 0; j < slots; j++)
            {
                Vector2 position = center + new Vector2((j - (slots - 1) / 2f) * step, y);
                if (j < shown)
                {
                    DrawHexIcon(UnitTexture(units[j]), position, size, units[j].Status == UnitStatus.Idle ? Color.White : Color.Gray * 0.7f);
                }
                else
                {
                    DrawPill(position, size, size);
                    DrawCenteredText($"+{units.Count - shown}", position, Color.White);
                }
            }
        }

        private void DrawRegionNumber(Planet planet, int region, Vector2 center)
        {
            Color color;
            if (region == _interaction.SelectedRegion) color = Color.Gold;
            else if (planet.Habitat[region] < 0) color = Color.LightGray;
            else color = planet.HabitatPopulated[region] ? Color.Yellow : Color.OrangeRed;

            Vector2 position = center + new Vector2(0, Constants.HEX_NUMBER_Y);
            DrawPill(position, 24, 16);
            DrawCenteredText(region.ToString(), position, color);
        }

        private void DrawHexIcon(Texture2D texture, Vector2 position, int size, Color color) =>
            _game._spriteBatch.Draw(texture, new Rectangle((int)(position.X - size / 2f), (int)(position.Y - size / 2f), size, size), color);

        // Dark rounded background that keeps text readable over any habitat picture
        private void DrawPill(Vector2 position, int width, int height)
        {
            var rect = new Rectangle((int)(position.X - width / 2f), (int)(position.Y - height / 2f), width, height);
            UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, rect, "", new Color(16, 20, 32), _game._bitmapFont);
        }

        private void DrawCenteredText(string text, Vector2 position, Color color)
        {
            float scale = Constants.HEX_TEXT_SCALE;
            float width = _game._bitmapFont.MeasureString(text).Width * scale;
            var topLeft = new Vector2((int)(position.X - width / 2f), (int)(position.Y - Constants.HEX_DIGIT_CENTRE * scale));
            _game._spriteBatch.DrawString(_game._bitmapFont, text, topLeft, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        // ---------- Scrollable side menus ----------

        // Restarts the spritebatch with a scissor rectangle so rows scrolled out of the column are clipped
        // instead of overlapping the title or the screen edge.
        private void BeginMenuClip(int x, int width)
        {
            _game._spriteBatch.End();
            _game.GraphicsDevice.ScissorRectangle = new Rectangle(x, Constants.UNIT_MENU_START_Y, width, Constants.SCREEN_HEIGHT - Constants.UNIT_MENU_START_Y);
            _game._spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UIHelpers.IconSamplerState, null, UIHelpers.ScissorRasterizerState);
        }

        private void EndMenuClip()
        {
            _game._spriteBatch.End();
            _game._spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UIHelpers.IconSamplerState);
        }

        // Icon on the left, one line of text vertically centred
        private void DrawMenuRow(Texture2D icon, Vector2 pos, Color iconColor, string text, Color textColor)
        {
            float scale = MENU_ROW_CONTENT / (float)icon.Height;
            _game._spriteBatch.Draw(icon, pos, null, iconColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            float textHeight = _game._bitmapFont.MeasureString(text).Height;
            Vector2 textPos = new Vector2(
                pos.X + icon.Width * scale + Constants.UNIT_MENU_PADDING,
                pos.Y + (MENU_ROW_CONTENT - textHeight) / 2f);
            _game._spriteBatch.DrawString(_game._bitmapFont, text, textPos, textColor);
        }

        // Icon on the left, name and cost on two lines
        private void DrawRecruitRow(Texture2D icon, Vector2 pos, string name, string cost, bool affordable)
        {
            float scale = MENU_ROW_CONTENT / (float)icon.Height;
            Color color = affordable ? Color.White : Color.Gray;
            _game._spriteBatch.Draw(icon, pos, null, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            float textX = icon.Width * scale + Constants.UNIT_MENU_PADDING;
            float middle = MENU_ROW_CONTENT / 2f;
            float lineHeight = _game._bitmapFont.MeasureString("X").Height;
            _game._spriteBatch.DrawString(_game._bitmapFont, name, pos + new Vector2(textX, middle - lineHeight), color);
            _game._spriteBatch.DrawString(_game._bitmapFont, cost, pos + new Vector2(textX, middle), color);
        }

        // Thin scroll bar, only drawn when the content does not fit
        private void DrawMenuScrollBar(int x, int rows, float scroll)
        {
            var track = new Rectangle(x, Constants.UNIT_MENU_START_Y, Constants.SCROLLBAR_WIDTH, (int)MenuViewportHeight);
            UIHelpers.DrawScrollBar(_game._spriteBatch, _game._pixel, track, MenuViewportHeight, rows * Constants.UNIT_MENU_ROW_HEIGHT, scroll);
        }
    }
}
