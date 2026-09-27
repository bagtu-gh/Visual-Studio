namespace BroadenHorizons
{
    public sealed class GameServices
    {
        public required ProductionManager Production { get; init; }
        public required RegionBonusManager RegionBonuses { get; init; }
        public required ShipManager Ships { get; init; }
        public required TechManager Technology { get; init; }
        public required UnitManager Units { get; init; }
        public required EventManager Events { get; init; }
        public required MessageManager Messages { get; init; }
        public required EndTurnManager EndTurn { get; init; }
    }
}
