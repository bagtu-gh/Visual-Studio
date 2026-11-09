namespace BroadenHorizons
{
    public enum StartingPreset
    {
        Scarce,
        Standard,
        Abundant
    }

    /// <summary>
    /// Options chosen before a game starts. Replaces the mutable statics that used to live in Constants
    /// (NUM_PLANETS, EVENTS_ON, STARTING_*).
    /// </summary>
    public sealed class GameSettings
    {
        public const int DefaultNumberOfPlanets = 20;

        public int NumberOfPlanets { get; set; } = DefaultNumberOfPlanets;
        public bool EventsEnabled { get; set; } = true;
        public StartingPreset Preset { get; set; } = StartingPreset.Standard;

        public int StartingFood => Constants.StartingResources[Preset][0];
        public int StartingMaterials => Constants.StartingResources[Preset][1];
        public int StartingScience => Constants.StartingResources[Preset][2];
        public int StartingEnergy => Constants.StartingResources[Preset][3];

        public GameSettings Clone() => (GameSettings)MemberwiseClone();
    }
}
