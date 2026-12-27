using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.BitmapFonts;
using System;
using System.Linq;

namespace BroadenHorizons.Screens
{
    public class PlanetListScreen
    {
        private readonly BH _game;
        private Vector2 _scrollOffset = Vector2.Zero;

        public PlanetListScreen(BH game)
        {
            _game = game;
        }

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            _game.tooltipText = "";

            // Top bar tooltips (per-planet food/materials/science/energy). These screens drew the bar
            // but never asked it for a tooltip, nor drew one.
            _game.mousePos = new Vector2(mouse.X, mouse.Y);
            if (_game._topBar.HandleTopBarTooltips(TopBarRenderer.TopBarMode.Global, _game.mousePos, _game.State.Turn,
                    _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction,
                    null, _game._productionManager.BuildGlobalProductionTooltip, null, -1, out string topBarTooltip, out Vector2 topBarTooltipPos))
            {
                _game.tooltipText = topBarTooltip;
            }

            if (keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape) ||
                keyboard.IsKeyDown(Keys.P) && !_game.WasKeyDown(Keys.P))
            {
                _game.CurrentState = BH.GameState.GalaxyMap;
                return;
            }

            // Clicking on a planet row goes to that planet's screen (only if explored/owned)
            if (mouse.LeftButton == ButtonState.Pressed && _game._prevMouse.LeftButton == ButtonState.Released)
            {
                Point point = mouse.Position;
                for (int i = 0; i < _game.Planets.Length; i++)
                {
                    if (!ListUI.IsHovered(ListUI.CardBounds(i, _scrollOffset.Y), point)) continue;

                    var planet = _game.Planets[i];
                    if (planet.Status == PlanetStatus.Owned || planet.Status == PlanetStatus.Explored)
                    {
                        _game.CurrentPlanet = i;
                        _game.CurrentState = BH.GameState.PlanetScreen;
                        _game.requireMouseRelease = true;
                        return;
                    }
                    if (planet.Status == PlanetStatus.Unexplored)
                    {
                        _game._messageManager.Show($"{planet.Name} is not explored yet", MessageType.Info, null, "INFO");
                        return;
                    }
                }
            }

            // Scroll handling
            if (mouse.ScrollWheelValue != _game._prevMouse.ScrollWheelValue)
            {
                _scrollOffset.Y -= (mouse.ScrollWheelValue - _game._prevMouse.ScrollWheelValue) / 4f;
            }

            if (keyboard.IsKeyDown(Keys.Down)) _scrollOffset.Y += 20f;
            if (keyboard.IsKeyDown(Keys.Up)) _scrollOffset.Y -= 20f;

