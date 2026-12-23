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
                // 120 units per wheel notch = one row
                float delta = wheel / 120f * Constants.UNIT_MENU_ROW_HEIGHT;
                if (mouse.X < Constants.UNIT_MENU_PANEL_WIDTH)
                    _unitMenuScroll -= delta;
                else if (mouse.X >= Constants.RECRUIT_MENU_X - 5)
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
            else if (mouse.X >= Constants.UNIT_MENU_X && mouse.X <= Constants.UNIT_MENU_ROW_HEIGHT + Constants.UNIT_MENU_X - Constants.UNIT_MENU_PADDING)
            {
                int rows = _game._unitManager.GetUnitsOnPlanet(_game.CurrentPlanet).Count +
                           _game._shipManager.GetShipsOnPlanet(_game.CurrentPlanet).Count;
                for (int i = 0; i < rows; i++)
                {
                    float rowTop = Constants.UNIT_MENU_START_Y + Constants.UNIT_MENU_ROW_HEIGHT * i - _unitMenuScroll;
                    // rows scrolled above the menu area are clipped, so they must not react to clicks either
                    if (mouse.Y >= Constants.UNIT_MENU_START_Y && mouse.Y >= rowTop && mouse.Y <= rowTop + Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING)
                    {
                        _interaction.OnUnitMenuRowClicked(i);
                        break;
                    }
                }
            }
            // Right menu (recruitable units and ships), only on your own planets
            else if (mouse.X >= Constants.RECRUIT_MENU_X && mouse.X <= Constants.RECRUIT_MENU_X + 200 && _game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned)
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

            // The limit goes at the top so that a long region list cannot hide it
            tooltipLines.Insert(0, $"Max population: {Functions.GetMaxPopulation(planet)} " +
                $"({Functions.GetExploredRegionCount(planet)} explored regions, {dataList.CapacityModifier:P0} for temperature)\n" +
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

                    Color lineColor = Color.White;

                    if (i == _interaction.SelectedRegion)
                    {
                        lineColor = new Color(255, 215, 0); // bright gold
                        UIHelpers.DrawHex(_game._spriteBatch, _game._pixel, center, Constants.HEX_SIZE / 2f + 4f, new Color(255, 215, 0, 220));
                    }
                    else if (_interaction.PossibleDestinations.Contains(i))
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
                        if (i == _interaction.SelectedRegion)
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
            List<Ship> shipsOnPlanet = _game._shipManager.GetShipsOnPlanet(_game.CurrentPlanet);
            int totalShips = shipsOnPlanet.Count;
            _game._spriteBatch.DrawString(_game._bitmapFont, $"Available Units/Ships", new Vector2(Constants.UNIT_MENU_X, Constants.TOP_BAR_HEIGHT + Constants.UNIT_MENU_PADDING), Color.White);

            // Unit icons on the region grid. They are not part of the scrolling menu, so they are never clipped.
            for (int i = 0; i < totalUnits; i++)
            {
                Unit unit = unitsOnPlanet[i];
                int region = unit.Region;
                if (region >= _game.RegionDatas.Length) continue;

                Vector2 regCenter = new Vector2(_game.RegionDatas[region].XC, _game.RegionDatas[region].YC);
                UnitType unitType = GameData.UnitTypesByType[unit.Type];
                Texture2D unitTexture = _game.Textures[unitType.TextureId];
                // A unit working the improvement gets a small full-colour icon at the bottom of the hexagon,
                // so it cannot be confused with a unit that is just standing in the region
                if (unit.Status == UnitStatus.InImprovement)
                {
                    float scale = Constants.UNIT_OCCUPANT_ICON_SIZE / unitTexture.Height;
                    Vector2 position = new Vector2(
                        regCenter.X - unitTexture.Width * scale / 2f,
                        regCenter.Y + Constants.HEX_SIZE * 0.22f);
                    _game._spriteBatch.Draw(unitTexture, position, null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
                    continue;
                }

                // Same size as before: independent of the (now more compact) menu row height
                float gridScale = (float)Constants.UNIT_GRID_ICON_SIZE / unitTexture.Height * Constants.UNIT_GRID_SCALE;
                Color gridColor = (unit.Status != UnitStatus.Idle) ? Color.Gray * 0.7f : Color.White;
                _game._spriteBatch.Draw(unitTexture, regCenter, null, gridColor, 0f, Vector2.Zero, gridScale, SpriteEffects.None, 0f);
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
                    label = shipType.Name;
                    iconColor = inactive ? Color.Gray : Color.White;
                    textColor = inactive ? Color.Gray : Color.White;
                }
                DrawMenuRow(texture, new Vector2(Constants.UNIT_MENU_X, rowTop), iconColor, label, textColor);
            }
            DrawMenuScrollBar(Constants.UNIT_MENU_PANEL_WIDTH - 8, totalUnits + totalShips, _unitMenuScroll);
            EndMenuClip();

            //Draw recruit units menu
            if (_game.Planets[_game.CurrentPlanet].Status == PlanetStatus.Owned)
            {
                _game._spriteBatch.DrawString(_game._bitmapFont, $"Recruitable Units/Ships", new Vector2(Constants.RECRUIT_MENU_X, Constants.TOP_BAR_HEIGHT + Constants.UNIT_MENU_PADDING), Color.White);

                // Units first, then ships (same order the click handling uses)
                var recruitRows = new List<(Texture2D icon, string name, string cost)>();
                foreach (int unitIndex in UnitManager.GetAvailableUnitTypes(_game.Techs))
                {
                    UnitType unit = _game.UnitTypes[unitIndex];
                    recruitRows.Add((_game.Textures[unit.TextureId], unit.Name, $"Food: {unit.FoodCost} Mat: {unit.MatCost} Pop: {unit.PopCost}"));
                }
                foreach (int shipIndex in _game._shipManager.GetAvailableShipTypes())
                {
                    ShipType ship = _game.Ships[shipIndex];
                    recruitRows.Add((_game.Textures[ship.TextureId], ship.Name, $"Material: {ship.MatCost}"));
                }

                BeginMenuClip(Constants.RECRUIT_MENU_X - 5, Constants.SCREEN_WIDTH - (Constants.RECRUIT_MENU_X - 5));
                for (int i = 0; i < recruitRows.Count; i++)
                {
                    float rowTop = Constants.UNIT_MENU_START_Y + i * Constants.UNIT_MENU_ROW_HEIGHT - _recruitMenuScroll;
                    if (rowTop + Constants.UNIT_MENU_ROW_HEIGHT < Constants.UNIT_MENU_START_Y || rowTop > Constants.SCREEN_HEIGHT) continue;
                    DrawRecruitRow(recruitRows[i].icon, new Vector2(Constants.RECRUIT_MENU_X, rowTop), recruitRows[i].name, recruitRows[i].cost);
                }
                DrawMenuScrollBar(Constants.SCREEN_WIDTH - 8, recruitRows.Count, _recruitMenuScroll);
                EndMenuClip();
            }
            // Draw tooltip
            UIHelpers.DrawTooltip(_game._spriteBatch, _game.tooltipText, _game.mousePos, _game._bitmapFontTooltip, _game._pixel);
        }

        // ---------- Scrollable side menus ----------

        // Restarts the spritebatch with a scissor rectangle so rows scrolled out of the column are clipped
        // instead of overlapping the title or the screen edge.
        private void BeginMenuClip(int x, int width)
        {
            _game._spriteBatch.End();
            _game.GraphicsDevice.ScissorRectangle = new Rectangle(x, Constants.UNIT_MENU_START_Y, width, Constants.SCREEN_HEIGHT - Constants.UNIT_MENU_START_Y);
            _game._spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, UIHelpers.ScissorRasterizerState);
        }

        private void EndMenuClip()
        {
            _game._spriteBatch.End();
            _game._spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        }

        // Icon on the left, one line of text vertically centred
        private void DrawMenuRow(Texture2D icon, Vector2 pos, Color iconColor, string text, Color textColor)
        {
            float scale = ((float)Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / icon.Height;
            _game._spriteBatch.Draw(icon, pos, null, iconColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            float textHeight = _game._bitmapFont.MeasureString(text).Height;
            Vector2 textPos = new Vector2(
                pos.X + icon.Width * scale + Constants.UNIT_MENU_PADDING,
                pos.Y + (Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING - textHeight) / 2f);
            _game._spriteBatch.DrawString(_game._bitmapFont, text, textPos, textColor);
        }

        // Icon on the left, name and cost on two lines
        private void DrawRecruitRow(Texture2D icon, Vector2 pos, string name, string cost)
        {
            float scale = ((float)Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / icon.Height;
            _game._spriteBatch.Draw(icon, pos, null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            float textX = icon.Width * scale + Constants.UNIT_MENU_PADDING;
            float middle = (Constants.UNIT_MENU_ROW_HEIGHT - Constants.UNIT_MENU_PADDING) / 2f;
            float lineHeight = _game._bitmapFont.MeasureString("X").Height;
            _game._spriteBatch.DrawString(_game._bitmapFont, name, pos + new Vector2(textX, middle - lineHeight), Color.White);
            _game._spriteBatch.DrawString(_game._bitmapFont, cost, pos + new Vector2(textX, middle), Color.White);
        }

        // Thin scroll bar, only drawn when the content does not fit
        private void DrawMenuScrollBar(int x, int rows, float scroll)
        {
            float contentHeight = rows * Constants.UNIT_MENU_ROW_HEIGHT;
            float viewport = MenuViewportHeight;
            if (contentHeight <= viewport) return;

            _game._spriteBatch.Draw(_game._pixel, new Rectangle(x, Constants.UNIT_MENU_START_Y, 6, (int)viewport), Color.White * 0.15f);
            float thumbHeight = Math.Max(24f, viewport * viewport / contentHeight);
            float thumbY = Constants.UNIT_MENU_START_Y + (viewport - thumbHeight) * (scroll / (contentHeight - viewport));
            _game._spriteBatch.Draw(_game._pixel, new Rectangle(x, (int)thumbY, 6, (int)thumbHeight), Color.White * 0.6f);
        }
    }
}
