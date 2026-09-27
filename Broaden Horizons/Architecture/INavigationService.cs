namespace BroadenHorizons
{
    public interface INavigationService
    {
        BH.GameState CurrentState { get; set; }
        BH.GameState PreviousState { get; set; }
        BH.SaveLoadMode CurrentSaveLoadMode { get; set; }
        void ExitGame();
    }
}
