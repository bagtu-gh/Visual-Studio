namespace BroadenHorizons
{
    public sealed class GameSession
    {
        public required GameSettings Settings { get; init; }
        public required RuntimeState State { get; init; }
        public required GameWorld World { get; init; }
        public GameServices Services { get; set; } = null!;
    }
}
