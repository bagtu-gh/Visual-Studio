using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BroadenHorizons
{
    /// <summary>
    /// Territories of the galaxy map: every point belongs to the nearest planet, so borders lie halfway
    /// between planets. Which planet each cell belongs to is computed once per galaxy; only the colours
    /// change when ownership does. Cells without a known owner stay empty.
    /// </summary>
    public sealed class TerritoryMap : IDisposable
    {
        public const int CellSize = 6;          // world units per texture pixel
        private const float FillAlpha = 0.22f;
        private const float BorderAlpha = 0.75f;

        private int[] _cells;                   // nearest planet of each cell
        private int _width, _height;
        private string _painted;                // owners shown by the current texture
        private Texture2D _texture;

        /// <summary>Call when the planets change (new game or loaded game).</summary>
        public void Reset()
        {
            _cells = null;
            _painted = null;
            _texture?.Dispose();
            _texture = null;
        }

        /// <param name="owners">Owner to show for each planet, or Planet.NoOwner to leave its cell empty.</param>
        public Texture2D GetTexture(GraphicsDevice device, Planet[] planets, int[] owners, int mapWidth, int mapHeight)
        {
            if (_cells == null)
                BuildCells(planets, mapWidth, mapHeight);

            string signature = string.Join(",", owners);
            if (_texture != null && signature == _painted)
                return _texture;

            _texture ??= new Texture2D(device, _width, _height);
            _texture.SetData(Paint(owners));
            _painted = signature;
            return _texture;
        }

        private void BuildCells(Planet[] planets, int mapWidth, int mapHeight)
        {
            _width = (mapWidth + CellSize - 1) / CellSize;
            _height = (mapHeight + CellSize - 1) / CellSize;
            _cells = new int[_width * _height];

            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    float worldX = (x + 0.5f) * CellSize, worldY = (y + 0.5f) * CellSize;
                    int nearest = 0;
                    float best = float.MaxValue;
                    for (int p = 0; p < planets.Length; p++)
                    {
                        float dx = planets[p].XPos - worldX, dy = planets[p].YPos - worldY;
                        float distance = dx * dx + dy * dy;
                        if (distance < best)
                        {
                            best = distance;
                            nearest = p;
                        }
                    }
                    _cells[y * _width + x] = nearest;
                }
            }
        }

        private Color[] Paint(int[] owners)
        {
            var pixels = new Color[_cells.Length];
            for (int y = 0; y < _height; y++)
            {
                for (int x = 0; x < _width; x++)
                {
                    int owner = owners[_cells[y * _width + x]];
                    if (owner == Planet.NoOwner) continue;

                    // Neighbouring cells of the same player merge: only the outline is drawn stronger
                    bool border = OwnerAt(owners, x - 1, y, owner) != owner || OwnerAt(owners, x + 1, y, owner) != owner ||
                                  OwnerAt(owners, x, y - 1, owner) != owner || OwnerAt(owners, x, y + 1, owner) != owner;
                    pixels[y * _width + x] = Players.Color(owner) * (border ? BorderAlpha : FillAlpha);
                }
            }
            return pixels;
        }

        private int OwnerAt(int[] owners, int x, int y, int outside) =>
            x < 0 || y < 0 || x >= _width || y >= _height ? outside : owners[_cells[y * _width + x]];

        public void Dispose() => _texture?.Dispose();
    }
}
