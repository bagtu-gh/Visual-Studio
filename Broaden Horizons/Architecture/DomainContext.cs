using System;
namespace BroadenHorizons
{
    public sealed class DomainContext
    {
        public required GameSession Session { get; init; }
        public required Random Random { get; init; }
        public GameWorld World => Session.World;
        public RuntimeState State => Session.State;
        public GameServices Services => Session.Services;
    }
}
