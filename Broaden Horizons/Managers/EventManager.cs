using System;
using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    public sealed class EventManager
    {
        // The game can be re-created or loaded at any time, so the session is resolved on every use.
        private readonly Func<GameSession> _sessionProvider;
        private readonly Random _random;
        private readonly IReadOnlyList<GameEvent> _events;
        public EventManager(Func<GameSession> sessionProvider, Random random, IReadOnlyList<GameEvent> events)
        {
            _sessionProvider = sessionProvider ?? throw new ArgumentNullException(nameof(sessionProvider));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _events = events ?? throw new ArgumentNullException(nameof(events));
        }
        public void TryTriggerEvent(List<string> summary)
        {
            if (_random.NextDouble() > Constants.PROB_EVENT) return;
            GameSession session = _sessionProvider();

            // Only events that currently have at least one valid target can happen.
            var candidates = new List<(GameEvent Event, IReadOnlyList<object> Targets)>();
            foreach (GameEvent gameEvent in _events)
            {
                // An empire's events only fall on its own planets
                IReadOnlyList<object> targets = [.. gameEvent.GetValidTargets(session)
                    .Where(t => t is not Planet planet || planet.OwnerId == session.State.EmpireId)];
                if (targets.Count > 0)
                    candidates.Add((gameEvent, targets));
            }
            if (candidates.Count == 0) return;

            // The event is picked by its own weight (previously every valid planet counted as one extra
            // entry, so an event that fits many planets was far more likely than its weight suggests).
            int totalWeight = candidates.Sum(c => Math.Max(1, c.Event.Weight));
            int roll = _random.Next(1, totalWeight + 1);
            var selected = candidates[0];
            int cumulative = 0;
            foreach (var candidate in candidates)
            {
                cumulative += Math.Max(1, candidate.Event.Weight);
                if (roll <= cumulative) { selected = candidate; break; }
            }

            object target = selected.Targets[_random.Next(selected.Targets.Count)];
            string description = selected.Event.Apply(session, target);
            summary.Add($"Event: {description}");
        }
    }
}
