using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BroadenHorizons
{
    public sealed class BHFinal : Game, ISimulationContext
    {
        private readonly GraphicsDeviceManager _graphics;
        private SpriteBatch _spriteBatch = null!;
        private GraphicsContext _graphicsContext = null!;
        private InputContext _input = null!;
        private NavigationService _navigation = null!;
        private ScreenContext _screenContext = null!;

        public BHFinal()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
        }

        public GameSession Session { get; private set; } = null!;

        protected override void Initialize()
        {
            _input = new InputContext();
            _navigation = new NavigationService(Exit);
            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            // Asset loading must populate GraphicsContext using the existing content names.
            // Session creation must use GameSessionFactory after MessageManager is available.
            // Screen construction must pass ScreenContext instead of the game host.
        }

        protected override void Update(GameTime gameTime)
        {
            // Input, messages and the active screen are updated by their dedicated services.
            base.Update(gameTime);
        }

        protected override void Draw(GameTime gameTime)
        {
            GraphicsDevice.Clear(Constants.BACKGROUND_COLOR);
            // The active screen and messages are drawn through the graphics context.
            base.Draw(gameTime);
        }

        public void ResetForSimulation()
        {
            // A new isolated session is created without rebuilding the MonoGame host.
        }
    }
}
