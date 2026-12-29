using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.BitmapFonts;

namespace BroadenHorizons.Screens
{
    /// <summary>Layout, colors and drawing shared by the planet list and the fleet list.</summary>
    internal static class ListUI
    {
        public const int Left = 60;
        public const int Width = Constants.SCREEN_WIDTH - 2 * Left;
        public const int RowsTop = 178;
        public const int RowHeight = 86;        // card plus the gap to the next one
        public const int CardHeight = 78;
        public const int BottomMargin = 20;
        public const int CardUpperLine = 28;    // vertical centres of the two text lines, from the card top
        public const int CardLowerLine = 56;
        public const int BarHeight = 6;
        public const float KeyScrollSpeed = 20f;
        public const float WheelScrollDivisor = 4f;
        private const int HeaderY = 160;          // vertical centre of the column titles
        private const int HeaderHeight = 30;
        private const int SortArrowGap = 6;
        private const int SortArrowWidth = 11;
        public const int ViewportHeight = Constants.SCREEN_HEIGHT - RowsTop - BottomMargin;

        public static readonly Color Background = new(13, 19, 36);
        public static readonly Color TopBar = new(30, 40, 66);
        public static readonly Color Card = new(24, 32, 54);
        public static readonly Color CardHover = new(36, 50, 84);
        public static readonly Color Track = new(56, 70, 104);
        public static readonly Color Muted = new(140, 154, 188);
        public static readonly Color Text = new(236, 240, 250);
        public static readonly Color Green = new(70, 200, 140);
        public static readonly Color Cyan = new(80, 200, 230);
        public static readonly Color Amber = new(245, 184, 60);
        public static readonly Color Red = new(235, 100, 90);
        public static readonly Color Orange = new(255, 150, 80);
        public static readonly Color Blue = new(110, 180, 255);
        public static readonly Color Grey = new(120, 132, 160);

        public static float MaxScroll(int rows) => Math.Max(0, rows * RowHeight - ViewportHeight);

        public static Rectangle CardBounds(int row, float scroll) =>
            new(Left, RowsTop + row * RowHeight - (int)scroll, Width, CardHeight);

        /// <summary>True when the mouse is over the visible part of the card.</summary>
        public static bool IsHovered(Rectangle card, Point mouse) =>
            card.Contains(mouse) && mouse.Y >= RowsTop && mouse.Y < RowsTop + ViewportHeight;

        /// <summary>Title on the left and summary chips aligned to the right.</summary>
        public static void DrawHeading(BH game, string title, params (int Count, string Label, Color Color)[] chips)
        {
            game._spriteBatch.DrawString(game._bitmapFontBig, title, new Vector2(Left, 78), Text);

            int right = Left + Width;
            for (int i = chips.Length - 1; i >= 0; i--)
            {
                string label = $"{chips[i].Count} {chips[i].Label}";
                int width = (int)game._bitmapFont.MeasureString(label).Width + 36;
                right -= width;
                var area = new Rectangle(right, 86, width, 34);
                Box(game, area, Card, chips[i].Color);
                DrawText(game, game._bitmapFont, label, right + 18, area.Center.Y, chips[i].Color);
                right -= 12;
            }
        }

        /// <summary>Title of a column that cannot be sorted.</summary>
        public static void DrawColumnHeader(BH game, int x, string text) => DrawColumnHeader(game, x, HeaderY, text);

        public static void DrawColumnHeader(BH game, int x, int centreY, string text) =>
            DrawText(game, game._bitmapFontTooltip, text.ToUpper(), x, centreY, Muted);

        public static void DrawColumnHeader(BH game, ColumnSort sort, int column, int x, string text)
        {
            bool hovered = HeaderBounds(game, x, text).Contains(game.mousePos.ToPoint());
            bool active = sort.Column == column;
            DrawText(game, game._bitmapFontTooltip, text.ToUpper(), x, HeaderY, active || hovered ? Text : Muted);

            if (active)
                DrawSortArrow(game, x + HeaderTextWidth(game, text) + SortArrowGap, HeaderY, sort.Descending);
        }

