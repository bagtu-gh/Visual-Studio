namespace BroadenHorizons
{
    /// <summary>What every empire of a game shares: the turn number and the source of unique ids.</summary>
    public sealed class MatchClock
    {
        public int Turn { get; set; } = 1;
        public int NextId { get; set; }
    }
}
