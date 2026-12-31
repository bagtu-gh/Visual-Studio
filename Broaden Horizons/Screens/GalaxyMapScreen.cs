using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using System;
using MonoGame.Extended.BitmapFonts;

namespace BroadenHorizons.Screens
{
    public class GalaxyMapScreen
    {
        private const int FREE_RING_MARGIN = 2;
        private const int FREE_RING_SIDES = 20;

        private readonly BH _game;

        public GalaxyMapScreen(BH game)
        {
            _game = game;
        }

        private static float ViewportHeight => Constants.SCREEN_HEIGHT - Constants.TOP_BAR_HEIGHT;

        // Zoom level at which the whole map fits in the area below the top bar
        private float MinZoom => Math.Min(1f, Math.Min(
            Constants.SCREEN_WIDTH / (float)_game.Settings.MapWidth, ViewportHeight / _game.Settings.MapHeight));

        private Vector2 WorldToScreen(Vector2 world) => (world - _game.ScrollOffset) * _game.GalaxyZoom;

        private Vector2 ScreenToWorld(Vector2 screen) => screen / _game.GalaxyZoom + _game.ScrollOffset;

        // Unexplored planets are drawn small and must not reveal their real size
        private static float GetPlanetSize(Planet planet) =>
            planet.Status == PlanetStatus.Owned || planet.Status == PlanetStatus.Explored
                ? planet.Dimens * Constants.PLANET_GALAXY_SCALE / Constants.MAX_PLANET_DIMENS
                : Constants.PLANET_GALAXY_SCALE / 3f;

        // Mouse wheel zoom: the map point under the cursor stays under the cursor
        private void UpdateZoom(MouseState mouse)
        {
            int wheel = mouse.ScrollWheelValue - _game._prevMouse.ScrollWheelValue;
            if (wheel == 0 || mouse.Y < Constants.TOP_BAR_HEIGHT) return;

            Vector2 cursor = new Vector2(mouse.X, mouse.Y);
            Vector2 anchor = ScreenToWorld(cursor);
            float factor = MathF.Pow(Constants.GALAXY_ZOOM_STEP, wheel / (float)Constants.MOUSE_WHEEL_NOTCH);
            _game.GalaxyZoom = MathHelper.Clamp(_game.GalaxyZoom * factor, MinZoom, Constants.GALAXY_MAX_ZOOM);
            _game.ScrollOffset = anchor - cursor / _game.GalaxyZoom;
        }

        // Keeps the view inside the map, centring it on any axis where the map is smaller than the view
        private void ClampScroll()
        {
            float zoom = _game.GalaxyZoom;

            // The map area starts at world Y = TOP_BAR_HEIGHT
            _game.ScrollOffset.X = ClampOrCentre(_game.ScrollOffset.X, 0f, _game.Settings.MapWidth - Constants.SCREEN_WIDTH / zoom);
            _game.ScrollOffset.Y = ClampOrCentre(_game.ScrollOffset.Y,
                Constants.TOP_BAR_HEIGHT - Constants.TOP_BAR_HEIGHT / zoom,
                _game.Settings.MapHeight + Constants.TOP_BAR_HEIGHT - Constants.SCREEN_HEIGHT / zoom);
        }

        private static float ClampOrCentre(float value, float min, float max) =>
            max < min ? (min + max) / 2f : MathHelper.Clamp(value, min, max);

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            _game.tooltipText = "";
            UpdateZoom(mouse);
#if DEBUG
            if (keyboard.IsKeyDown(Keys.F9) && !_game.WasKeyDown(Keys.F9)) _game.RevealRivals = !_game.RevealRivals;
            if (keyboard.IsKeyDown(Keys.F10) && !_game.WasKeyDown(Keys.F10))
            {
                _game._messageManager.Show("Let the AI play your empire for 50 turns?", MessageType.Confirm, result =>
                {
                    if (result) _game.AutoPlay(50, gameTime);
                }, "DEBUG: AUTO PLAY", true);
                return;
            }
#endif

