namespace BroadenHorizons
{
    public sealed class GameWorld
    {
        public required Planet[] Planets { get; init; }
        public required List<TurnAction> TurnActions { get; init; }
        public required List<Tech> Technologies { get; init; }
        public required List<HabitatType> HabitatTypes { get; init; }
        public required List<UnitType> UnitTypes { get; init; }
        public required List<PlanetImprovement> PlanetImprovements { get; init; }
        public required List<ShipType> ShipTypes { get; init; }
        public required int[] Neighbors { get; init; }
    }
}
