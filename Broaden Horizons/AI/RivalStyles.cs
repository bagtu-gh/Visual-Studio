namespace BroadenHorizons
{
    public enum RivalStyle { Nomads, Savants, Masons, Settlers, Titans }

    /// <summary>
    /// What a rival cares about most. A style only changes priorities: how much a rival can do is set by the
    /// difficulty, and nobody gets extra resources.
    /// </summary>
    public sealed record RivalProfile(
        string Description,
        int[] Research,                       // technologies wanted first, by id
        int ExtraProbes = 0,
        int ExtraColonyShips = 0,
        int ExtraExplorers = 0,
        int ExtraBuilders = 0,
        int MaterialsSpecialists = 1,         // proportion of materials to science specialists
        int ScienceSpecialists = 1,
        int FoodSurplusWanted = 4,
        double ProjectStartShare = 0.5);      // part of a megaproject's cost in store before starting it

    public static class RivalStyles
    {
        private static readonly RivalProfile[] Profiles =
        [
            new("expand: more probes and colony ships", [0, 3, 9], ExtraProbes: 2, ExtraColonyShips: 1),
            new("research first: science specialists", [0, 2, 3, 9, 18, 6], ScienceSpecialists: 3),
            new("build: more builders and explorers", [0, 3, 9, 1, 13, 4], ExtraExplorers: 1, ExtraBuilders: 2,
                MaterialsSpecialists: 2),
            new("grow: food and population", [0, 13, 3, 9, 17, 14], FoodSurplusWanted: 20),
            new("megaprojects as soon as possible", [0, 3, 9, 15, 16, 23], MaterialsSpecialists: 3,
                ProjectStartShare: 0.15)
        ];

        public static RivalProfile Profile(RivalStyle style) => Profiles[(int)style];
    }
}
