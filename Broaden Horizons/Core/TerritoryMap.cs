using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BroadenHorizons
{
    /// <summary>
    /// Voronoi territories of the galaxy map. Each region is clipped to the map bounds and rendered
    /// as geometry, so territory edges are not tied to a low-resolution texture grid.
    /// </summary>
    public sealed class TerritoryMap : IDisposable
    {
        private const float FillAlpha = 0.22f;
        private const float BorderAlpha = 0.75f;
        private const float VertexPrecision = 256f;

        private Vector2[] _planetPositions;
        private Vector2[][] _polygons;
        private SharedEdge[] _sharedEdges = [];
        private VertexPositionColor[] _fillVertices = [];
        private VertexPositionColor[] _screenFillVertices = [];
        private TerritoryBorder[] _borders = [];
        private BasicEffect _effect;
        private string _painted;
        private int _mapWidth;
        private int _mapHeight;

        private readonly record struct SharedEdge(Vector2 Start, Vector2 End, int FirstPlanet, int SecondPlanet);
        private readonly record struct TerritoryBorder(Vector2 Start, Vector2 End, Color Color);

        /// <summary>Call when the galaxy changes (new game or loaded game).</summary>
        public void Reset()
        {
            _planetPositions = null;
            _polygons = null;
            _sharedEdges = [];
            _fillVertices = [];
            _screenFillVertices = [];
            _borders = [];
            _painted = null;
        }

        public void Draw(
            GraphicsDevice device,
            Planet[] planets,
            int[] owners,
            int mapWidth,
            int mapHeight,
            Vector2 scrollOffset,
            float zoom,
            int screenWidth,
            int screenHeight)
        {
            EnsureGeometry(planets, mapWidth, mapHeight);
            UpdatePaint(owners);
            if (_fillVertices.Length == 0)
                return;

            if (_effect == null)
            {
                _effect = new BasicEffect(device)
                {
                    VertexColorEnabled = true,
                    TextureEnabled = false,
                    LightingEnabled = false,
                    World = Matrix.Identity,
                    View = Matrix.Identity
                };
            }

            if (_screenFillVertices.Length != _fillVertices.Length)
                _screenFillVertices = new VertexPositionColor[_fillVertices.Length];

            for (int i = 0; i < _fillVertices.Length; i++)
            {
                Vector3 world = _fillVertices[i].Position;
                _screenFillVertices[i] = new VertexPositionColor(
                    new Vector3((world.X - scrollOffset.X) * zoom, (world.Y - scrollOffset.Y) * zoom, 0f),
                    _fillVertices[i].Color);
            }

            var borderVertices = new List<VertexPositionColor>(_borders.Length * 18);
            foreach (TerritoryBorder border in _borders)
            {
                Vector2 start = (border.Start - scrollOffset) * zoom;
                Vector2 end = (border.End - scrollOffset) * zoom;
                AddFeatheredBorder(borderVertices, start, end, border.Color);
            }

            _effect.Projection = Matrix.CreateOrthographicOffCenter(0f, screenWidth, screenHeight, 0f, 0f, 1f);
            device.BlendState = BlendState.AlphaBlend;
            device.DepthStencilState = DepthStencilState.None;
            device.RasterizerState = RasterizerState.CullNone;

            foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
            {
                pass.Apply();
                device.DrawUserPrimitives(
                    PrimitiveType.TriangleList, _screenFillVertices, 0, _screenFillVertices.Length / 3);

                if (borderVertices.Count > 0)
                {
                    device.DrawUserPrimitives(
                        PrimitiveType.TriangleList, borderVertices.ToArray(), 0, borderVertices.Count / 3);
                }
            }
        }

        private void EnsureGeometry(Planet[] planets, int mapWidth, int mapHeight)
        {
            bool unchanged = _polygons != null &&
                _mapWidth == mapWidth &&
                _mapHeight == mapHeight &&
                _planetPositions.Length == planets.Length;

            if (unchanged)
            {
                for (int i = 0; i < planets.Length; i++)
                {
                    if (_planetPositions[i].X != planets[i].XPos || _planetPositions[i].Y != planets[i].YPos)
                    {
                        unchanged = false;
                        break;
                    }
                }
            }

            if (!unchanged)
                BuildGeometry(planets, mapWidth, mapHeight);
        }

        private void BuildGeometry(Planet[] planets, int mapWidth, int mapHeight)
        {
            _mapWidth = mapWidth;
            _mapHeight = mapHeight;
            _planetPositions = new Vector2[planets.Length];
            _polygons = new Vector2[planets.Length][];
            for (int i = 0; i < planets.Length; i++)
                _planetPositions[i] = new Vector2(planets[i].XPos, planets[i].YPos);

            for (int i = 0; i < planets.Length; i++)
            {
                var polygon = new List<Vector2>
                {
                    new(0f, 0f),
                    new(mapWidth, 0f),
                    new(mapWidth, mapHeight),
                    new(0f, mapHeight)
                };

                for (int j = 0; j < planets.Length && polygon.Count > 0; j++)
                {
                    if (i == j)
                        continue;

                    Vector2 current = _planetPositions[i];
                    Vector2 other = _planetPositions[j];
                    double a = 2d * (other.X - current.X);
                    double b = 2d * (other.Y - current.Y);
                    double c = (double)other.X * other.X + (double)other.Y * other.Y -
                               (double)current.X * current.X - (double)current.Y * current.Y;

                    if (a == 0f && b == 0f)
                    {
                        if (j < i)
                            polygon.Clear();
                        continue;
                    }

                    polygon = Clip(polygon, a, b, c);
                }

                _polygons[i] = QuantizeAndRemoveDuplicates(polygon).ToArray();
            }

            BuildSharedEdges(mapWidth, mapHeight);
            _painted = null;
        }

        private static List<Vector2> Clip(List<Vector2> polygon, double a, double b, double c)
        {
            var clipped = new List<Vector2>(polygon.Count + 1);
            Vector2 previous = polygon[polygon.Count - 1];
            double previousDistance = a * previous.X + b * previous.Y - c;
            bool previousInside = previousDistance <= 0f;

            foreach (Vector2 current in polygon)
            {
                double currentDistance = a * current.X + b * current.Y - c;
                bool currentInside = currentDistance <= 0f;

                if (currentInside != previousInside)
                {
                    float amount = (float)(previousDistance / (previousDistance - currentDistance));
                    clipped.Add(previous + (current - previous) * amount);
                }

                if (currentInside)
                    clipped.Add(current);

                previous = current;
                previousDistance = currentDistance;
                previousInside = currentInside;
            }

            return clipped;
        }

        private static List<Vector2> QuantizeAndRemoveDuplicates(List<Vector2> polygon)
        {
            var points = new List<Vector2>(polygon.Count);
            foreach (Vector2 point in polygon)
            {
                Vector2 quantized = Quantize(point);
                if (points.Count == 0 || points[^1] != quantized)
                    points.Add(quantized);
            }

            if (points.Count > 1 && points[0] == points[^1])
                points.RemoveAt(points.Count - 1);

            return points;
        }

        private static Vector2 Quantize(Vector2 point) =>
            new(MathF.Round(point.X * VertexPrecision) / VertexPrecision,
                MathF.Round(point.Y * VertexPrecision) / VertexPrecision);

        private void BuildSharedEdges(int mapWidth, int mapHeight)
        {
            var sharedEdges = new List<SharedEdge>();
            for (int first = 0; first < _planetPositions.Length; first++)
            {
                for (int second = first + 1; second < _planetPositions.Length; second++)
                {
                    if (TryBuildSharedEdge(first, second, mapWidth, mapHeight, out SharedEdge edge))
                        sharedEdges.Add(edge);
                }
            }

            _sharedEdges = sharedEdges.ToArray();
        }

        private bool TryBuildSharedEdge(
            int first,
            int second,
            int mapWidth,
            int mapHeight,
            out SharedEdge edge)
        {
            Vector2 firstPosition = _planetPositions[first];
            Vector2 secondPosition = _planetPositions[second];
            Vector2 between = secondPosition - firstPosition;
            if (between.LengthSquared() <= 0.000001f)
            {
                edge = default;
                return false;
            }

            Vector2 midpoint = (firstPosition + secondPosition) * 0.5f;
            Vector2 direction = new(-between.Y, between.X);
            double min = double.NegativeInfinity;
            double max = double.PositiveInfinity;

            if (!ClipParameter(direction.X, mapWidth - midpoint.X, ref min, ref max) ||
                !ClipParameter(-direction.X, midpoint.X, ref min, ref max) ||
                !ClipParameter(direction.Y, mapHeight - midpoint.Y, ref min, ref max) ||
                !ClipParameter(-direction.Y, midpoint.Y, ref min, ref max))
            {
                edge = default;
                return false;
            }

            for (int other = 0; other < _planetPositions.Length; other++)
            {
                if (other == first || other == second)
                    continue;

                Vector2 otherPosition = _planetPositions[other];
                double a = 2d * (otherPosition.X - firstPosition.X);
                double b = 2d * (otherPosition.Y - firstPosition.Y);
                double c = (double)otherPosition.X * otherPosition.X + (double)otherPosition.Y * otherPosition.Y -
                           (double)firstPosition.X * firstPosition.X - (double)firstPosition.Y * firstPosition.Y;
                double coefficient = a * direction.X + b * direction.Y;
                double limit = c - a * midpoint.X - b * midpoint.Y;
                if (!ClipParameter(coefficient, limit, ref min, ref max))
                {
                    edge = default;
                    return false;
                }
            }

            double length = (max - min) * Math.Sqrt(direction.X * direction.X + direction.Y * direction.Y);
            if (length <= 0.001d)
            {
                edge = default;
                return false;
            }

            Vector2 start = Quantize(midpoint + direction * (float)min);
            Vector2 end = Quantize(midpoint + direction * (float)max);
            edge = new SharedEdge(start, end, first, second);
            return true;
        }

        private static bool ClipParameter(double coefficient, double limit, ref double min, ref double max)
        {
            if (Math.Abs(coefficient) < 0.0000001d)
                return limit >= -0.000001d;

            double bound = limit / coefficient;
            if (coefficient > 0d)
                max = Math.Min(max, bound);
            else
                min = Math.Max(min, bound);

            return min < max;
        }

        private void UpdatePaint(int[] owners)
        {
            string signature = string.Join(",", owners);
            if (signature == _painted)
                return;

            var fill = new List<VertexPositionColor>();
            for (int i = 0; i < _polygons.Length; i++)
            {
                if (owners[i] == Planet.NoOwner)
                    continue;

                Vector2[] polygon = _polygons[i];
                if (polygon.Length < 3)
                    continue;

                Color color = Players.Color(owners[i]) * FillAlpha;
                Vector2 first = polygon[0];
                for (int point = 1; point < polygon.Length - 1; point++)
                {
                    AddVertex(fill, first, color);
                    AddVertex(fill, polygon[point], color);
                    AddVertex(fill, polygon[point + 1], color);
                }
            }
            _fillVertices = fill.ToArray();

            var borders = new List<TerritoryBorder>();
            foreach (SharedEdge edge in _sharedEdges)
            {
                int firstOwner = owners[edge.FirstPlanet];
                int secondOwner = owners[edge.SecondPlanet];
                if (firstOwner == secondOwner ||
                    (firstOwner == Planet.NoOwner && secondOwner == Planet.NoOwner))
                    continue;

                Color color = firstOwner == Planet.NoOwner
                    ? Players.Color(secondOwner)
                    : secondOwner == Planet.NoOwner
                        ? Players.Color(firstOwner)
                        : Color.Lerp(Players.Color(firstOwner), Players.Color(secondOwner), 0.5f);
                borders.Add(new TerritoryBorder(edge.Start, edge.End, color * BorderAlpha));
            }
            _borders = borders.ToArray();
            _painted = signature;
        }

        private static void AddVertex(List<VertexPositionColor> vertices, Vector2 position, Color color) =>
            vertices.Add(new VertexPositionColor(new Vector3(position.X, position.Y, 0f), color));

        private static void AddFeatheredBorder(
            List<VertexPositionColor> vertices,
            Vector2 start,
            Vector2 end,
            Color color)
        {
            Vector2 direction = end - start;
            float length = direction.Length();
            if (length <= 0.001f)
                return;

            Vector2 normal = new Vector2(-direction.Y / length, direction.X / length);
            const float coreHalfWidth = 0.35f;
            const float featherWidth = 0.65f;
            Color transparent = Color.Transparent;

            Vector2 leftOuterStart = start - normal * (coreHalfWidth + featherWidth);
            Vector2 leftOuterEnd = end - normal * (coreHalfWidth + featherWidth);
            Vector2 leftInnerStart = start - normal * coreHalfWidth;
            Vector2 leftInnerEnd = end - normal * coreHalfWidth;
            Vector2 rightInnerStart = start + normal * coreHalfWidth;
            Vector2 rightInnerEnd = end + normal * coreHalfWidth;
            Vector2 rightOuterStart = start + normal * (coreHalfWidth + featherWidth);
            Vector2 rightOuterEnd = end + normal * (coreHalfWidth + featherWidth);

            AddQuad(vertices, leftOuterStart, leftOuterEnd, leftInnerEnd, leftInnerStart,
                transparent, transparent, color, color);
            AddQuad(vertices, leftInnerStart, leftInnerEnd, rightInnerEnd, rightInnerStart,
                color, color, color, color);
            AddQuad(vertices, rightInnerStart, rightInnerEnd, rightOuterEnd, rightOuterStart,
                color, color, transparent, transparent);
        }

        private static void AddQuad(
            List<VertexPositionColor> vertices,
            Vector2 topLeft,
            Vector2 topRight,
            Vector2 bottomRight,
            Vector2 bottomLeft,
            Color topLeftColor,
            Color topRightColor,
            Color bottomRightColor,
            Color bottomLeftColor)
        {
            AddVertex(vertices, topLeft, topLeftColor);
            AddVertex(vertices, topRight, topRightColor);
            AddVertex(vertices, bottomRight, bottomRightColor);
            AddVertex(vertices, topLeft, topLeftColor);
            AddVertex(vertices, bottomRight, bottomRightColor);
            AddVertex(vertices, bottomLeft, bottomLeftColor);
        }

        public void Dispose()
        {
            _effect?.Dispose();
            _effect = null;
        }
    }
}
