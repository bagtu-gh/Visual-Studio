using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    /// <summary>Name and colour of each player. Index 0 is the human, the rest are rivals.</summary>
    public static class Players
    {
        public const int MaxRivals = 3;

        private static readonly (string Name, Color Color)[] All =
        [
            ("You", new Color(80, 160, 255)),
            ("Rival 1", new Color(240, 80, 70)),
            ("Rival 2", new Color(250, 210, 60)),
            ("Rival 3", new Color(230, 100, 230)),
        ];

        // Rivals are called after their style, which is drawn when a game starts
        private static readonly string[] RivalNames = new string[MaxRivals + 1];

        public static void SetRivalName(int empireId, RivalStyle style) => RivalNames[empireId] = style.ToString();

        public static string Name(int empireId) => empireId > 0 && RivalNames[empireId] != null
            ? RivalNames[empireId]
            : All[empireId].Name;
        public static Color Color(int empireId) => All[empireId].Color;
    }
}
