namespace BroadenHorizons;

public sealed class TurnAction
{
    public int ActionTurn { get; init; }
    public int TurnFinal { get; init; }
    public int PlanetCode { get; init; }
    public int EntityId { get; set; }
    public ActionType ActionType { get; init; }
    public int TargetRegion { get; set; } = -1;
    public int ImprovementIndex { get; init; } = -1;
    public int ID { get => EntityId; set => EntityId = value; }
    public int TargetReg { get => TargetRegion; set => TargetRegion = value; }
}

public enum ActionType { None, Building, RecruitingUnit, MovingOrExploring, BuildingShip }