            // Keyboard panning covers the same screen distance at any zoom level
            float scrollStep = Constants.SCROLL_SPEED / _game.GalaxyZoom;
            if (keyboard.IsKeyDown(Keys.Right) || keyboard.IsKeyDown(Keys.D)) _game.ScrollOffset.X += scrollStep;
            if (keyboard.IsKeyDown(Keys.Left) || keyboard.IsKeyDown(Keys.A)) _game.ScrollOffset.X -= scrollStep;
            if (keyboard.IsKeyDown(Keys.Down) || keyboard.IsKeyDown(Keys.S)) _game.ScrollOffset.Y += scrollStep;
            if (keyboard.IsKeyDown(Keys.Up) || keyboard.IsKeyDown(Keys.W)) _game.ScrollOffset.Y -= scrollStep;

            ClampScroll();

            _game.PosX = (int)_game.ScrollOffset.X;
            _game.PosY = (int)_game.ScrollOffset.Y;

            if (keyboard.IsKeyDown(Keys.P) && !_game.WasKeyDown(Keys.P)) _game.CurrentState = BH.GameState.PlanetList;

            if (keyboard.IsKeyDown(Keys.I) && !_game.WasKeyDown(Keys.I)) _game.CurrentState = BH.GameState.ShipList;

            if (keyboard.IsKeyDown(Keys.T) && !_game.WasKeyDown(Keys.T))
            {
                _game.PrevState = _game.CurrentState;
                _game.CurrentState = BH.GameState.TechTree;
            }

            bool statusClicked = mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released &&
                _game._topBar.StatusBounds(TopBarRenderer.TopBarMode.Global, _game.State.Turn).Contains(mouse.Position);
            if (statusClicked || keyboard.IsKeyDown(Keys.R) && !_game.WasKeyDown(Keys.R))
            {
                _game.PrevState = _game.CurrentState;
                _game.CurrentState = BH.GameState.Scores;
                return;
            }

            if (keyboard.IsKeyDown(Keys.M) && !_game.WasKeyDown(Keys.M))
            {
                _game.ShowMegaprojects();
            }

            if (keyboard.IsKeyDown(Keys.H) && !_game.WasKeyDown(Keys.H))
            {
                _game._messageManager.Show(Constants.HELP_TEXT, MessageType.Help, null, "HELP");
            }

            if (keyboard.IsKeyDown(Keys.L) && !_game.WasKeyDown(Keys.L))
            {
                _game._messageManager.ShowTurnLog();
            }

            if (keyboard.IsKeyDown(Keys.E) && !_game.WasKeyDown(Keys.E))
                UIHelpers.RequestEndTurn(_game._messageManager, _game._endTurnManager.EndTurn, _game.Techs, _game._techManager.GlobalScience, gameTime);

            _game.mousePos = new Vector2(mouse.X, mouse.Y);

            if (_game._topBar.HandleTopBarTooltips(TopBarRenderer.TopBarMode.Global, _game.mousePos, _game.State.Turn, _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction, null, _game._productionManager.BuildGlobalProductionTooltip, null, -1, out string tt, out Vector2 tp))
            {
                _game.tooltipText = tt;
            }
            else if (UIHelpers.GetGalaxyButtonTooltip(_game.mousePos) is string buttonName)
            {
                _game.tooltipText = buttonName;
            }

