namespace BroadenHorizons
{
    public sealed class RuntimeState
    {
        public int Turn { get; set; } = 1;
        public int NextId { get; set; }
        public int CurrentPlanet { get; set; }
        public bool[] RecruitedThisTurn { get; set; } = [];
    }
}
