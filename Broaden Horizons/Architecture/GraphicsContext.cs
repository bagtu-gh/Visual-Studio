using Microsoft.Xna.Framework.Graphics;
using MonoGame.Extended.BitmapFonts;
using System.Collections.Generic;

namespace BroadenHorizons
{
    public sealed class GraphicsContext
    {
        public required GraphicsDevice GraphicsDevice { get; init; }
        public required SpriteBatch SpriteBatch { get; init; }
        public required Texture2D Pixel { get; init; }
        public required Texture2D Logo { get; init; }
        public required Dictionary<int, Texture2D> Textures { get; init; }
        public required BitmapFont Font { get; init; }
        public required BitmapFont BigFont { get; init; }
        public required BitmapFont TooltipFont { get; init; }
        public required BitmapFont MessageFont { get; init; }
    }
}
