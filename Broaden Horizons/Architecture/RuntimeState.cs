namespace BroadenHorizons
{
    public sealed class RuntimeState
    {
        public RuntimeState() : this(Planet.HumanEmpire, new MatchClock()) { }

        public RuntimeState(int empireId, MatchClock clock)
        {
            EmpireId = empireId;
            Clock = clock;
        }

        /// <summary>The empire this state belongs to.</summary>
        public int EmpireId { get; }
        public MatchClock Clock { get; }
        /// <summary>Starting planet of the empire.</summary>
        public int HomePlanet { get; set; }
        /// <summary>Priorities of a rival empire; not used for the human player.</summary>
        public RivalStyle Style { get; set; }
        public int Turn { get => Clock.Turn; set => Clock.Turn = value; }
        public int NextId { get => Clock.NextId; set => Clock.NextId = value; }
        public GameResult Result { get; set; }
        public int FinalScore { get; set; }

        // Megaprojects: the one being built (-1 none), and what has been paid and finished of each
        public int ActiveProject { get; set; } = -1;
        public int[][] ProjectPaid { get; set; } = EmptyPayments();
        public bool[] ProjectDone { get; set; } = new bool[MegaprojectRules.All.Count];

        /// <summary>Restores the megaprojects from a save, or clears them when there is nothing to restore.</summary>
        public void SetProjects(int active, int[][] paid, bool[] done)
        {
            ActiveProject = active;
            ProjectPaid = EmptyPayments();
            ProjectDone = new bool[MegaprojectRules.All.Count];
            for (int i = 0; i < ProjectDone.Length; i++)
            {
                if (paid != null && i < paid.Length && paid[i]?.Length == 3) ProjectPaid[i] = paid[i];
                if (done != null && i < done.Length) ProjectDone[i] = done[i];
            }
        }

        private static int[][] EmptyPayments()
        {
            var paid = new int[MegaprojectRules.All.Count][];
            for (int i = 0; i < paid.Length; i++) paid[i] = new int[3]; // food, materials, energy
            return paid;
        }
        public int CurrentPlanet { get; set; } = -1;
        public bool[] RecruitedThisTurn { get; set; } = [];
        public int AllocateId() => Clock.NextId++;
        public void AdvanceTurn() => Clock.Turn++;
    }
}
