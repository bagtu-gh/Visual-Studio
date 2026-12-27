namespace BroadenHorizons
{
    public sealed class RuntimeState
    {
        public int Turn { get; set; } = 1;
        public int NextId { get; set; }
        public GameResult Result { get; set; }
        public int FinalScore { get; set; }
        public int CurrentPlanet { get; set; } = -1;
        public bool[] RecruitedThisTurn { get; set; } = [];
        public int AllocateId() => NextId++;
        public void AdvanceTurn() => Turn++;
    }
}
