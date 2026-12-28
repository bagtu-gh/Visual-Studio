using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.BitmapFonts;
using System;
using System.Collections.Generic;

namespace BroadenHorizons
{
    public static class UIHelpers
    {
        // Icons are drawn much smaller than their source images: shrinking blends between mipmap levels,
        // while enlarging and 1:1 drawing (fonts) stay sharp.
        public static readonly SamplerState IconSamplerState = new SamplerState
        {
            Filter = TextureFilter.MinLinearMagPointMipLinear,
            AddressU = TextureAddressMode.Clamp,
            AddressV = TextureAddressMode.Clamp
        };

        private static readonly Dictionary<(int width, int height), Texture2D> roundedButtonTextureCache = new();

        // Created once instead of once per frame wherever a clipped (scissor) batch is needed.
        public static readonly RasterizerState ScissorRasterizerState = new RasterizerState { ScissorTestEnable = true };

        // Icon buttons, from left to right; the name and shortcut key are shown on mouse over
        private static readonly (TextureId Icon, string Tooltip)[] GalaxyButtons =
        [
            (TextureId.UiLog, "Turn Log (L)"),
            (TextureId.UiShips, "Ships (I)"),
            (TextureId.UiPlanets, "Planets (P)"),
            (TextureId.UiTech, "Tech Tree (T)"),
            (TextureId.UiProjects, "Megaprojects (M)"),
            (TextureId.UiHelp, "Help (H)"),
            (TextureId.UiEndTurn, "End Turn (E)")
        ];
        private const int TechTreeButtonIndex = 3;
        private const int EndTurnButtonIndex = 6;
        private static readonly Rectangle[] GalaxyButtonRects = BuildGalaxyButtonRects();

        private static Rectangle[] BuildGalaxyButtonRects()
        {
            int y = (Constants.TOP_BAR_HEIGHT - Constants.TOP_BAR_BUTTON_HEIGHT) / 2;
            var rects = new Rectangle[GalaxyButtons.Length];
            for (int i = 0; i < rects.Length; i++)
            {
                int fromRight = rects.Length - i;
                int x = Constants.SCREEN_WIDTH - Constants.TOP_BAR_BUTTON_SPACING
                      - Constants.TOP_BAR_BUTTON_WIDTH * fromRight
                      - Constants.TOP_BAR_BUTTON_SPACING * (fromRight - 1);
                rects[i] = new Rectangle(x, y, Constants.TOP_BAR_BUTTON_WIDTH, Constants.TOP_BAR_BUTTON_HEIGHT);
            }
            return rects;
        }

        public static void RequestEndTurn(MessageManager messageManager, Action<GameTime> endTurnAction, List<Tech> techs, int globalScience, GameTime gameTime)
        {
            if (Tech.HasTechTreeActions(techs, globalScience))
            {
                messageManager.Show("Research actions are available. End turn anyway?", MessageType.Confirm, result =>
                {
                    if (result) endTurnAction?.Invoke(gameTime);
                }, "END TURN CONFIRMATION", true);
            }
            else
            {
                messageManager.Show("End turn?", MessageType.Confirm, result =>
                {
                    if (result) endTurnAction?.Invoke(gameTime);
                }, "END TURN CONFIRMATION");
            }
        }

        /// <summary>Name and shortcut of the top bar button under the mouse, or null if there is none.</summary>
        public static string GetGalaxyButtonTooltip(Vector2 mousePos)
        {
            for (int i = 0; i < GalaxyButtonRects.Length; i++)
            {
                if (GalaxyButtonRects[i].Contains(mousePos))
                    return GalaxyButtons[i].Tooltip;
            }
            return null;
        }