            if (mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released)
            {
                UIHelpers.UpdateGalaxyMapButtons(
                    gameTime,
                    mouse,
                    _game._prevMouse,
                    _game._messageManager,
                    _game._endTurnManager.EndTurn,
                    () =>
                    {  // Tech Tree
                        _game.PrevState = _game.CurrentState;
                        _game.CurrentState = BH.GameState.TechTree;
                    },
                    () =>
                    {  // Planets List
                        _game.PrevState = _game.CurrentState;
                        _game.CurrentState = BH.GameState.PlanetList;
                    },
                    () =>
                    {  // Ships List
                        _game.PrevState = _game.CurrentState;
                        _game.CurrentState = BH.GameState.ShipList;
                    },
                    _game.ShowMegaprojects,
                    _game.Techs,
                    _game._techManager.GlobalScience
                );

                if (mouse.Y >= Constants.TOP_BAR_HEIGHT)
                {
                    for (int i = 0; i < _game.Planets.Length; i++)
                    {
                        float dist = Vector2.Distance(ScreenToWorld(_game.mousePos), new Vector2(_game.Planets[i].XPos, _game.Planets[i].YPos));
                        // Keep small planets clickable when zoomed out (at least 8 pixels of radius)
                        float size = Math.Max(GetPlanetSize(_game.Planets[i]), 16f / _game.GalaxyZoom);
                        if (dist <= size / 2)
                        {
                            if (_game.TryShowRivalCard(i)) break;

                            if (_game.Planets[i].Status == PlanetStatus.Owned || _game.Planets[i].Status == PlanetStatus.Explored)
                            {
                                _game.CurrentPlanet = i;
                                _game.CurrentState = BH.GameState.PlanetScreen;
                                _game.requireMouseRelease = true;
                                break;
                            }
                            if (_game.Planets[i].Status == PlanetStatus.Unexplored || _game.Planets[i].Status == PlanetStatus.ProbeEnRoute)
                            {
                                string message = _game.Planets[i].Status == PlanetStatus.ProbeEnRoute
                                    ? $"A probe is traveling to {_game.Planets[i].Name}"
                                    : $"{_game.Planets[i].Name} is not explored yet";
                                _game._messageManager.Show(message, MessageType.Info, null, "INFO");
                                break;
                            }
                        }
                    }
                }
            }

