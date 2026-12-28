using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BroadenHorizons
{
    /// <summary>
    /// The game is always drawn at SCREEN_WIDTH x SCREEN_HEIGHT into an off-screen texture, which is then
    /// scaled to the real window keeping the aspect ratio (black bars when the screen is not 16:9).
    /// </summary>
    internal sealed class Display : IDisposable
    {
        private readonly GraphicsDeviceManager _graphics;
        private readonly GraphicsDevice _device;
        private readonly RenderTarget2D _canvas;

        public Display(GraphicsDeviceManager graphics, GraphicsDevice device)
        {
            _graphics = graphics;
            _device = device;
            _canvas = new RenderTarget2D(device, Constants.SCREEN_WIDTH, Constants.SCREEN_HEIGHT);
        }

        public void ToggleFullScreen()
        {
            bool fullScreen = !_graphics.IsFullScreen;
            DisplayMode desktop = _device.Adapter.CurrentDisplayMode;

            _graphics.HardwareModeSwitch = false; // borderless full screen: the monitor mode does not change
            _graphics.PreferredBackBufferWidth = fullScreen ? desktop.Width : Constants.SCREEN_WIDTH;
            _graphics.PreferredBackBufferHeight = fullScreen ? desktop.Height : Constants.SCREEN_HEIGHT;
            _graphics.IsFullScreen = fullScreen;
            _graphics.ApplyChanges();
        }

        // Area of the window covered by the game image
        private Rectangle Destination
        {
            get
            {
                int windowWidth = _device.PresentationParameters.BackBufferWidth;
                int windowHeight = _device.PresentationParameters.BackBufferHeight;
                float scale = Math.Min(windowWidth / (float)_canvas.Width, windowHeight / (float)_canvas.Height);
                int width = (int)(_canvas.Width * scale);
                int height = (int)(_canvas.Height * scale);
                return new Rectangle((windowWidth - width) / 2, (windowHeight - height) / 2, width, height);
            }
        }

        /// <summary>
        /// Converts the mouse position from window to game coordinates. Over the black bars it returns
        /// (-1, -1), so nothing outside the image can be clicked.
        /// </summary>
        public MouseState ToVirtual(MouseState mouse)
        {
            Rectangle area = Destination;
            int x = -1, y = -1;
            if (area.Contains(mouse.Position))
            {
                x = (int)((mouse.X - area.X) * (long)_canvas.Width / area.Width);
                y = (int)((mouse.Y - area.Y) * (long)_canvas.Height / area.Height);
            }

            return new MouseState(x, y, mouse.ScrollWheelValue, mouse.LeftButton, mouse.MiddleButton,
                mouse.RightButton, mouse.XButton1, mouse.XButton2, mouse.HorizontalScrollWheelValue);
        }

        public void BeginFrame() => _device.SetRenderTarget(_canvas);

        public void EndFrame(SpriteBatch spriteBatch)
        {
            _device.SetRenderTarget(null);
            _device.Clear(Color.Black);
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
            spriteBatch.Draw(_canvas, Destination, Color.White);
            spriteBatch.End();
        }

        public void Dispose() => _canvas.Dispose();
    }
}