        public static void DrawGalaxyMapButtons(SpriteBatch spriteBatch, Texture2D pixel, BitmapFont font, Vector2 mousePos,
            bool highlightTechTree, bool highlightEndTurn, Dictionary<TextureId, Texture2D> textures)
        {
            for (int i = 0; i < GalaxyButtonRects.Length; i++)
            {
                Color normal = Constants.TOP_BAR_BUTTON_COLOR;
                Color hover = Constants.TOP_BAR_BUTTON_HIGHLIGHT_COLOR;
                if ((i == TechTreeButtonIndex && highlightTechTree) ||
                    (i == EndTurnButtonIndex && highlightEndTurn))
                {
                    normal = Constants.TOP_BAR_BUTTON_COLOR_MSG;
                    hover = Constants.TOP_BAR_BUTTON_HIGHLIGHT_COLOR_MSG;
                }
                Color buttonColor = GalaxyButtonRects[i].Contains(mousePos) ? hover : normal;
                DrawRoundedButton(spriteBatch, pixel, GalaxyButtonRects[i], "", buttonColor, font);

                Rectangle button = GalaxyButtonRects[i];
                int size = Constants.TOP_BAR_ICON_SIZE;
                spriteBatch.Draw(textures[GalaxyButtons[i].Icon],
                    new Rectangle(button.Center.X - size / 2, button.Center.Y - size / 2, size, size), Color.White);
            }
        }

        public static void UpdateGalaxyMapButtons(GameTime gameTime, MouseState mouse, MouseState prevMouse, MessageManager messageManager, Action<GameTime> endTurnAction, Action switchToTechTree, Action switchToPlanetList, Action switchToShipsList, Action showProjects, List<Tech> techs, int globalScience)
        {
            if (mouse.LeftButton != ButtonState.Pressed || prevMouse.LeftButton != ButtonState.Released) return;

            Point click = mouse.Position;
            for (int i = 0; i < GalaxyButtonRects.Length; i++)
            {
                if (!GalaxyButtonRects[i].Contains(click)) continue;

                switch (i)
                {
                    case 0: messageManager.ShowTurnLog(); break;
                    case 1: switchToShipsList?.Invoke(); break;
                    case 2: switchToPlanetList?.Invoke(); break;
                    case 3: switchToTechTree?.Invoke(); break;
                    case 4: showProjects?.Invoke(); break;
                    case 5: messageManager.Show(Constants.HELP_TEXT, MessageType.Help, null, "HELP"); break;
                    case EndTurnButtonIndex: RequestEndTurn(messageManager, endTurnAction, techs, globalScience, gameTime); break;
                }
                break;
            }
        }

        public static void DrawRoundedButton(SpriteBatch spriteBatch, Texture2D pixel, Rectangle rect, string text,
            Color baseColor, BitmapFont font, bool isHighlighted = false, Color? textColor = null, Color? outlineColor = null)
        {
            Color fillColor = isHighlighted ? Color.Lerp(baseColor, Color.White, 0.25f) : baseColor;
            Color borderColor = isHighlighted ? Color.White : outlineColor ?? Color.Lerp(baseColor, Color.Black, 0.3f);

            // Draw rounded border using cached texture, then inset fill to create the border effect.
            Texture2D roundedTex = GetOrCreateRoundedButtonTexture(spriteBatch.GraphicsDevice, rect.Width, rect.Height);
            spriteBatch.Draw(roundedTex, rect, borderColor);

            Rectangle innerRect = new Rectangle(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4);
            if (innerRect.Width > 0 && innerRect.Height > 0)
            {
                Texture2D innerTex = GetOrCreateRoundedButtonTexture(spriteBatch.GraphicsDevice, innerRect.Width, innerRect.Height);
                spriteBatch.Draw(innerTex, innerRect, fillColor);
            }

            // Draw text centered
            Vector2 textSize = font.MeasureString(text);
            Vector2 textPos = new Vector2(
                rect.X + (rect.Width - textSize.X) / 2,
                rect.Y + (rect.Height - textSize.Y) / 2
            );

            spriteBatch.DrawString(font, text, textPos, textColor ?? Color.White);
        }

        private static Texture2D GetOrCreateRoundedButtonTexture(GraphicsDevice graphics, int width, int height)
        {
            var key = (width, height);
            if (roundedButtonTextureCache.TryGetValue(key, out Texture2D cachedTexture) && cachedTexture != null)
            {
                return cachedTexture;
            }

            Texture2D tex = CreateRoundedButtonTexture(graphics, width, height);
            roundedButtonTextureCache[key] = tex;
            return tex;
        }

