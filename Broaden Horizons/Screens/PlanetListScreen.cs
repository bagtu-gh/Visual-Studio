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
        // Column positions, shared by the header and the cards
        private const int PlanetX = 160;
        private const int OwnerX = 350;
        private const int StatusX = 455;
        private const int TempX = 600;
        private const int FoodX = 710;
        private const int MaterialsX = 840;
        private const int EnergyX = 970;
        private const int ScienceX = 1100;
        private const int PopulationX = 1190;
        private const int UnitsX = 1450;
        private const int UnitsValueX = UnitsX + 12;

        private readonly BH _game;
        private Vector2 _scrollOffset = Vector2.Zero;

        // Same order as the Columns table
        private enum Column { Planet, Owner, Status, Temperature, Food, Materials, Energy, Science, Population, Units }

        private static readonly (int X, string Title)[] Columns =
        [
            (PlanetX, "Planet"),
            (OwnerX, "Owner"),
            (StatusX, "Status"),
            (TempX, "Temp."),
            (FoodX, "Food"),
            (MaterialsX, "Materials"),
            (EnergyX, "Energy"),
            (ScienceX, "Science"),
            (PopulationX, "Population"),
            (UnitsX, "Units"),
        ];

        private readonly ColumnSort _sort = new();

        public PlanetListScreen(BH game)
        {
            _game = game;
        }

        public void ResetSort() => _sort.Reset();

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
                for (int c = 0; c < Columns.Length; c++)
                {
                    if (!ListUI.HeaderBounds(_game, Columns[c].X, Columns[c].Title).Contains(point)) continue;

                    _sort.Click(c);
                    _scrollOffset.Y = 0;
                    return;
                }

                List<int> order = _sort.Order(_game.Planets.Length, SortKey);
                for (int row = 0; row < order.Count; row++)
                {
                    if (!ListUI.IsHovered(ListUI.CardBounds(row, _scrollOffset.Y), point)) continue;

                    int i = order[row];
                    var planet = _game.Planets[i];
                    if (_game.TryShowRivalCard(i)) return;
                    if (planet.Status == PlanetStatus.Owned || planet.Status == PlanetStatus.Explored)
                    {
                        _game.CurrentPlanet = i;
                        _game.CurrentState = BH.GameState.PlanetScreen;
                        _game.requireMouseRelease = true;
                        return;
                    }
                    if (planet.Status == PlanetStatus.Unexplored || planet.Status == PlanetStatus.ProbeEnRoute)
                    {
                        string message = planet.Status == PlanetStatus.ProbeEnRoute
                            ? $"A probe is traveling to {planet.Name}"
                            : $"{planet.Name} is not explored yet";
                        _game._messageManager.Show(message, MessageType.Info, null, "INFO");
                        return;
                    }
                }
            }

            // Scroll handling
            if (mouse.ScrollWheelValue != _game._prevMouse.ScrollWheelValue)
            {
                _scrollOffset.Y -= (mouse.ScrollWheelValue - _game._prevMouse.ScrollWheelValue) / ListUI.WheelScrollDivisor;
            }

            if (keyboard.IsKeyDown(Keys.Down)) _scrollOffset.Y += ListUI.KeyScrollSpeed;
            if (keyboard.IsKeyDown(Keys.Up)) _scrollOffset.Y -= ListUI.KeyScrollSpeed;

            _scrollOffset.Y = MathHelper.Clamp(_scrollOffset.Y, 0, GetMaxScroll());
        }

        private float GetMaxScroll() => ListUI.MaxScroll(_game.Planets.Length);

        // Value a planet is sorted by, or null when its card does not show it
        private IComparable SortKey(int planetIndex, int column)
        {
            Planet planet = _game.Planets[planetIndex];
            bool known = planet.Status == PlanetStatus.Owned || planet.Status == PlanetStatus.Explored;
            bool owned = planet.Status == PlanetStatus.Owned;

            return (Column)column switch
            {
                Column.Planet => (IComparable)planet.Name,
                Column.Owner => _game.KnownOwner(planet) is int owner && owner != Planet.NoOwner ? (IComparable)owner : null,
                Column.Status => planet.Status switch
                {
                    PlanetStatus.Owned => 0,
                    PlanetStatus.Explored => 1,
                    PlanetStatus.ProbeEnRoute => 2,
                    _ => 3
                },
                Column.Temperature => known ? (IComparable)planet.Temperature : null,
                Column.Food => owned ? (IComparable)planet.Food : null,
                Column.Materials => owned ? (IComparable)planet.Mat : null,
                Column.Energy => owned ? (IComparable)planet.Energy : null,
                Column.Science => owned ? (IComparable)_game._productionManager.CalculateProduction(planetIndex).Science : null,
                Column.Population => owned ? (IComparable)planet.Population : null,
                Column.Units => known ? (IComparable)_game._unitManager.GetUnitsOnPlanet(planetIndex).Count : null,
                _ => null
            };
        }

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

            for (int c = 0; c < Columns.Length; c++)
                ListUI.DrawColumnHeader(_game, _sort, c, Columns[c].X, Columns[c].Title);

            ListUI.BeginRows(_game);
            List<int> order = _sort.Order(_game.Planets.Length, SortKey);
            for (int row = 0; row < order.Count; row++)
            {
                Rectangle card = ListUI.CardBounds(row, _scrollOffset.Y);
                if (card.Bottom >= ListUI.RowsTop && card.Y <= Constants.SCREEN_HEIGHT)
                    DrawPlanetCard(_game.Planets[order[row]], order[row], card);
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
            int upper = card.Y + ListUI.CardUpperLine;
            int lower = card.Y + ListUI.CardLowerLine;

            // Planet: unknown ones are shown in grey, without details
            ListUI.DrawIcon(_game, planet.TextureId, card.X + 26, middle, 56, known ? planet.TintColor : ListUI.Grey);
            ListUI.DrawText(_game, _game._bitmapFont, planet.Name, PlanetX, upper, known ? ListUI.Text : ListUI.Muted);
            string details = known ? $"{planet.Dimens} regions, {planet.RegionBonuses.Count} bonus" : "??";
            ListUI.DrawText(_game, _game._bitmapFontTooltip, details, PlanetX, lower, ListUI.Muted);

            int ownerId = _game.KnownOwner(planet);
            if (ownerId == Planet.NoOwner)
                Missing(OwnerX, middle);
            else
                ListUI.DrawText(_game, _game._bitmapFont, Players.Name(ownerId), OwnerX, middle, Players.Color(ownerId));

            ListUI.DrawPill(_game, StatusX, middle, status, color);

            if (known)
            {
                TemperatureRange temperate = GameData.TemperateRange;
                int hotMax = GameData.TemperatureRanges.First(r => r.Name == "Hot").MaxTemp;
                Color heat = planet.Temperature < temperate.MinTemp ? ListUI.Blue
                    : planet.Temperature <= temperate.MaxTemp ? ListUI.Green
                    : planet.Temperature <= hotMax ? ListUI.Orange
                    : ListUI.Red;
                ListUI.DrawPill(_game, TempX, middle, $"{planet.Temperature} C", heat);
            }
            else
            {
                Missing(TempX, middle);
            }

            if (owned)
            {
                var production = _game._productionManager.CalculateProduction(planetIndex);
                DrawResource(TextureId.Food, FoodX, card, planet.Food, production.Food);
                DrawResource(TextureId.Materials, MaterialsX, card, planet.Mat, production.Materials);
                DrawResource(TextureId.Energy, EnergyX, card, planet.Energy, production.Energy);
                ListUI.DrawText(_game, _game._bitmapFont, Functions.GetSignedValue(production.Science), ScienceX, middle, ListUI.Cyan);

                int assigned = Functions.GetPlanetPopulation(planet, PopulationAllocationType.Assigned);
                int capacity = Functions.GetMaxPopulation(planet);
                string populationText = $"{assigned}/{planet.Population} " +
                    $"({Functions.GetPopModifier(planet, production.Food)}) - Max: {capacity}";
                ListUI.DrawText(_game, _game._bitmapFontTooltip, populationText, PopulationX, upper, ListUI.Text);
                DrawPopulationBar(PopulationX, lower - 3, assigned, planet.Population, capacity);
            }
            else
            {
                foreach (int x in new[] { FoodX, MaterialsX, EnergyX, ScienceX, PopulationX })
                    Missing(x, middle);
            }

            if (known)
            {
                int units = _game._unitManager.GetUnitsOnPlanet(planetIndex).Count;
                ListUI.DrawText(_game, _game._bitmapFont, units.ToString(), UnitsValueX, middle, units > 0 ? ListUI.Text : ListUI.Muted);
            }
            else
            {
                Missing(UnitsValueX, middle);
            }
        }

        private void DrawResource(TextureId icon, int x, Rectangle card, int stored, int change)
        {
            ListUI.DrawIcon(_game, icon, x, card.Center.Y, 32, Color.White);
            ListUI.DrawText(_game, _game._bitmapFont, stored.ToString(), x + 40, card.Y + ListUI.CardUpperLine, ListUI.Text);
            Color color = change > 0 ? ListUI.Green : change < 0 ? ListUI.Red : ListUI.Muted;
            ListUI.DrawText(_game, _game._bitmapFontTooltip, Functions.GetSignedValue(change), x + 40, card.Y + ListUI.CardLowerLine, color);
        }

        private void DrawPopulationBar(int x, int y, int assigned, int population, int capacity)
        {
            const int width = 150;
            int safeCapacity = Math.Max(1, capacity);
            int assignedPopulation = Math.Max(0, Math.Min(assigned, Math.Min(population, capacity)));
            int assignedWidth = (int)(width * assignedPopulation / (float)safeCapacity);

            ListUI.DrawBar(_game, x, y, width, population / (float)safeCapacity, ListUI.Orange);
            if (assignedWidth > 0)
                _game._spriteBatch.Draw(_game._pixel, new Rectangle(x, y, assignedWidth, ListUI.BarHeight), ListUI.Cyan);
        }

        private void Missing(int x, int centreY) =>
            ListUI.DrawText(_game, _game._bitmapFont, "-", x, centreY, ListUI.Muted);
    }
}
