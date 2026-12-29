namespace BroadenHorizons
{
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard
    }

    public enum MapSize
    {
        Small,
        Medium,
        Large,
        Huge
    }

    public enum PlanetDensity
    {
        Sparse,
        Normal,
        Dense
    }

    public readonly record struct DifficultyProfile(
        int InitialFood,
        int InitialMaterials,
        int InitialScience,
        int InitialEnergy,
        int InitialPopulation,
        int InitialProbes);

    /// <summary>
    /// Options chosen before a game starts. Replaces the mutable statics that used to live in Constants
    /// (NUM_PLANETS, EVENTS_ON, STARTING_*).
    /// </summary>
    public sealed class GameSettings
    {
        public const int DefaultNumberOfPlanets = 28; // Medium map, Normal density

        /// <summary>Planets of the current game. A new game takes it from <see cref="PlanetsForDensity"/>.</summary>
        public int NumberOfPlanets { get; set; } = DefaultNumberOfPlanets;

        public PlanetDensity Density { get; set; } = PlanetDensity.Normal;
        public int PlanetsForDensity => Constants.PlanetCounts[MapSize][(int)Density];
        public bool EventsEnabled { get; set; } = true;
        public int Rivals { get; set; }
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;

        public MapSize MapSize { get; set; } = MapSize.Medium;

        /// <summary>Turns available to reach the target score; 0 means no limit (games saved before scoring).</summary>
        public int TurnLimit { get; set; } = ScoreRules.DEFAULT_TURN_LIMIT;

        // Galaxy map size in world units, independent of the window size
        public int MapWidth => Constants.MapDimensions[MapSize].Width;
        public int MapHeight => Constants.MapDimensions[MapSize].Height;

        // With rivals everyone starts alike: difficulty will only change how well they play
        private DifficultyProfile StartingProfile =>
            Constants.DifficultyProfiles[Rivals > 0 ? Difficulty.Normal : Difficulty];

        public int StartingFood => StartingProfile.InitialFood;
        public int StartingMaterials => StartingProfile.InitialMaterials;
        public int StartingScience => StartingProfile.InitialScience;
        public int StartingEnergy => StartingProfile.InitialEnergy;
        public int StartingPopulation => StartingProfile.InitialPopulation;
        public int StartingProbes => StartingProfile.InitialProbes;

        public GameSettings Clone() => (GameSettings)MemberwiseClone();
    }
}
