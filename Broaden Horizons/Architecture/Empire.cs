namespace BroadenHorizons
{
    /// <summary>
    /// Everything a single player owns: technologies, units, ships, pending orders and the managers that
    /// apply the rules to them. The planets are shared by all empires.
    /// </summary>
    public sealed class Empire
    {
        public Empire(RuntimeState state, GameSettings settings, Planet[] planets, List<TurnAction> turnActions,
            List<Tech> techs, List<HabitatType> habitatTypes, List<UnitType> unitTypes,
            List<PlanetImprovement> planetImprovements, RegionBonusManager regionBonuses, MessageManager messages)
        {
            State = state;
            TurnActions = turnActions;
            Techs = techs;
            Units = new UnitManager(planets, turnActions, state, unitTypes);
            Ships = new ShipManager(turnActions, planets, techs, messages, state);
            Production = new ProductionManager(planets, habitatTypes, unitTypes, planetImprovements,
                regionBonuses, Units, Ships, techs, state.EmpireId);
            Technology = new TechManager(techs, settings.StartingScience, messages);
        }

        public int Id => State.EmpireId;
        /// <summary>View of the game from a rival empire, and who plays it. Null for the human player.</summary>
        public GameSession Session { get; set; }
        public OpponentAI Ai { get; set; }
        public RuntimeState State { get; }
        public List<TurnAction> TurnActions { get; }
        public List<Tech> Techs { get; }
        public UnitManager Units { get; }
        public ShipManager Ships { get; }
        public ProductionManager Production { get; }
        public TechManager Technology { get; }
    }
}
