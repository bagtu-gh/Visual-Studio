using System;
namespace BroadenHorizons
{
    public sealed class GameSessionFactory
    {
        private readonly Random _random;
        private readonly MessageManager _messages;

        public GameSessionFactory(Random random, MessageManager messages)
        {
            _random = random;
            _messages = messages;
        }

        public GameSession Create(
            GameSettings settings,
            GameWorld world,
            Func<GameSession, UnitManager> createUnits,
            Func<GameSession, ShipManager> createShips,
            Func<GameSession, RegionBonusManager> createBonuses,
            Func<GameSession, TechManager> createTechnology,
            Func<GameSession, ProductionManager> createProduction,
            Func<GameSession, EventManager> createEvents,
            Func<GameSession, EndTurnManager> createEndTurn)
        {
            RuntimeState state = new()
            {
                Turn = Constants.TURN,
                NextId = Constants.NEXT_ID,
                CurrentPlanet = 0,
                RecruitedThisTurn = new bool[world.Planets.Length]
            };

            GameSession session = new()
            {
                Settings = settings,
                State = state,
                World = world
            };

            UnitManager units = createUnits(session);
            ShipManager ships = createShips(session);
            RegionBonusManager bonuses = createBonuses(session);
            TechManager technology = createTechnology(session);
            ProductionManager production = createProduction(session);
            EventManager events = createEvents(session);
            EndTurnManager endTurn = createEndTurn(session);

            session.Services = new GameServices
            {
                Units = units,
                Ships = ships,
                RegionBonuses = bonuses,
                Technology = technology,
                Production = production,
                Events = events,
                EndTurn = endTurn,
                Messages = _messages
            };

            return session;
        }
    }
}
