using Microsoft.Xna.Framework.Input;

namespace BroadenHorizons
{
    public sealed class InputContext
    {
        public KeyboardState PreviousKeyboard { get; set; }
        public MouseState PreviousMouse { get; set; }
        public MouseState Mouse { get; set; }
        public bool MouseReleaseRequired { get; set; }
        public bool WasKeyDown(Keys key) => PreviousKeyboard.IsKeyDown(key);
    }
}