        private static Texture2D CreateRoundedButtonTexture(GraphicsDevice graphics, int width, int height)
        {
            Texture2D tex = new Texture2D(graphics, width, height);
            Color[] data = new Color[width * height];

            Color baseFill = new Color(255, 255, 255, 255);
            int radius = 8;
            int rSquared = radius * radius;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool transparent = false;

                    // Top-left corner
                    if (x < radius && y < radius)
                    {
                        int dx = radius - x;
                        int dy = radius - y;
                        if (dx * dx + dy * dy > rSquared)
                            transparent = true;
                    }
                    // Top-right
                    else if (x >= width - radius && y < radius)
                    {
                        int dx = x - (width - radius - 1);
                        int dy = radius - y;
                        if (dx * dx + dy * dy > rSquared)
                            transparent = true;
                    }
                    // Bottom-left
                    else if (x < radius && y >= height - radius)
                    {
                        int dx = radius - x;
                        int dy = y - (height - radius - 1);
                        if (dx * dx + dy * dy > rSquared)
                            transparent = true;
                    }
                    // Bottom-right
                    else if (x >= width - radius && y >= height - radius)
                    {
                        int dx = x - (width - radius - 1);
                        int dy = y - (height - radius - 1);
                        if (dx * dx + dy * dy > rSquared)
                            transparent = true;
                    }

                    data[x + y * width] = transparent ? Color.Transparent : baseFill;
                }
            }

