using System;

namespace BroadenHorizons
{
    public sealed class NavigationService : INavigationService
    {
        private readonly Action _exit;
        public NavigationService(Action exit) => _exit = exit;
        public BH.GameState CurrentState { get; set; } = BH.GameState.MainMenu;
        public BH.GameState PreviousState { get; set; } = BH.GameState.MainMenu;
        public BH.SaveLoadMode CurrentSaveLoadMode { get; set; } = BH.SaveLoadMode.Load;
        public void ExitGame() => _exit();
    }
}
