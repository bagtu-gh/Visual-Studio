#nullable enable

namespace BroadenHorizons
{
    public sealed class GameEvent
    {
        public string Name { get; init; } = string.Empty;

        /// <summary>
        /// Applies the event to the target and returns the message shown to the player.
        /// The message is built from the real before/after values, so it can state exactly how much changed.
        /// </summary>
        public required Func<GameSession, object, string> Apply { get; init; }

        public required Func<GameSession, IReadOnlyList<object>> GetValidTargets { get; init; }

        /// <summary>Relative probability of this event (independent of how many planets it can affect).</summary>
        public int Weight { get; init; } = 1;
    }
}