            tex.SetData(data);
            return tex;
        }

        private static readonly Dictionary<float, Vector2[]> hexPointCache = new Dictionary<float, Vector2[]>();
        private static readonly Vector2[] hexScratch = new Vector2[6];

        public static void DrawHex(SpriteBatch spriteBatch, Texture2D pixel, Vector2 center, float size, Color lineColor)
        {
            if (!hexPointCache.TryGetValue(size, out Vector2[] points))
            {
                points = new Vector2[6];
                float radius = size * 2f / (float)Math.Sqrt(3);
                for (int i = 0; i < 6; i++)
                {
                    float angle = (float)(2 * Math.PI / 6 * i + Math.PI / 6);
                    points[i] = new Vector2(radius * (float)Math.Cos(angle), radius * (float)Math.Sin(angle));
                }
                hexPointCache[size] = points;
            }

            Vector2[] absPoints = hexScratch;
            for (int i = 0; i < 6; i++)
            {
                absPoints[i] = center + points[i];
            }

            int thickness = (lineColor != Color.White) ? 5 : 1;
            for (int i = 0; i < 5; i++)
            {
                spriteBatch.DrawLine(pixel, absPoints[i], absPoints[i + 1], lineColor, thickness);
            }
            spriteBatch.DrawLine(pixel, absPoints[5], absPoints[0], lineColor, thickness);
        }

        /// <summary>
        /// Draws a vertical scroll bar in <paramref name="track"/>. Nothing is drawn when the content fits in the viewport.
        /// </summary>
        /// <param name="viewportHeight">Visible height of the scrolled area.</param>
        /// <param name="contentHeight">Total height of the content.</param>
        /// <param name="scroll">Current scroll offset, from 0 to contentHeight - viewportHeight.</param>
        public static void DrawScrollBar(SpriteBatch sb, Texture2D pixel, Rectangle track, float viewportHeight, float contentHeight, float scroll)
        {
            if (contentHeight <= viewportHeight) return;

            float thumbHeight = Math.Min(track.Height, Math.Max(Constants.SCROLLBAR_MIN_THUMB, track.Height * viewportHeight / contentHeight));
            float progress = MathHelper.Clamp(scroll / (contentHeight - viewportHeight), 0f, 1f);
            float thumbY = track.Y + (track.Height - thumbHeight) * progress;

            sb.Draw(pixel, track, Color.White * 0.15f);
            sb.Draw(pixel, new Rectangle(track.X, (int)thumbY, track.Width, (int)thumbHeight), Color.White * 0.6f);
        }

        private static Texture2D hexFrameTexture;

        /// <summary>Draws the border of a pointy-top hexagon of the given width, centred on <paramref name="center"/>.</summary>
        public static void DrawHexFrame(SpriteBatch spriteBatch, Vector2 center, float width)
        {
            // Created once at twice the size and scaled down, which gives smooth edges
            const int resolution = 2;
            hexFrameTexture ??= CreateHexFrameTexture(spriteBatch.GraphicsDevice,
                (int)Math.Ceiling(width * resolution), Constants.HEX_BORDER_WIDTH * resolution, Constants.HEX_BORDER_COLOR);

            spriteBatch.Draw(hexFrameTexture, center, null, Color.White, 0f,
                new Vector2(hexFrameTexture.Width / 2f, hexFrameTexture.Height / 2f), width / hexFrameTexture.Width, SpriteEffects.None, 0f);
        }

        private static Texture2D CreateHexFrameTexture(GraphicsDevice graphics, int width, int thickness, Color color)
        {
            float apothem = width / 2f; // distance from the centre to the left and right sides
            int height = (int)Math.Ceiling(width * 2 / Math.Sqrt(3));
            var data = new Color[width * height];
            float sin60 = (float)(Math.Sqrt(3) / 2);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = Math.Abs(x + 0.5f - width / 2f);
                    float dy = Math.Abs(y + 0.5f - height / 2f);
                    float depth = apothem - Math.Max(dx, dx / 2 + dy * sin60); // distance inside the outline
                    float alpha = MathHelper.Clamp(depth + 0.5f, 0f, 1f) * MathHelper.Clamp(thickness - depth + 0.5f, 0f, 1f);
                    data[x + y * width] = color * alpha;
                }
            }

            var texture = new Texture2D(graphics, width, height);
            texture.SetData(data);
            return texture;
        }

        public static void DrawTooltip(SpriteBatch sb, string text, Vector2 pos, BitmapFont font, Texture2D pixel)
        {
            if (string.IsNullOrEmpty(text)) return;

            // Texts built with StringBuilder.AppendLine end with a newline; MeasureString counts it as one more
            // (empty) line, which showed up as a blank gap at the bottom of the tooltip.
            text = text.TrimEnd('\r', '\n', ' ');
            if (text.Length == 0) return;

            // A tooltip taller than the screen is split into columns
            const int padding = 10;
            const int columnGap = 24;
            int lineStep = font.LineHeight + font.LineSpacing;
            int maxLines = (Constants.SCREEN_HEIGHT - 2 * padding) / lineStep;
            string[] lines = text.Split('\n');

            var columns = new List<(string Text, float Width)>();
            var size = Vector2.Zero;
            for (int first = 0; first < lines.Length; first += maxLines)
            {
                int count = Math.Min(maxLines, lines.Length - first);
                string column = string.Join("\n", lines, first, count);
                float width = font.MeasureString(column).Width;
                columns.Add((column, width));
                size.X += width + (first > 0 ? columnGap : 0);
                // MeasureString ignores the line spacing that DrawString adds, so the height is computed here
                size.Y = Math.Max(size.Y, count * lineStep);
            }

            Vector2 offset = new Vector2(padding, padding);
            Vector2 tooltipSize = size + offset * 2;

            Vector2 drawPos = pos + offset;
            bool nearRight = pos.X > Constants.SCREEN_WIDTH - Constants.TOOLTIP_EDGE_THRESHOLD_RIGHT;
            bool nearBottom = pos.Y > Constants.SCREEN_HEIGHT - Constants.TOOLTIP_EDGE_THRESHOLD_BOTTOM;

            if (nearRight)
            {
                drawPos.X = pos.X - tooltipSize.X - offset.X;
            }

            if (nearBottom)
            {
                drawPos.Y = pos.Y - tooltipSize.Y - offset.Y;
            }

            drawPos.X = MathHelper.Clamp(drawPos.X, 0, Constants.SCREEN_WIDTH - tooltipSize.X);
            drawPos.Y = MathHelper.Clamp(drawPos.Y, 0, Constants.SCREEN_HEIGHT - tooltipSize.Y);

            Rectangle bg = new Rectangle((int)drawPos.X, (int)drawPos.Y, (int)tooltipSize.X, (int)tooltipSize.Y);
            sb.Draw(pixel, bg, new Color(0, 0, 0, 200));
            Vector2 textPos = drawPos + offset;
            foreach (var column in columns)
            {
                sb.DrawString(font, column.Text, textPos, Color.White);
                textPos.X += column.Width + columnGap;
            }
        }
    }
}