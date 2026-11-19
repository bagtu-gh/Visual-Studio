namespace BroadenHorizons
{
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard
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
        public const int DefaultNumberOfPlanets = 20;

        public int NumberOfPlanets { get; set; } = DefaultNumberOfPlanets;
        public bool EventsEnabled { get; set; } = true;
        public Difficulty Difficulty { get; set; } = Difficulty.Normal;

        private DifficultyProfile StartingProfile => Constants.DifficultyProfiles[Difficulty];

        public int StartingFood => StartingProfile.InitialFood;
        public int StartingMaterials => StartingProfile.InitialMaterials;
        public int StartingScience => StartingProfile.InitialScience;
        public int StartingEnergy => StartingProfile.InitialEnergy;
        public int StartingPopulation => StartingProfile.InitialPopulation;
        public int StartingProbes => StartingProfile.InitialProbes;

        public GameSettings Clone() => (GameSettings)MemberwiseClone();
    }
}
