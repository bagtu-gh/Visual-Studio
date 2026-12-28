using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.BitmapFonts;
using System;
using System.Linq;

namespace BroadenHorizons.Screens
{
    public class ShipListScreen
    {
        // Column positions, shared by the header and the cards
        private const int NameX = 160;
        private const int StatusX = 470;
        private const int RouteX = 700;
        private const int ArrivalX = 1150;
        private const int CargoX = 1330;

        private readonly BH _game;
        private Vector2 _scrollOffset = Vector2.Zero;
        public ShipListScreen(BH game)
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
                keyboard.IsKeyDown(Keys.I) && !_game.WasKeyDown(Keys.I))
            {
                _game.CurrentState = _game.PrevState == BH.GameState.PlanetScreen
                    ? BH.GameState.PlanetScreen
                    : BH.GameState.GalaxyMap;
                return;
            }

            // Scroll
            if (mouse.ScrollWheelValue != _game._prevMouse.ScrollWheelValue)
            {
                _scrollOffset.Y -= (mouse.ScrollWheelValue - _game._prevMouse.ScrollWheelValue) / ListUI.WheelScrollDivisor;
            }

            if (keyboard.IsKeyDown(Keys.Down)) _scrollOffset.Y += ListUI.KeyScrollSpeed;
            if (keyboard.IsKeyDown(Keys.Up)) _scrollOffset.Y -= ListUI.KeyScrollSpeed;

            _scrollOffset.Y = MathHelper.Clamp(_scrollOffset.Y, 0, GetMaxScroll());
        }

        private float GetMaxScroll() => ListUI.MaxScroll(_game._shipManager.Ships.Count);

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(ListUI.Background);
            _game._topBar.DrawTopBar(_game._spriteBatch, TopBarRenderer.TopBarMode.Global, _game.State.Turn,
                _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction,
                background: ListUI.TopBar);

            var ships = _game._shipManager.Ships;
            ListUI.DrawHeading(_game, "FLEET",
                (ships.Count, "ships", ListUI.Text),
                (ships.Count(s => s.Status == ShipStatus.Docked), "docked", ListUI.Green),
                (ships.Count(s => s.Status == ShipStatus.UnderConstruction), "building", ListUI.Amber),
                (ships.Count(s => s.Status == ShipStatus.InTransit), "in transit", ListUI.Cyan));

            ListUI.DrawColumnHeader(_game, NameX, "Ship");
            ListUI.DrawColumnHeader(_game, StatusX, "Status");
            ListUI.DrawColumnHeader(_game, RouteX, "Route");
            ListUI.DrawColumnHeader(_game, ArrivalX, "Arrival");
            ListUI.DrawColumnHeader(_game, CargoX, "Cargo");

            ListUI.BeginRows(_game);
            for (int i = 0; i < ships.Count; i++)
            {
                Rectangle card = ListUI.CardBounds(i, _scrollOffset.Y);
                if (card.Bottom >= ListUI.RowsTop && card.Y <= Constants.SCREEN_HEIGHT)
                    DrawShipCard(ships[i], card);
            }
            ListUI.EndRows(_game, ships.Count, _scrollOffset.Y);
        }

        private void DrawShipCard(Ship ship, Rectangle card)
        {
            ShipType shipType = GameData.ShipTypesByType[ship.TypeIndex];
            var (status, color) = ship.Status switch
            {
                ShipStatus.Docked => ("Docked", ListUI.Green),
                ShipStatus.UnderConstruction => ("Building", ListUI.Amber),
                ShipStatus.InTransit => ("In transit", ListUI.Cyan),
                _ => (ship.Status.ToString(), ListUI.Grey)
            };

            ListUI.DrawCard(_game, card, color, ListUI.IsHovered(card, _game.mousePos.ToPoint()));

            int middle = card.Center.Y;
            int upper = card.Y + ListUI.CardUpperLine;
            int lower = card.Y + ListUI.CardLowerLine;

            // Ship
            ListUI.DrawIcon(_game, shipType.TextureId, card.X + 24, middle, 58, Color.White);
            string name = string.IsNullOrEmpty(ship.Name) ? shipType.Name : ship.Name;
            ListUI.DrawText(_game, _game._bitmapFont, name, NameX, upper, ListUI.Text);
            ListUI.DrawText(_game, _game._bitmapFontTooltip, shipType.Name, NameX, lower, ListUI.Muted);

            ListUI.DrawPill(_game, StatusX, middle, status, color);

            // Route and arrival
            const int routeWidth = 380;
            string origin = _game.Planets[ship.AssignedPlanet].Name;
            int turn = _game.State.Turn;
            string arrival = "-";

            if (ship.Status == ShipStatus.InTransit && ship.TargetPlanet >= 0)
            {
                string destination = _game.Planets[ship.TargetPlanet].Name;
                float progress = (turn - ship.BeginTurnAction) / (float)Math.Max(1, ship.FinalTurnAction - ship.BeginTurnAction);
                ListUI.DrawText(_game, _game._bitmapFont, origin, RouteX, upper, ListUI.Text);
                int destinationWidth = (int)_game._bitmapFont.MeasureString(destination).Width;
                ListUI.DrawText(_game, _game._bitmapFont, destination, RouteX + routeWidth - destinationWidth, upper, ListUI.Text);
                ListUI.DrawBar(_game, RouteX, lower - 3, routeWidth, progress, color);

                int markerX = RouteX + (int)(routeWidth * MathHelper.Clamp(progress, 0f, 1f));
                _game._spriteBatch.Draw(_game._pixel, new Rectangle(markerX - 4, lower - 7, 8, 14), ListUI.Text);
                arrival = Turns(ship.FinalTurnAction - turn);
            }
            else if (ship.Status == ShipStatus.UnderConstruction)
            {
                ListUI.DrawText(_game, _game._bitmapFont, origin, RouteX, upper, ListUI.Text);
                var order = _game.TurnActions.FirstOrDefault(a => a.ActionType == ActionType.BuildingShip && a.ID == ship.ID);
                if (order != null)
                {
                    float progress = (turn - order.ActionTurn) / (float)Math.Max(1, order.TurnFinal - order.ActionTurn);
                    ListUI.DrawBar(_game, RouteX, lower - 3, routeWidth, progress, color);
                    arrival = $"ready in {Turns(order.TurnFinal - turn)}";
                }
            }
            else
            {
                ListUI.DrawText(_game, _game._bitmapFont, origin, RouteX, middle, ListUI.Text);
            }

            ListUI.DrawText(_game, _game._bitmapFont, arrival, ArrivalX, middle, arrival == "-" ? ListUI.Muted : ListUI.Amber);

            // Cargo
            if (shipType.Type == ShipTypeEnum.Freighter)
            {
                ListUI.DrawIcon(_game, TextureId.Food, CargoX, middle, 28, Color.White);
                ListUI.DrawText(_game, _game._bitmapFont, ship.CargoFood.ToString(), CargoX + 34, middle, ListUI.Text);
                ListUI.DrawIcon(_game, TextureId.Materials, CargoX + 80, middle, 28, Color.White);
                ListUI.DrawText(_game, _game._bitmapFont, ship.CargoMat.ToString(), CargoX + 114, middle, ListUI.Text);
            }
            else
            {
                ListUI.DrawText(_game, _game._bitmapFont, "-", CargoX, middle, ListUI.Muted);
            }
        }

        private static string Turns(int turns) => turns == 1 ? "1 turn" : $"{Math.Max(0, turns)} turns";
    }
}
