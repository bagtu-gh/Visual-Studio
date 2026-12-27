using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons.Screens
{
    public class MegaprojectScreen
    {
        private const int CardHeight = 170;
        private const int CardStep = 184;
        private const int MaxPlanetsInDialog = 6;
        private const int MaxPlanetsInCard = 4;
        private const int NextTurnWidth = 360;
        private const int ProjectTextX = 160;
        private const int FoodTextX = 400;
        private const int MaterialsTextX = 600;
        private const int EnergyTextX = 800;
        private const int NextTurnX = 1000;
        private const int ResourceColumnWidth = 180;
        private const int ResourceBarMargin = 10;

        private readonly BH _game;

        public MegaprojectScreen(BH game)
        {
            _game = game;
        }

        private static Rectangle CardBounds(int index) =>
            new(ListUI.Left, ListUI.RowsTop + index * CardStep, ListUI.Width, CardHeight);

        private static Rectangle ButtonBounds(int index)
        {
            Rectangle card = CardBounds(index);
            return new Rectangle(card.Right - 210, card.Center.Y - 26, 180, 52);
        }

        private static Rectangle NextTurnBounds(int index) =>
            new(NextTurnX, CardBounds(index).Y, NextTurnWidth, CardHeight);

        private bool CanToggle(int index) =>
            !_game.State.ProjectDone[index] && MegaprojectManager.IsUnlocked(_game.Techs, index);

        public void Update(GameTime gameTime, KeyboardState keyboard, MouseState mouse)
        {
            _game.tooltipText = "";
            _game.mousePos = new Vector2(mouse.X, mouse.Y);
            if (_game._topBar.HandleTopBarTooltips(TopBarRenderer.TopBarMode.Global, _game.mousePos, _game.State.Turn,
                    _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction,
                    null, _game._productionManager.BuildGlobalProductionTooltip, null, -1, out string tooltip, out _))
            {
                _game.tooltipText = tooltip;
            }

            // The card only has room for a few planets: the full list is shown on mouse over
            for (int i = 0; i < MegaprojectRules.All.Count; i++)
            {
                if (CanToggle(i) && NextTurnBounds(i).Contains(_game.mousePos))
                    _game.tooltipText = string.Join("\n", Sources(i, int.MaxValue));
            }

            if (keyboard.IsKeyDown(Keys.Escape) && !_game.WasKeyDown(Keys.Escape) ||
                keyboard.IsKeyDown(Keys.M) && !_game.WasKeyDown(Keys.M))
            {
                _game.CurrentState = BH.GameState.GalaxyMap;
                return;
            }

            if (mouse.LeftButton != ButtonState.Pressed || _game._prevMouse.LeftButton != ButtonState.Released) return;

            for (int i = 0; i < MegaprojectRules.All.Count; i++)
            {
                if (CanToggle(i) && ButtonBounds(i).Contains(mouse.Position))
                {
                    Confirm(i);
                    return;
                }
            }
        }

        // ---------------------------------------------------------------- Confirmation

        // Stores expected when the turn ends: what is there now plus this turn's production
        private List<Contribution> EstimateNextTurn(int index)
        {
            var production = new Dictionary<Planet, ProductionBreakdown>();
            for (int i = 0; i < _game.Planets.Length; i++)
            {
                if (_game.Planets[i].Status == PlanetStatus.Owned)
                    production[_game.Planets[i]] = _game._productionManager.CalculateProduction(i);
            }

            return MegaprojectManager.Plan(_game.Planets, _game.State, index, p =>
                (p.Food + production[p].Food, p.Mat + production[p].Materials, p.Energy + production[p].Energy));
        }

        private void Confirm(int index)
        {
            Megaproject project = MegaprojectRules.All[index];

            if (_game.State.ActiveProject == index)
            {
                _game._messageManager.Show(
                    $"Stop building {project.Name}?\n\nNothing more will be taken from your planets.\nWhat has already been paid is kept.",
                    MessageType.Confirm, yes => { if (yes) _game.State.ActiveProject = -1; }, "STOP PROJECT");
                return;
            }

            var lines = new List<string>
            {
                $"Start building {project.Name}?",
                "Resources are taken at the end of each turn from your planets.",
                $"Each planet keeps {MegaprojectRules.KEEP_FOOD} Food, {MegaprojectRules.KEEP_MATERIALS} Materials and {MegaprojectRules.KEEP_ENERGY} Energy.",
                ""
            };
            lines.AddRange(Sources(index, MaxPlanetsInDialog));

            if (_game.State.ActiveProject >= 0)
                lines.Add($"This stops {MegaprojectRules.All[_game.State.ActiveProject].Name}; what it has paid is kept.");

            _game._messageManager.Show(string.Join("\n", lines), MessageType.Confirm,
                yes => { if (yes) _game.State.ActiveProject = index; }, "START PROJECT");
        }

        private IEnumerable<string> Sources(int index, int maxPlanets)
        {
            var plan = EstimateNextTurn(index);
            if (plan.Count == 0)
            {
                yield return "Next turn: nothing, no planet has more than what it keeps.";
                yield break;
            }

            yield return "Estimated next turn (Food / Materials / Energy):";
            foreach (Contribution c in plan.Take(maxPlanets))
                yield return $"{c.Planet.Name}: {c.Food} / {c.Materials} / {c.Energy}";
            if (plan.Count > maxPlanets)
                yield return $"and {plan.Count - maxPlanets} more planets";
        }

        // ---------------------------------------------------------------- Drawing

        public void Draw(GameTime gameTime)
        {
            _game.GraphicsDevice.Clear(ListUI.Background);
            _game._topBar.DrawTopBar(_game._spriteBatch, TopBarRenderer.TopBarMode.Global, _game.State.Turn,
                _game._techManager.GlobalScience, _game.Planets, _game._productionManager.CalculateProduction,
                background: ListUI.TopBar);

            int active = _game.State.ActiveProject;
            ListUI.DrawHeading(_game, "MEGAPROJECTS",
                (_game.State.ProjectDone.Count(done => done), "completed", ListUI.Green),
                (active >= 0 ? 1 : 0, "building", ListUI.Amber));

            ListUI.DrawText(_game, _game._bitmapFontTooltip,
                $"You can build one project at a time. Each turn it takes from your planets whatever exceeds {MegaprojectRules.KEEP_FOOD} Food, " +
                $"{MegaprojectRules.KEEP_MATERIALS} Materials and {MegaprojectRules.KEEP_ENERGY} Energy.",
                ListUI.Left, 135, ListUI.Muted);
            ListUI.DrawColumnHeader(_game, ProjectTextX, "Project");
            ListUI.DrawColumnHeader(_game, FoodTextX, "Food");
            ListUI.DrawColumnHeader(_game, MaterialsTextX, "Materials");
            ListUI.DrawColumnHeader(_game, EnergyTextX, "Energy");
            ListUI.DrawColumnHeader(_game, NextTurnX, "Next turn (Food / Materials / Energy)");

            for (int i = 0; i < MegaprojectRules.All.Count; i++)
                DrawProject(i);

            UIHelpers.DrawTooltip(_game._spriteBatch, _game.tooltipText, _game.mousePos, _game._bitmapFontTooltip, _game._pixel);
        }

        private void DrawProject(int index)
        {
            Megaproject project = MegaprojectRules.All[index];
            RuntimeState state = _game.State;
            int[] paid = state.ProjectPaid[index];
            bool done = state.ProjectDone[index];
            bool building = state.ActiveProject == index;
            bool unlocked = MegaprojectManager.IsUnlocked(_game.Techs, index);
            bool started = paid.Sum() > 0;

            var (status, color) = done ? ("Completed", ListUI.Green)
                : building ? ("Building", ListUI.Amber)
                : !unlocked ? ("Locked", ListUI.Grey)
                : started ? ("Stopped", ListUI.Orange)
                : ("Available", ListUI.Cyan);

            Rectangle card = CardBounds(index);
            ListUI.DrawCard(_game, card, color, false);
            ListUI.DrawIcon(_game, TextureId.UiProjects, card.X + 26, card.Center.Y, 64, color);

            ListUI.DrawText(_game, _game._bitmapFont, project.Name, ProjectTextX, card.Y + 32, unlocked ? ListUI.Text : ListUI.Muted);
            // The share already paid goes with the status
            string label = !done && started ? $"{status} {MegaprojectManager.PercentDone(state, index)}%" : status;
            ListUI.DrawPill(_game, ProjectTextX, card.Y + 72, label, color);
            ListUI.DrawText(_game, _game._bitmapFont, $"+{project.Points} points", ProjectTextX, card.Y + 112, ListUI.Amber);
            if (!unlocked)
                ListUI.DrawText(_game, _game._bitmapFontTooltip, $"Needs {_game.Techs[project.RequiredTech].Name}", ProjectTextX, card.Y + 146, ListUI.Muted);

            DrawResource(TextureId.Food, FoodTextX, card, done ? project.Food : paid[0], project.Food, project.MinTurns, color);
            DrawResource(TextureId.Materials, MaterialsTextX, card, done ? project.Materials : paid[1], project.Materials, project.MinTurns, color);
            DrawResource(TextureId.Energy, EnergyTextX, card, done ? project.Energy : paid[2], project.Energy, project.MinTurns, color);

            DrawNextTurn(index, card);

            if (CanToggle(index))
            {
                Rectangle button = ButtonBounds(index);
                bool hover = button.Contains(_game.mousePos);
                Color fill = building ? new Color(150, 60, 55) : Constants.UI_SELECTED;
                string buttonText = building ? "Stop" : started ? "Resume" : "Start";
                UIHelpers.DrawRoundedButton(_game._spriteBatch, _game._pixel, button, buttonText, fill, _game._bitmapFont,
                    outlineColor: hover ? ListUI.Text : fill);
            }
        }

        // How much each planet will give at the end of this turn (or would give, if the project were started)
        private void DrawNextTurn(int index, Rectangle card)
        {
            const int lineHeight = 22;
            int y = card.Y + 24;

            void Line(string text, Color color)
            {
                ListUI.DrawText(_game, _game._bitmapFontTooltip, text, NextTurnX, y, color);
                y += lineHeight;
            }

            if (!CanToggle(index))
            {
                Line(_game.State.ProjectDone[index] ? "Completed" : "Not available", ListUI.Muted);
                return;
            }

            bool building = _game.State.ActiveProject == index;
            var plan = EstimateNextTurn(index);
            if (plan.Count == 0)
            {
                Line("Nothing: no planet has resources to spare", ListUI.Orange);
                return;
            }

            Line($"{(building ? "Total" : "If started")}: {plan.Sum(c => c.Food)} / {plan.Sum(c => c.Materials)} / {plan.Sum(c => c.Energy)}",
                building ? ListUI.Amber : ListUI.Cyan);

            foreach (Contribution c in plan.Take(MaxPlanetsInCard))
                Line($"{c.Planet.Name}: {c.Food} / {c.Materials} / {c.Energy}", building ? ListUI.Text : ListUI.Muted);

            if (plan.Count > MaxPlanetsInCard)
                Line($"and {plan.Count - MaxPlanetsInCard} more planets", ListUI.Muted);
        }

        private void DrawResource(TextureId icon, int x, Rectangle card, int paid, int cost, int minTurns, Color color)
        {
            ListUI.DrawIcon(_game, icon, x, card.Center.Y - 14, 36, Color.White);
            ListUI.DrawText(_game, _game._bitmapFont, $"{paid} / {cost}", x + 46, card.Center.Y - 14, ListUI.Text);
            ListUI.DrawBar(_game, x + ResourceBarMargin, card.Center.Y + 16,
                ResourceColumnWidth - 2 * ResourceBarMargin, paid / (float)cost, color);
            string maxPerTurn = $"Max per turn: {MegaprojectManager.Instalment(cost, 0, minTurns)}";
            int labelX = x + (int)((ResourceColumnWidth - _game._bitmapFontTooltip.MeasureString(maxPerTurn).Width) / 2f);
            ListUI.DrawText(_game, _game._bitmapFontTooltip, maxPerTurn, labelX, card.Center.Y + 42, ListUI.Muted);
        }
    }
}
