using System.Collections.Generic;

namespace BroadenHorizons
{
    public sealed class GameWorld
    {
        public Planet[] Planets { get; set; } = [];
        public List<TurnAction> TurnActions { get; set; } = [];
        public List<Tech> Technologies { get; set; } = [];
        public List<HabitatType> HabitatTypes { get; set; } = [];
        public List<UnitType> UnitTypes { get; set; } = [];
        public List<PlanetImprovement> PlanetImprovements { get; set; } = [];
        public int[] Neighbors { get; set; } = [];
    }
}