            _scrollOffset.Y = MathHelper.Clamp(_scrollOffset.Y, 0, GetMaxScroll());
        }

        private float GetMaxScroll() => ListUI.MaxScroll(_game.Planets.Length);

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(ListUI.Background);
            _game._topBar.DrawTopBar(_game._spriteBatch, TopBarRenderer.TopBarMode.Global, _game.State.Turn,
                _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction,
                background: ListUI.TopBar);

            ListUI.DrawHeading(_game, "PLANETS",
                (_game.Planets.Length, "planets", ListUI.Text),
                (_game.Planets.Count(p => p.Status == PlanetStatus.Owned), "owned", ListUI.Green),
                (_game.Planets.Count(p => p.Status == PlanetStatus.Explored), "explored", ListUI.Cyan));

            ListUI.DrawColumnHeader(_game, 160, "Planet");
            ListUI.DrawColumnHeader(_game, 380, "Status");
            ListUI.DrawColumnHeader(_game, 540, "Temp.");
            ListUI.DrawColumnHeader(_game, 690, "Food");
            ListUI.DrawColumnHeader(_game, 850, "Materials");
            ListUI.DrawColumnHeader(_game, 1010, "Energy");
            ListUI.DrawColumnHeader(_game, 1150, "Science");
            ListUI.DrawColumnHeader(_game, 1250, "Population");
            ListUI.DrawColumnHeader(_game, 1450, "Units");

            ListUI.BeginRows(_game);
            for (int i = 0; i < _game.Planets.Length; i++)
            {
                Rectangle card = ListUI.CardBounds(i, _scrollOffset.Y);
                if (card.Bottom >= ListUI.RowsTop && card.Y <= Constants.SCREEN_HEIGHT)
                    DrawPlanetCard(_game.Planets[i], i, card);
            }
            ListUI.EndRows(_game, _game.Planets.Length, _scrollOffset.Y);
        }

        private void DrawPlanetCard(Planet planet, int planetIndex, Rectangle card)
        {
            bool known = planet.Status == PlanetStatus.Owned || planet.Status == PlanetStatus.Explored;
            bool owned = planet.Status == PlanetStatus.Owned;
            var (status, color) = planet.Status switch
            {
                PlanetStatus.Owned => ("Owned", ListUI.Green),
                PlanetStatus.Explored => ("Explored", ListUI.Cyan),
                PlanetStatus.Unexplored => ("Unexplored", ListUI.Grey),
                _ => ("Probe sent", ListUI.Amber)
            };

            ListUI.DrawCard(_game, card, color, ListUI.IsHovered(card, _game.mousePos.ToPoint()));

            int middle = card.Center.Y;
            int upper = card.Y + 28;
            int lower = card.Y + 56;

            // Planet: unknown ones are shown in grey, without details
            ListUI.DrawIcon(_game, planet.TextureId, card.X + 26, middle, 56, known ? planet.TintColor : ListUI.Grey);
            ListUI.DrawText(_game, _game._bitmapFont, planet.Name, 160, upper, known ? ListUI.Text : ListUI.Muted);
            string details = known ? $"{planet.Dimens} regions, {planet.RegionBonuses.Count} bonus" : "??";
            ListUI.DrawText(_game, _game._bitmapFontTooltip, details, 160, lower, ListUI.Muted);

            ListUI.DrawPill(_game, 380, middle, status, color);

            if (known)
            {
                Color heat = planet.Temperature < 16 ? ListUI.Blue
                    : planet.Temperature <= 40 ? ListUI.Green
                    : planet.Temperature <= 65 ? ListUI.Orange
                    : ListUI.Red;
                ListUI.DrawPill(_game, 540, middle, $"{planet.Temperature} C", heat);
            }
            else
            {
                Missing(540, middle);
            }

            if (owned)
            {
                var production = _game._productionManager.CalculateProduction(planetIndex);
                DrawResource(TextureId.Food, 690, card, planet.Food, production.Food);
                DrawResource(TextureId.Materials, 850, card, planet.Mat, production.Materials);
                DrawResource(TextureId.Energy, 1010, card, planet.Energy, production.Energy);
                ListUI.DrawText(_game, _game._bitmapFont, Functions.GetSignedValue(production.Science), 1150, middle, ListUI.Cyan);

                int assigned = Functions.GetPlanetPopulation(planet, PopulationAllocationType.Assigned);
                int capacity = Functions.GetMaxPopulation(planet);
                string populationText = $"{assigned}/{planet.Population} " +
                    $"({Functions.GetPopModifier(planet, production.Food)}) - Max: {capacity}";
                ListUI.DrawText(_game, _game._bitmapFontTooltip, populationText, 1250, upper, ListUI.Text);
                DrawPopulationBar(1250, lower - 3, assigned, planet.Population, capacity);
            }
            else
            {
                foreach (int x in new[] { 690, 850, 1010, 1150, 1250 })
                    Missing(x, middle);
            }

            if (known)
            {
                int units = _game._unitManager.GetUnitsOnPlanet(planetIndex).Count;
                ListUI.DrawText(_game, _game._bitmapFont, units.ToString(), 1462, middle, units > 0 ? ListUI.Text : ListUI.Muted);
            }
            else
            {
                Missing(1462, middle);
            }
        }

        private void DrawResource(TextureId icon, int x, Rectangle card, int stored, int change)
        {
            ListUI.DrawIcon(_game, icon, x, card.Center.Y, 32, Color.White);
            ListUI.DrawText(_game, _game._bitmapFont, stored.ToString(), x + 40, card.Y + 28, ListUI.Text);
            Color color = change > 0 ? ListUI.Green : change < 0 ? ListUI.Red : ListUI.Muted;
            ListUI.DrawText(_game, _game._bitmapFontTooltip, Functions.GetSignedValue(change), x + 40, card.Y + 56, color);
        }

        private void DrawPopulationBar(int x, int y, int assigned, int population, int capacity)
        {
            const int width = 150;
            int safeCapacity = Math.Max(1, capacity);
            int assignedPopulation = Math.Max(0, Math.Min(assigned, Math.Min(population, capacity)));
            int assignedWidth = (int)(width * assignedPopulation / (float)safeCapacity);

            ListUI.DrawBar(_game, x, y, width, population / (float)safeCapacity, ListUI.Orange);
            if (assignedWidth > 0)
                _game._spriteBatch.Draw(_game._pixel, new Rectangle(x, y, assignedWidth, 6), ListUI.Cyan);
        }

        private void Missing(int x, int centreY) =>
            ListUI.DrawText(_game, _game._bitmapFont, "-", x, centreY, ListUI.Muted);
    }
}
