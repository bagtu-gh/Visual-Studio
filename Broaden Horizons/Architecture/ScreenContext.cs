using Microsoft.Xna.Framework;
using System;

namespace BroadenHorizons
{
    public sealed class ScreenContext
    {
        public required Func<GameSession> SessionAccessor { get; init; }
        public required GraphicsContext Graphics { get; init; }
        public required InputContext Input { get; init; }
        public required INavigationService Navigation { get; init; }
        public required Func<int, BH.SaveSlotInfo> GetSaveSlotInfo { get; init; }
        public required Func<BH.SaveSlotInfo[]> GetSaveSlotInfos { get; init; }
        public required Action<int> SaveGameToSlot { get; init; }
        public required Action<int> LoadGameFromSlot { get; init; }
        public required Action NewGame { get; init; }
        public required Action<string, Vector2> SetTooltip { get; init; }
        public GameSession Session => SessionAccessor();
    }
}
