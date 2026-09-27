namespace BroadenHorizons
{
    public interface ISimulationContext
    {
        GameSession Session { get; }
        void ResetForSimulation();
    }
}
