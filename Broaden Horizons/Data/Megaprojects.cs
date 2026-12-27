using System.Collections.Generic;

namespace BroadenHorizons
{
    public sealed record Megaproject(string Name, int Food, int Materials, int Energy, int MinTurns, int Points, int RequiredTech);

    /// <summary>Costs and rewards of the megaprojects, gathered here so they can be tuned.</summary>
    public static class MegaprojectRules
    {
        public static readonly IReadOnlyList<Megaproject> All =
        [
            //  name              food  mat.  energy  turns  points  tech
            new("Grand Monument", 1500, 1500,    500,    10,    500,    3),   // Construction Techniques
            new("Space Elevator", 4500, 3000,   1500,    15,   1200,   15),   // Freight Logistics
            new("Genesis Ark",    8000, 6000,   4000,    20,   2500,   23)    // Orbital Habitats
        ];

        // Each planet keeps at least this much when it contributes
        public const int KEEP_FOOD = 200;
        public const int KEEP_MATERIALS = 200;
        public const int KEEP_ENERGY = 50;
    }
}