        /// <summary>Clickable area of a column header: its title plus the sort arrow.</summary>
        public static Rectangle HeaderBounds(BH game, int x, string text) =>
            new(x, HeaderY - HeaderHeight / 2, HeaderTextWidth(game, text) + SortArrowGap + SortArrowWidth, HeaderHeight);

        private static int HeaderTextWidth(BH game, string text) =>
            (int)game._bitmapFontTooltip.MeasureString(text.ToUpper()).Width;

        // Small triangle made of horizontal lines: it points up when ascending and down when descending
        private static void DrawSortArrow(BH game, int x, int centreY, bool descending)
        {
            int rows = (SortArrowWidth + 1) / 2;
            for (int row = 0; row < rows; row++)
            {
                int width = 1 + 2 * (descending ? rows - 1 - row : row);
                game._spriteBatch.Draw(game._pixel,
                    new Rectangle(x + (SortArrowWidth - width) / 2, centreY - rows / 2 + row, width, 1), Cyan);
            }
        }

        /// <summary>Starts the clipped batch used for the scrolling rows.</summary>
        public static void BeginRows(BH game)
        {
            game._spriteBatch.End();
            game._spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UIHelpers.IconSamplerState,
                null, UIHelpers.ScissorRasterizerState);
            game.GraphicsDevice.ScissorRectangle = new Rectangle(Left, RowsTop, Width, ViewportHeight);
        }

        /// <summary>Ends the clipped batch, then draws the scroll bar and the tooltip on top.</summary>
        public static void EndRows(BH game, int rows, float scroll)
        {
            game._spriteBatch.End();
            game._spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UIHelpers.IconSamplerState);

            var track = new Rectangle(Left + Width + 12, RowsTop, Constants.SCROLLBAR_WIDTH, ViewportHeight);
            UIHelpers.DrawScrollBar(game._spriteBatch, game._pixel, track, ViewportHeight, rows * RowHeight, scroll);
            UIHelpers.DrawTooltip(game._spriteBatch, game.tooltipText, game.mousePos, game._bitmapFontTooltip, game._pixel);
        }

        public static void DrawCard(BH game, Rectangle card, Color accent, bool hovered)
        {
            Color fill = hovered ? CardHover : Card;
            Box(game, card, fill, hovered ? Cyan : fill);
            game._spriteBatch.Draw(game._pixel, new Rectangle(card.X + 2, card.Y + 6, 6, card.Height - 12), accent);
        }

        /// <summary>Colored status label, vertically centred on <paramref name="centreY"/>.</summary>
        public static void DrawPill(BH game, int x, int centreY, string text, Color color)
        {
            int width = (int)game._bitmapFontTooltip.MeasureString(text).Width + 28;
            Box(game, new Rectangle(x, centreY - 15, width, 30), Color.Lerp(Card, color, 0.22f), color);
            DrawText(game, game._bitmapFontTooltip, text, x + 14, centreY, color);
        }

        public static void DrawBar(BH game, int x, int y, int width, float progress, Color color)
        {
            game._spriteBatch.Draw(game._pixel, new Rectangle(x, y, width, BarHeight), Track);
            int filled = (int)(width * MathHelper.Clamp(progress, 0f, 1f));
            game._spriteBatch.Draw(game._pixel, new Rectangle(x, y, filled, BarHeight), color);
        }

        public static void DrawIcon(BH game, TextureId id, int x, int centreY, int size, Color tint)
        {
            Texture2D texture = game.Textures[id];
            float scale = size / (float)Math.Max(texture.Width, texture.Height);
            game._spriteBatch.Draw(texture, new Vector2(x, centreY - texture.Height * scale / 2f), null, tint,
                0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        /// <summary>Text starting at <paramref name="x"/>, vertically centred on <paramref name="centreY"/>.</summary>
        public static void DrawText(BH game, BitmapFont font, string text, int x, int centreY, Color color) =>
            game._spriteBatch.DrawString(font, text, new Vector2(x, centreY - font.LineHeight / 2), color);

        private static void Box(BH game, Rectangle area, Color fill, Color border) =>
            UIHelpers.DrawRoundedButton(game._spriteBatch, game._pixel, area, "", fill, game._bitmapFont, outlineColor: border);
    }
}
