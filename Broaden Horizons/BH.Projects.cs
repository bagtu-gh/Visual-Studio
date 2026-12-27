namespace BroadenHorizons
{
    public partial class BH
    {
        /// <summary>Opens the megaprojects screen.</summary>
        internal void ShowMegaprojects()
        {
            PrevState = CurrentState;
            CurrentState = GameState.Megaprojects;
        }
    }
}