            if (keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape))
            {
                _game.PrevState = _game.CurrentState;
                _game.CurrentState = BH.GameState.MainMenu;
            }
        }

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(Color.Black);
            float zoom = _game.GalaxyZoom;
            foreach (var star in _game.StarPositions)
            {
                _game._spriteBatch.Draw(_game._pixel, WorldToScreen(star), Color.White);
            }

            DrawTerritories();
            DrawShipRoutes();
            if (_game.RevealRivals)
                _game._spriteBatch.DrawString(_game._bitmapFont, "DEBUG: rivals revealed (F9 to hide)",
                    new Vector2(20, Constants.SCREEN_HEIGHT - 40), Color.Yellow);

            for (int i = 0; i < _game.Planets.Length; i++)
            {
                Vector2 pos = WorldToScreen(new Vector2(_game.Planets[i].XPos, _game.Planets[i].YPos));
                float size = GetPlanetSize(_game.Planets[i]) * zoom;
                if (_game.Textures.ContainsKey(_game.Planets[i].TextureId))
                {
                    float scale = size / _game.Textures[_game.Planets[i].TextureId].Width;
                    _game._spriteBatch.Draw(_game.Textures[_game.Planets[i].TextureId], pos - new Vector2(size / 2, size / 2), null, _game.Planets[i].TintColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
                }
                // Owned planets are shown by their territory; the ring marks explored planets still free
                int owner = _game.KnownOwner(_game.Planets[i]);
                if (owner == Planet.NoOwner && _game.Planets[i].Status == PlanetStatus.Explored)
                {
                    _game._spriteBatch.DrawCircle(_game._pixel, pos, size / 2 + FREE_RING_MARGIN, FREE_RING_SIDES, Color.Gray);
                }

                string planetName = _game.Planets[i].Name;
                Vector2 nameSize;
                if (!_game._planetNameSizeCache.TryGetValue(i, out nameSize))
                {
                    nameSize = _game._bitmapFont.MeasureString(planetName ?? "");
                    _game._planetNameSizeCache[i] = nameSize;
                }

                float labelX = pos.X + size / 2 + 5f;
                float labelY = pos.Y + size / 8 - nameSize.Y / 2;
                _game._spriteBatch.DrawRectangle(_game._pixel, new Rectangle((int)labelX, (int)labelY, (int)nameSize.X, (int)nameSize.Y), Color.Black * 0.8f);
                _game._spriteBatch.DrawString(_game._bitmapFont, planetName, new Vector2(labelX, labelY),
                    owner == Planet.NoOwner ? Color.White : Players.Color(owner));
            }

            foreach (var ship in _game._shipManager.GetShipsInTransit())
            {
                var tex = _game.Textures[GameData.ShipTypesByType[ship.TypeIndex].TextureId];
                Vector2 adjustedPosition = WorldToScreen(ship.CurrentPosition);
                _game._spriteBatch.Draw(tex, adjustedPosition, null, Color.White, 0f,
                    new Vector2(tex.Width / 2f, tex.Height / 2f), 0.05f * zoom, SpriteEffects.None, 0f);
            }

            _game._topBar.DrawTopBar(_game._spriteBatch, TopBarRenderer.TopBarMode.Global, _game.State.Turn, _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction);

            bool hasTechTreeActions = Tech.HasTechTreeActions(_game.Techs, _game._techManager.GlobalScience);
            UIHelpers.DrawGalaxyMapButtons(
                _game._spriteBatch, _game._pixel, _game._bitmapFont, _game.mousePos,
                hasTechTreeActions, hasTechTreeActions, _game.Textures);

            UIHelpers.DrawTooltip(_game._spriteBatch, _game.tooltipText, _game.mousePos, _game._bitmapFontTooltip, _game._pixel);
        }

        private void DrawTerritories()
        {
            var owners = new int[_game.Planets.Length];
            for (int i = 0; i < owners.Length; i++)
                owners[i] = _game.KnownOwner(_game.Planets[i]);

            _game._spriteBatch.End();
            _game._territory.Draw(
                _game.GraphicsDevice,
                _game.Planets,
                owners,
                _game.Settings.MapWidth,
                _game.Settings.MapHeight,
                _game.ScrollOffset,
                _game.GalaxyZoom,
                Constants.SCREEN_WIDTH,
                Constants.SCREEN_HEIGHT);
            _game._spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UIHelpers.IconSamplerState);
        }

        private void DrawShipRoutes()
        {
            foreach (var ship in _game._shipManager.GetShipsInTransit())
            {
                if (ship.AssignedPlanet < 0 || ship.AssignedPlanet >= _game.Planets.Length ||
                    ship.TargetPlanet < 0 || ship.TargetPlanet >= _game.Planets.Length)
                    continue;

                Planet origin = _game.Planets[ship.AssignedPlanet];
                Planet target = _game.Planets[ship.TargetPlanet];
                DrawDottedLine(
                    WorldToScreen(ship.RouteStart ?? new Vector2(origin.XPos, origin.YPos)),
                    WorldToScreen(new Vector2(target.XPos, target.YPos)),
                    _game.GalaxyZoom);
            }
        }

        private void DrawDottedLine(Vector2 start, Vector2 end, float zoom)
        {
            Vector2 delta = end - start;
            float length = delta.Length();
            if (length <= 0f || zoom <= 0f) return;

            Vector2 direction = delta / length;
            int dotSize = Constants.SHIP_ROUTE_DOT_SIZE;
            for (float distance = 0f; distance <= length; distance += Constants.SHIP_ROUTE_DOT_SPACING)
            {
                Vector2 position = start + direction * distance;
                var dot = new Rectangle(
                    (int)(position.X - dotSize / 2f),
                    (int)(position.Y - dotSize / 2f),
                    dotSize,
                    dotSize);
                _game._spriteBatch.Draw(_game._pixel, dot, Constants.SHIP_ROUTE_COLOR);
            }

            float arrowSpacing = Constants.SHIP_ROUTE_ARROW_SPACING * zoom;
            int arrowCount = Math.Max(1, (int)Math.Ceiling(length / arrowSpacing) - 1);
            for (int i = 1; i <= arrowCount; i++)
            {
                Vector2 arrowPosition = start + direction * (length * i / (arrowCount + 1));
                DrawRouteArrow(arrowPosition, direction);
            }
        }

        private void DrawRouteArrow(Vector2 tip, Vector2 direction)
        {
            Vector2 perpendicular = new(-direction.Y, direction.X);
            float backLength = Constants.SHIP_ROUTE_ARROW_SIZE * 0.7f;
            float halfWidth = Constants.SHIP_ROUTE_ARROW_SIZE * 0.7f;
            Vector2 back = -direction * backLength;
            _game._spriteBatch.DrawLine(
                _game._pixel,
                tip,
                tip + back + perpendicular * halfWidth,
                Constants.SHIP_ROUTE_COLOR,
                Constants.SHIP_ROUTE_ARROW_THICKNESS);
            _game._spriteBatch.DrawLine(
                _game._pixel,
                tip,
                tip + back - perpendicular * halfWidth,
                Constants.SHIP_ROUTE_COLOR,
                Constants.SHIP_ROUTE_ARROW_THICKNESS);
        }
    }
}
