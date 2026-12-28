using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.BitmapFonts;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    /// <summary>
    /// Centralized renderer for the top information bar.
    /// Keeps layout and drawing consistent across Galaxy, Planet, and Tech screens.
    /// </summary>
    public sealed class TopBarRenderer
    {
        private const float ICON_MARGIN = 5f;   // above and below the resource icons

        private readonly BitmapFont _font;
        private readonly Texture2D _pixel;
        private readonly Dictionary<TextureId, Texture2D> _textures;

        private const TextureId TEX_FOOD = TextureId.Food;
        private const TextureId TEX_MAT = TextureId.Materials;
        private const TextureId TEX_SCI = TextureId.Science;
        private const TextureId TEX_ENE = TextureId.Energy;

        /// <summary>Text at the left of the bar, given the turn and whether there is little room.</summary>
        public Func<int, bool, string> StatusLabel { get; init; }

        /// <summary>Tooltip of that text.</summary>
        public Func<string> StatusTooltip { get; init; }

        private string GetStatusLabel(TopBarMode mode, int turn) =>
            StatusLabel?.Invoke(turn, mode == TopBarMode.Planet) ?? $"TURN: {turn}";

        private static string GetPopulationText(Planet planet, int foodDelta) =>
            $"POP: {Functions.GetPlanetPopulation(planet, PopulationAllocationType.Assigned)}/{planet.Population} " +
            $"({Functions.GetPopModifier(planet, foodDelta)}) - Max: {Functions.GetMaxPopulation(planet)}";

        public enum TopBarMode
        {
            Global,
            Planet
        }

        private static readonly (TextureId texId, ResourceType type)[] ResourceIcons =
        [
            (TEX_FOOD, ResourceType.Food),
            (TEX_MAT, ResourceType.Materials),
            (TEX_SCI, ResourceType.Science),
            (TEX_ENE, ResourceType.Energy)
        ];

        // Amount stored on a planet (science is a global pool, not stored per planet)
        private static int GetStoredAmount(ResourceType type, Planet planet) => type switch
        {
            ResourceType.Food => planet.Food,
            ResourceType.Materials => planet.Mat,
            ResourceType.Energy => planet.Energy,
            _ => 0
        };

        private static int GetDisplayedValue(TopBarMode mode, ResourceType type, int globalScience,
            IReadOnlyList<Planet> planets, int planetIndex)
        {
            if (type == ResourceType.Science)
                return globalScience;

            if (mode == TopBarMode.Global)
                return planets.Where(p => p.Status == PlanetStatus.Owned).Sum(p => GetStoredAmount(type, p));

            if (planetIndex < 0 || planetIndex >= planets.Count) throw new ArgumentException("Invalid planet index for Planet mode");
            return GetStoredAmount(type, planets[planetIndex]);
        }

        public TopBarRenderer(BitmapFont font, Dictionary<TextureId, Texture2D> textures, Texture2D pixel)
        {
            _font = font;
            _textures = textures;
            _pixel = pixel;
        }

        /// <summary>
        /// Unified method to draw the top bar in either Global or Planet mode.
        /// </summary>
        public void DrawTopBar(
            SpriteBatch sb,
            TopBarMode mode,
            int turn,
            int globalScience,
            IReadOnlyList<Planet> planets,
            Func<int, ResourceType, int> calcResourceTurn,
            int planetIndex = -1,
            Color? background = null)
        {
            var bg = background ?? Constants.TOP_BAR_COLOR;

            // Background bar
            sb.Draw(_pixel, new Rectangle(0, 0, Constants.SCREEN_WIDTH, Constants.TOP_BAR_HEIGHT), bg);

            // Left: "TURN: X"
            float textTopPad = (Constants.TOP_BAR_HEIGHT - _font.MeasureString("A").Height) / 2f;
            string status = GetStatusLabel(mode, turn);
            sb.DrawString(_font, status,
                new Vector2(Constants.PLANET_TOP_BAR_LEFT_PAD, textTopPad), Color.White);

            float startX = _font.MeasureString(status).Width
                            + Constants.PLANET_TOP_BAR_LEFT_PAD
                            + Constants.PLANET_TOP_BAR_TEXT_DIST;
            float currentX = startX;

            // Resources
            foreach (var (texId, resourceType) in ResourceIcons)
            {
                var tex = _textures[texId];
                float scale = (Constants.TOP_BAR_HEIGHT - 2f * ICON_MARGIN) / tex.Height;
                float iconWidth = tex.Width * scale;

                // Draw icon
                sb.Draw(tex, new Vector2(currentX, ICON_MARGIN), null, Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

                int value = GetDisplayedValue(mode, resourceType, globalScience, planets, planetIndex);
                int delta = calcResourceTurn(mode == TopBarMode.Global ? -1 : planetIndex, resourceType);

                string labelText = $"{value} ({Functions.GetSignedValue(delta)})";
                float labelSize = _font.MeasureString(labelText).Width;

                // Draw text to the right of the icon
                float textX = currentX + iconWidth + Constants.PLANET_TOP_BAR_IMGTEXT_PAD;
                sb.DrawString(_font, labelText, new Vector2(textX, textTopPad), Color.White);

                currentX += iconWidth + Constants.PLANET_TOP_BAR_IMGTEXT_PAD + labelSize + Constants.PLANET_TOP_BAR_IMGTEXT_PAD;
            }

            // For Planet mode, add population and temperature
            if (mode == TopBarMode.Planet)
            {
                var currentPlanet = planets[planetIndex];
                // Prepare and draw the temperature text
                var dataList = Functions.GetTemperatureRangeData(currentPlanet.Temperature);
                string tempText = $"TEMP: {currentPlanet.Temperature} ({dataList.Name})";
                float tempTextWidth = _font.MeasureString(tempText).Width;
                float tempX = Constants.SCREEN_WIDTH - Constants.PLANET_TOP_BAR_TEXT_DIST - tempTextWidth;
                float tempY = (Constants.TOP_BAR_HEIGHT - _font.MeasureString(tempText).Height) / 2f;
                sb.DrawString(_font, tempText, new Vector2(tempX, tempY), Color.White);

                // Prepare and draw the population text
                string popText = GetPopulationText(currentPlanet, calcResourceTurn(planetIndex, ResourceType.Food));
                float popTextWidth = _font.MeasureString(popText).Width;
                float popX = tempX - Constants.PLANET_TOP_BAR_TEXT_DIST - popTextWidth;
                float popY = tempY;
                sb.DrawString(_font, popText, new Vector2(popX, popY), Color.White);

                //Prepare and draw planet size
                string sizeText = $"SIZE: {currentPlanet.Dimens}";
                float sizeTextWidth = _font.MeasureString(sizeText).Width;
                float sizeX = popX - Constants.PLANET_TOP_BAR_TEXT_DIST - sizeTextWidth;
                float sizeY = tempY;
                sb.DrawString(_font, sizeText, new Vector2(sizeX, sizeY), Color.White);
            }
        }

        /// <summary>
        /// Unified method to handle tooltips for the top bar resources.
        /// Returns true if a tooltip was set, and sets tooltipText and tooltipPos.
        /// </summary>
        public bool HandleTopBarTooltips(
            TopBarMode mode,
            Vector2 mousePos,
            int turn,
            int globalScience,
            IReadOnlyList<Planet> planets,
            Func<int, ResourceType, int> calcResourceTurn,
            Func<int, ResourceType, string> getProductionTooltip,
            Func<ResourceType, string> buildGlobalProductionTooltip,
            Func<int, string> getPopulationTooltip,
            int planetIndex,
            out string tooltipText,
            out Vector2 tooltipPos)
        {
            tooltipText = "";
            tooltipPos = Vector2.Zero;

            float statusWidth = Constants.PLANET_TOP_BAR_LEFT_PAD + _font.MeasureString(GetStatusLabel(mode, turn)).Width;
            if (StatusTooltip != null && new Rectangle(0, 0, (int)statusWidth, Constants.TOP_BAR_HEIGHT).Contains(mousePos))
            {
                tooltipText = StatusTooltip();
                tooltipPos = mousePos + new Vector2(20, 20);
                return true;
            }

            var (rects, populationRect) = GetTopBarRects(mode, turn, globalScience, planets, calcResourceTurn, planetIndex);

            foreach (var (_, resourceType) in ResourceIcons)
            {
                if (rects.TryGetValue(resourceType, out Rectangle rect) && rect.Contains(mousePos))
                {
                    if (mode == TopBarMode.Global)
                    {
                        tooltipText = buildGlobalProductionTooltip(resourceType);
                    }
                    else // Planet
                    {
                        if (planetIndex >= 0 && planetIndex < planets.Count)
                        {
                            tooltipText = getProductionTooltip(planetIndex, resourceType);
                        }
                    }
                    tooltipPos = mousePos + new Vector2(20, 20);
                    return true;
                }
            }

            if (mode == TopBarMode.Planet && populationRect.HasValue && populationRect.Value.Contains(mousePos))
            {
                if (planetIndex >= 0 && planetIndex < planets.Count && getPopulationTooltip != null)
                {
                    tooltipText = getPopulationTooltip(planetIndex);
                    tooltipPos = mousePos + new Vector2(20, 20);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Unified method to get rectangles for top bar resources.
        /// </summary>
        private (Dictionary<ResourceType, Rectangle> resources, Rectangle? population) GetTopBarRects(
            TopBarMode mode,
            int turn,
            int globalScience,
            IReadOnlyList<Planet> planets,
            Func<int, ResourceType, int> calcResourceTurn,
            int planetIndex)
        {
            var rects = new Dictionary<ResourceType, Rectangle>();
            Rectangle? populationRect = null;

            // top text vertical alignment
            float textTopPad = (Constants.TOP_BAR_HEIGHT - _font.MeasureString("A").Height) / 2f;

            // starting X after "TURN: X"
            float startX = _font.MeasureString(GetStatusLabel(mode, turn)).Width
                            + Constants.PLANET_TOP_BAR_LEFT_PAD
                            + Constants.PLANET_TOP_BAR_TEXT_DIST;

            //float resourceSpacing = 150f;
            float currentX = startX;

            // resources in the exact order required
            foreach (var (texId, resourceType) in ResourceIcons)
            {
                var tex = _textures[texId];
                float scale = (Constants.TOP_BAR_HEIGHT - 2f * ICON_MARGIN) / tex.Height;
                float iconWidth = tex.Width * scale;

                int value = GetDisplayedValue(mode, resourceType, globalScience, planets, planetIndex);
                int delta = calcResourceTurn(mode == TopBarMode.Global ? -1 : planetIndex, resourceType);

                string labelText = $"{value} ({Functions.GetSignedValue(delta)})";
                float labelSize = _font.MeasureString(labelText).Width;

                int rectW = (int)(iconWidth + Constants.PLANET_TOP_BAR_IMGTEXT_PAD + labelSize);
                rects[resourceType] = new Rectangle((int)currentX, 0, rectW, Constants.TOP_BAR_HEIGHT);

                currentX += iconWidth + Constants.PLANET_TOP_BAR_IMGTEXT_PAD + labelSize + Constants.PLANET_TOP_BAR_IMGTEXT_PAD;
            }

            if (mode == TopBarMode.Planet)
            {
                var currentPlanet = planets[planetIndex];
                var dataList = Functions.GetTemperatureRangeData(currentPlanet.Temperature);

                string sizeText = $"SIZE: {currentPlanet.Dimens}";
                string popText = GetPopulationText(currentPlanet, calcResourceTurn(planetIndex, ResourceType.Food));
                string tempText = $"TEMP: {currentPlanet.Temperature} ({dataList.Name})";
                float sizeTextWidth = _font.MeasureString(sizeText).Width;
                float sizeX = Constants.SCREEN_WIDTH - Constants.PLANET_TOP_BAR_TEXT_DIST - sizeTextWidth;
                float tempTextWidth = _font.MeasureString(tempText).Width;
                float tempX = Constants.SCREEN_WIDTH - Constants.PLANET_TOP_BAR_TEXT_DIST - tempTextWidth;
                float popTextWidth = _font.MeasureString(popText).Width;
                float popX = tempX - Constants.PLANET_TOP_BAR_TEXT_DIST - popTextWidth;

                populationRect = new Rectangle((int)popX, 0, (int)popTextWidth, Constants.TOP_BAR_HEIGHT);
            }

            return (rects, populationRect);
        }
    }
}