using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGame.Extended.BitmapFonts;
using System.Diagnostics;
using BroadenHorizons.Screens;

namespace BroadenHorizons
{

    public struct RegionData
    {
        public float XC { get; set; }
        public float YC { get; set; }
    }

    public partial class BH : Game, ISimulationContext
    {
        internal GraphicsDeviceManager _graphics;
        private Display _display;
        internal SpriteBatch _spriteBatch;
        internal int PosX, PosY;
        internal TopBarRenderer _topBar;
        internal RegionData[] RegionDatas = new RegionData[37];
        public Planet[] Planets = new Planet[GameSettings.DefaultNumberOfPlanets];
        public List<TurnAction> TurnActions = new List<TurnAction>();
        internal List<HabitatType> HabitatTypes = new List<HabitatType>();
        internal List<UnitType> UnitTypes = new List<UnitType>();
        internal List<PlanetImprovement> PlanetImprovements = new List<PlanetImprovement>();
        internal List<ShipType> Ships = new List<ShipType>();
        internal List<string> PlanetNames = new List<string>();
        internal int[] Neighbors = new int[222];
        internal RegionBonusManager _regionBonusManager;
        internal ShipManager _shipManager;
        internal UnitManager _unitManager;
        internal ProductionManager _productionManager;
        internal TechManager _techManager;
        internal MessageManager _messageManager;
        internal EndTurnManager _endTurnManager;
        internal EventManager _eventManager;
        internal PlanetActions _planetActions;
        internal Vector2 ScrollOffset = Vector2.Zero;
        internal float GalaxyZoom = 1f;
        public enum GameState { MainMenu, Preferences, GalaxyMap, PlanetScreen, PlanetList, TechTree, ShipList, SaveLoadScreen, Megaprojects, Scores }
        public enum SaveLoadMode { Load, Save }
        internal GameState CurrentState = GameState.MainMenu;
        private GameState _lastUpdateState = GameState.MainMenu;
        internal GameState PrevState = GameState.MainMenu;
        internal SaveLoadMode CurrentSaveLoadMode = SaveLoadMode.Load;
        // Single sources of truth for the game rules' state (previously mutable statics in Constants)
        internal GameSettings Settings = new GameSettings();
        internal RuntimeState State = new RuntimeState { RecruitedThisTurn = new bool[GameSettings.DefaultNumberOfPlanets] };
        internal int CurrentPlanet
        {
            get => State.CurrentPlanet;
            set => State.CurrentPlanet = value;
        }
        internal Random Rand = new Random();
        internal Dictionary<TextureId, Texture2D> Textures = new Dictionary<TextureId, Texture2D>();
        internal BitmapFont _bitmapFont;
        internal BitmapFont _bitmapFontBig;
        internal BitmapFont _bitmapFontTooltip;
        internal BitmapFont _bitmapFontMessages;
        internal Texture2D _pixel;
        internal Texture2D _logoTexture;
        internal List<Vector2> StarPositions = new List<Vector2>();
        internal bool[] hasRecruitedThisTurn
        {
            get => State.RecruitedThisTurn;
            set => State.RecruitedThisTurn = value;
        }
        internal KeyboardState _prevKeyboard;
        internal MouseState _prevMouse;
        internal Vector2 mousePos;
        internal bool requireMouseRelease = false;
        internal string tooltipText = "";
        private GameSession _session;

        // One cached view over the current game. It is rebuilt only when a new game/load replaced
        // the collections or managers it points to.
        public GameSession Session
        {
            get
            {
                if (_session == null || !IsSessionCurrent(_session))
                    _session = BuildSession();
                return _session;
            }
        }

        private bool IsSessionCurrent(GameSession s) =>
            ReferenceEquals(s.Settings, Settings) &&
            ReferenceEquals(s.State, State) &&
            ReferenceEquals(s.World.Planets, Planets) &&
            ReferenceEquals(s.World.TurnActions, TurnActions) &&
            ReferenceEquals(s.World.Technologies, Techs) &&
            ReferenceEquals(s.World.HabitatTypes, HabitatTypes) &&
            ReferenceEquals(s.Services.Units, _unitManager) &&
            ReferenceEquals(s.Services.Ships, _shipManager) &&
            ReferenceEquals(s.Services.Production, _productionManager) &&
            ReferenceEquals(s.Services.Technology, _techManager);

        private GameSession BuildSession()
        {
            var session = new GameSession
            {
                Settings = Settings,
                State = State,
                World = new GameWorld
                {
                    Planets = Planets,
                    TurnActions = TurnActions,
                    Technologies = Techs ?? new List<Tech>(),
                    HabitatTypes = HabitatTypes,
                    UnitTypes = UnitTypes,
                    PlanetImprovements = PlanetImprovements,
                    ShipTypes = Ships,
                    Neighbors = Neighbors
                }
            };

            session.Services = new GameServices
            {
                Production = _productionManager,
                RegionBonuses = _regionBonusManager,
                Ships = _shipManager,
                Technology = _techManager,
                Units = _unitManager,
                Events = _eventManager,
                Messages = _messageManager,
                EndTurn = _endTurnManager
            };

            return session;
        }

        // The simulation always plays a new game, so its figures start from turn 1
        // The simulator measures how one empire produces and spends, so it plays without rivals
        public void ResetForSimulation()
        {
            Settings.Rivals = 0;
            NewGame();
        }
        internal List<Tech> Techs;
        internal PlanetScreen _planetScreen;
        internal GalaxyMapScreen _galaxyMapScreen;
        internal MainMenuScreen _mainMenuScreen;
        internal TechTreeScreen _techTreeScreen;
        internal PlanetListScreen _planetListScreen;
        internal ShipListScreen _shipListScreen;
        internal PreferencesScreen _preferencesScreen;
        internal SaveLoadScreen _saveLoadScreen;
        internal MegaprojectScreen _megaprojectScreen;
        internal ScoreScreen _scoreScreen;
        internal Dictionary<int, Vector2> _planetNameSizeCache = new Dictionary<int, Vector2>();

        public BH()
        {
            _graphics = new GraphicsDeviceManager(this);
            Content.RootDirectory = "Content";
            IsMouseVisible = true;
            _graphics.PreferredBackBufferWidth = Constants.SCREEN_WIDTH;
            _graphics.PreferredBackBufferHeight = Constants.SCREEN_HEIGHT;

            _regionBonusManager = new RegionBonusManager(Rand, new List<HabitatType>());
            _planetActions = new PlanetActions(() => Session);
            _planetScreen = new PlanetScreen(this);
            _galaxyMapScreen = new GalaxyMapScreen(this);
            _mainMenuScreen = new MainMenuScreen(this);
            _techTreeScreen = new TechTreeScreen(this);
            _planetListScreen = new PlanetListScreen(this);
            _shipListScreen = new ShipListScreen(this);
            _preferencesScreen = new PreferencesScreen(this);
            _saveLoadScreen = new SaveLoadScreen(this);
            _megaprojectScreen = new MegaprojectScreen(this);
            _scoreScreen = new ScoreScreen(this);
            _messageManager = new MessageManager(this);
            _endTurnManager = new EndTurnManager(() => Session);
            _endTurnManager.TurnEnded = FinishTurn;
            _endTurnManager.BestRivalScore = () => Rivals.Count > 0 ? CurrentScores().Skip(1).Max(score => score.Total) : null;
            _endTurnManager.ShowFinalRanking = () => CurrentState = GameState.Scores;
            _eventManager = new EventManager(() => Session, Rand, GameData.GameEvents);
        }

        protected override void Initialize()
        {
            base.Initialize();
        }

        protected override void LoadContent()
        {
            _spriteBatch = new SpriteBatch(GraphicsDevice);
            _display = new Display(_graphics, GraphicsDevice);

            const string fontDir = "Content/fonts";
            _bitmapFont = BitmapFont.FromFile(GraphicsDevice, Path.Combine(fontDir, "font.fnt"));
            _bitmapFontMessages = BitmapFont.FromFile(GraphicsDevice, Path.Combine(fontDir, "fontmsg.fnt"));
            _bitmapFontTooltip = BitmapFont.FromFile(GraphicsDevice, Path.Combine(fontDir, "fonttooltip.fnt"));
            _bitmapFontBig = BitmapFont.FromFile(GraphicsDevice, Path.Combine(fontDir, "fontbig.fnt"));

            _pixel = new Texture2D(GraphicsDevice, 1, 1);
            _pixel.SetData([Color.White]);

            _logoTexture = Content.Load<Texture2D>("images/LogoBH");
            Textures[TextureId.Planet] = Content.Load<Texture2D>("images/planet_transp");
            Textures[TextureId.Unexplored] = Content.Load<Texture2D>("images/Unexplored");
            Textures[TextureId.Food] = Content.Load<Texture2D>("images/Food");
            Textures[TextureId.Materials] = Content.Load<Texture2D>("images/Materials");
            Textures[TextureId.Science] = Content.Load<Texture2D>("images/Science");
            Textures[TextureId.Energy] = Content.Load<Texture2D>("images/Energy");

            Textures[TextureId.City] = Content.Load<Texture2D>("images/City");
            Textures[TextureId.Forest] = Content.Load<Texture2D>("images/Forest");
            Textures[TextureId.Ocean] = Content.Load<Texture2D>("images/Ocean");
            Textures[TextureId.Mountains] = Content.Load<Texture2D>("images/Mountains");
            Textures[TextureId.Prairie] = Content.Load<Texture2D>("images/Prairie");
            Textures[TextureId.Valley] = Content.Load<Texture2D>("images/Valley");
            Textures[TextureId.Desert] = Content.Load<Texture2D>("images/Desert");
            Textures[TextureId.Ruins] = Content.Load<Texture2D>("images/Ruins");
            Textures[TextureId.Volcano] = Content.Load<Texture2D>("images/Volcano");
            Textures[TextureId.Arctic] = Content.Load<Texture2D>("images/Arctic");

            Textures[TextureId.Explorer] = Content.Load<Texture2D>("images/Explorer");
            Textures[TextureId.Provider] = Content.Load<Texture2D>("images/Farmer");
            Textures[TextureId.Prospector] = Content.Load<Texture2D>("images/Miner");
            Textures[TextureId.Scientist] = Content.Load<Texture2D>("images/Scientist");
            Textures[TextureId.Builder] = Content.Load<Texture2D>("images/Builder");
            Textures[TextureId.Engineer] = Content.Load<Texture2D>("images/Engineer");

            // Region bonus icons
            Textures[TextureId.MineralVein] = Content.Load<Texture2D>("images/BonusMineralVein");
            Textures[TextureId.FertileSoil] = Content.Load<Texture2D>("images/BonusFertileSoil");
            Textures[TextureId.CrystalDeposits] = Content.Load<Texture2D>("images/BonusCrystalDeposits");
            Textures[TextureId.IronOre] = Content.Load<Texture2D>("images/BonusIronOre");
            Textures[TextureId.AncientSettlement] = Content.Load<Texture2D>("images/BonusAncientSettlement");
            Textures[TextureId.HighClassTimber] = Content.Load<Texture2D>("images/BonusTimber");
            Textures[TextureId.GoldVein] = Content.Load<Texture2D>("images/BonusGoldVein");
            Textures[TextureId.ExoticFlora] = Content.Load<Texture2D>("images/BonusExoticFlora");
            Textures[TextureId.QuantumCrystals] = Content.Load<Texture2D>("images/BonusQuantumCrystals");
            Textures[TextureId.GeothermalVents] = Content.Load<Texture2D>("images/BonusGeothermalVents");
            Textures[TextureId.Gems] = Content.Load<Texture2D>("images/BonusGems");
            Textures[TextureId.FishShoals] = Content.Load<Texture2D>("images/BonusFishShoals");
            Textures[TextureId.TidalCurrents] = Content.Load<Texture2D>("images/BonusTidalCurrents");
            Textures[TextureId.WildHerds] = Content.Load<Texture2D>("images/BonusWildHerds");
            Textures[TextureId.IceCores] = Content.Load<Texture2D>("images/BonusIceCores");

            // Planet improvement icons: each file is named after its TextureId
            for (TextureId id = TextureId.UrbanDevelopment; id <= TextureId.GeothermalPlant; id++)
            {
                Textures[id] = Content.Load<Texture2D>($"images/{id}");
            }

            // Top bar button icons: each file is named after its TextureId
            for (TextureId id = TextureId.UiLog; id <= TextureId.UiProjects; id++)
            {
                Textures[id] = Content.Load<Texture2D>($"images/{id}");
            }

            // Load ship textures
            Textures.Add(TextureId.Probe, Content.Load<Texture2D>("images/Probe")); // Explorer ship
            Textures.Add(TextureId.ColonyShip, Content.Load<Texture2D>("images/ColonyShip")); // Colony ship
            Textures.Add(TextureId.Freighter, Content.Load<Texture2D>("images/Freighter")); // Freighter
            Textures.Add(TextureId.Terraformer, Content.Load<Texture2D>("images/Farmer")); // Terraformer

            _topBar = new TopBarRenderer(_bitmapFont, Textures, _pixel)
            {
                StatusLabel = BuildStatusLabel,
                StatusTooltip = BuildScoreTooltip
            };
        }

        protected override void UnloadContent()
        {
            _pixel.Dispose();
            _display.Dispose();
            _territory.Dispose();
            base.UnloadContent();
        }

        private void InitializeBasicData(bool clearTurnLog = true, bool clearTurnActions = true, bool resetPlanetData = true)
        {
            _planetListScreen.ResetSort();
            _shipListScreen.ResetSort();

            ResetGameData(clearTurnActions);

            HabitatTypes = [.. GameData.HabitatTypes];
            UnitTypes = [.. GameData.UnitTypes];
            PlanetImprovements = [.. GameData.PlanetImprovements];
            Ships = [.. GameData.ShipTypes];
            GameData.AssignTechPositions();
            Techs = CloneTechnologies(GameData.Technologies);

            if (Planets == null || Planets.Length != Settings.NumberOfPlanets)
            {
                Planets = new Planet[Settings.NumberOfPlanets];
            }

            for (int i = 0; i < Settings.NumberOfPlanets; i++)
            {
                if (Planets[i] == null || resetPlanetData)
                    Planets[i] = new Planet();

                if (!resetPlanetData)
                {
                    if (Planets[i].Habitat == null || Planets[i].Habitat.Count != 37)
                        Planets[i].Habitat = [.. Enumerable.Repeat(Constants.NON_EXISTING_HABTITAT, 37)];
                    if (Planets[i].HabitatPopulated == null || Planets[i].HabitatPopulated.Count != 37)
                        Planets[i].HabitatPopulated = [.. Enumerable.Repeat(false, 37)];
                    if (Planets[i].Improvements == null || Planets[i].Improvements.Count != 37)
                        Planets[i].Improvements = [.. Enumerable.Repeat(-1, 37)];
                    if (Planets[i].OccupiedByUnit == null || Planets[i].OccupiedByUnit.Count != 37)
                        Planets[i].OccupiedByUnit = [.. Enumerable.Repeat(-1, 37)];
                    if (Planets[i].RegionBonusRegions == null || Planets[i].RegionBonusRegions.Count != 37)
                        Planets[i].RegionBonusRegions = [.. Enumerable.Repeat(-1, 37)];
                    if (Planets[i].RegionBonuses == null)
                        Planets[i].RegionBonuses = [];
                    Planets[i].RivalStatus ??= [];
                }
            }

            if (clearTurnLog)
            {
                string filePath = Constants.TURN_LOG_FILE;
                if (System.IO.File.Exists(filePath))
                {
                    System.IO.File.Delete(filePath);
                }
            }

            for (int i = 0; i < RegionDatas.Length; i++)
                RegionDatas[i] = new RegionData();

            _regionBonusManager.UpdateHabitats(HabitatTypes);
            var human = new Empire(State, Settings, Planets, TurnActions, Techs, HabitatTypes, UnitTypes,
                PlanetImprovements, _regionBonusManager, _messageManager);
            _unitManager = human.Units;
            _shipManager = human.Ships;
            _productionManager = human.Production;
            _techManager = human.Technology;

            Rivals = [.. Enumerable.Range(1, Settings.Rivals).Select(CreateRival)];
            ScoreHistory = [];
            _territory.Reset();
            RevealRivals = false; // the debug view never carries over to another game
        }

        internal static List<Tech> CloneTechnologies(IEnumerable<Tech> technologies)
        {
            return technologies.Select(tech => new Tech
            {
                ID = tech.ID,
                Name = tech.Name,
                Description = tech.Description,
                Cost = tech.Cost,
                MinScience = tech.MinScience,
                Prerequisites = [.. tech.Prerequisites],
                IsResearched = false,
                IsInProgress = false,
                ResearchProgress = 0,
                BonusUnlocks = [.. tech.BonusUnlocks],
                GridPosition = tech.GridPosition,
                UiPosition = tech.UiPosition
            }).ToList();
        }

        private void InitializeData()
        {
            // Initialize basic structures (habitats, units, improvements, etc.)
            InitializeBasicData();

            PlanetNames.AddRange(GameData.PlanetNames);

            Array.Copy(GameData.NeighborsData, Neighbors, GameData.NeighborsData.Length);

            Functions.GenHex(RegionDatas);
        }

        private void ResetGameData(bool clearTurnActions = true)
        {
            HabitatTypes.Clear();
            UnitTypes.Clear();
            PlanetImprovements.Clear();
            if (clearTurnActions)
                TurnActions.Clear();
            PlanetNames.Clear();
        }

        /// <summary>
        /// Scatters the background stars. They also cover a margin of half a map on every side, so the view
        /// has no visible edge when the window is wider or taller than the map.
        /// </summary>
        private void GenerateStars()
        {
            int marginX = Settings.MapWidth / 2;
            int marginY = Settings.MapHeight / 2;

            // Same star density on every map size
            var (mediumWidth, mediumHeight) = Constants.MapDimensions[MapSize.Medium];
            int starCount = (int)((long)Constants.NUM_STARS * Settings.MapWidth * Settings.MapHeight / (mediumWidth * mediumHeight));

            StarPositions = new List<Vector2>(starCount);
            for (int i = 0; i < starCount; i++)
            {
                StarPositions.Add(new Vector2(
                    Rand.Next(-marginX, Settings.MapWidth + marginX),
                    Rand.Next(-marginY, Settings.MapHeight + marginY)));
            }
        }

        /// <summary>
        /// Starts a new game. Returns false (leaving the current game untouched) if the galaxy could not be generated.
        /// </summary>
        internal bool NewGame()
        {
            Settings.NumberOfPlanets = Settings.PlanetsForDensity;

            // Placement is random and can occasionally fail: retry a few times before giving up.
            List<Vector2> points = null;
            for (int attempt = 0; attempt < 25; attempt++)
            {
                points = PlanetGenerator.GenerateSpacedPoints(
                    Settings.MapWidth, Settings.MapHeight,
                    Settings.NumberOfPlanets,
                    Constants.MAX_PLANET_ATTEMPTS, Rand);
                if (points.Count == Settings.NumberOfPlanets)
                    break;
            }

            if (points == null || points.Count != Settings.NumberOfPlanets)
            {
                Debug.WriteLine($"Only {points?.Count ?? 0} planets were generated (out of {Settings.NumberOfPlanets}).");
                _messageManager.Show(
                    $"Could not place all {Settings.NumberOfPlanets} planets. Try a lower planet density.",
                    MessageType.Info,
                    null,
                    "GALAXY GENERATION FAILED");
                return false;
            }

            // One authoritative init for new session
            InitializeData();

            // Reset UI/runtime flags
            State.Turn = 1;
            State.NextId = 0;
            State.Result = GameResult.None;
            State.FinalScore = 0;
            State.SetProjects(-1, null, null);
            _planetScreen.ResetSelection();
            ScrollOffset = Vector2.Zero;
            GalaxyZoom = 1f;
            PosX = 0; PosY = 0;
            CurrentPlanet = -1;

            // World defaults not done by InitializeData:
            hasRecruitedThisTurn = new bool[Settings.NumberOfPlanets];
            for (int i = 0; i < Settings.NumberOfPlanets; i++)
            {
                hasRecruitedThisTurn[i] = false;
                if (i != 0) Planets[i].Status = PlanetStatus.Unexplored;
                /*TEMPORARY
                if (i >= 4)
                    Planets[i].Status = PlanetStatus.Unexplored;
                else
                    Planets[i].Status = PlanetStatus.Explored;
                if (i == 1)
                {
                    Planets[i].Status = PlanetStatus.Owned;
                    Planets[i].Habitat[0] = 0;
                    Planets[i].Food = Settings.StartingFood;
                    Planets[i].Mat = Settings.StartingMaterials;
                    Planets[i].Energy = Settings.StartingEnergy;
                    Planets[i].Population = Settings.StartingPopulation;
                    Planets[i].HabitatPopulated[0] = true;
                }*/
            }

            // Stars
            GenerateStars();

            // Planets
            for (int i = 0; i < points.Count; i++)
            {
                PlanetGenerator.CreatePlanet(
                    Planets[i], (int)points[i].X, (int)points[i].Y,
                    PlanetNames, HabitatTypes, Neighbors, Rand,
                    _regionBonusManager, Settings, i == 0);
            }

            // Cache planet name sizes once per new game
            _planetNameSizeCache.Clear();
            for (int i = 0; i < Settings.NumberOfPlanets && i < Planets.Length; i++)
            {
                if (!string.IsNullOrEmpty(Planets[i].Name))
                {
                    _planetNameSizeCache[i] = _bitmapFont.MeasureString(Planets[i].Name);
                }
                else
                {
                    _planetNameSizeCache[i] = Vector2.Zero;
                }
            }

            // Starting units/ships on home planet
            _unitManager.StartingUnits(0);
            _shipManager.StartingShips(0, Settings.StartingProbes);
            PlaceRivals();
            RecordScores();

            // Camera center & clamp
            ScrollOffset = new Vector2(
                Planets[0].XPos - Constants.SCREEN_WIDTH / 2f,
                Planets[0].YPos - Constants.SCREEN_HEIGHT / 2f
            );
            ScrollOffset.X = MathHelper.Clamp(ScrollOffset.X, 0, Settings.MapWidth - Constants.SCREEN_WIDTH);
            ScrollOffset.Y = MathHelper.Clamp(ScrollOffset.Y, 0, Settings.MapHeight - Constants.SCREEN_HEIGHT);
            PosX = (int)ScrollOffset.X;
            PosY = (int)ScrollOffset.Y;

            CurrentState = GameState.GalaxyMap;
            return true;
        }

        protected override void Update(GameTime gameTime)
        {
            if (CurrentState != _lastUpdateState)
            {
                // The save list is cached while a screen is open; refresh it whenever the slot screen is entered.
                if (CurrentState == GameState.SaveLoadScreen)
                    InvalidateSaveSlotInfoCache();
                _lastUpdateState = CurrentState;
            }

            if (IsActive)
            {
                var keyboard = Keyboard.GetState();
                if (keyboard.IsKeyDown(Keys.F11) && !WasKeyDown(Keys.F11))
                    _display.ToggleFullScreen();

                // Every screen works in SCREEN_WIDTH x SCREEN_HEIGHT coordinates, whatever the window size
                var mouse = _display.ToVirtual(Mouse.GetState());
                mousePos = mouse.Position.ToVector2();

                if (_messageManager.IsActive)
                {
                    _messageManager.Update(gameTime, keyboard, mouse, _bitmapFont, new Rectangle(0, 0, Constants.SCREEN_WIDTH, Constants.SCREEN_HEIGHT));
                }
                else
                {
                    if (CurrentState == GameState.PlanetScreen)
                    {
                        _planetScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.GalaxyMap)
                    {
                        _galaxyMapScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.MainMenu)
                    {
                        _mainMenuScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.Preferences)
                    {
                        _preferencesScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.TechTree)
                    {
                        _techTreeScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.PlanetList)
                    {
                        _planetListScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.ShipList)
                    {
                        _shipListScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.SaveLoadScreen)
                    {
                        _saveLoadScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.Megaprojects)
                    {
                        _megaprojectScreen.Update(gameTime, keyboard, mouse);
                    }
                    else if (CurrentState == GameState.Scores)
                    {
                        _scoreScreen.Update(gameTime, keyboard, mouse);
                    }
                }

                _prevKeyboard = keyboard;
                _prevMouse = mouse;
            }
            base.Update(gameTime);
        }

        public bool WasKeyDown(Keys key)
        {
            return _prevKeyboard.IsKeyDown(key);
        }

        protected override void Draw(GameTime gameTime)
        {
            // Production totals are requested many times per frame by the top bar/tooltips; cache them for the frame.
            _productionManager?.BeginFrameCache();
            try
            {
                _display.BeginFrame();
                DrawCurrentScreen(gameTime);
                _display.EndFrame(_spriteBatch);
            }
            finally
            {
                _productionManager?.EndFrameCache();
            }
            base.Draw(gameTime);
        }

        private void DrawCurrentScreen(GameTime gameTime)
        {
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, UIHelpers.IconSamplerState);
            if (CurrentState == GameState.PlanetScreen)
            {
                _planetScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.GalaxyMap)
            {
                _galaxyMapScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.MainMenu)
            {
                _mainMenuScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.Preferences)
            {
                _preferencesScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.TechTree)
            {
                _techTreeScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.PlanetList)
            {
                _planetListScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.ShipList)
            {
                _shipListScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.SaveLoadScreen)
            {
                _saveLoadScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.Megaprojects)
            {
                _megaprojectScreen.Draw(gameTime);
            }
            else if (CurrentState == GameState.Scores)
            {
                _scoreScreen.Draw(gameTime);
            }
            _messageManager.Draw(_spriteBatch, _pixel, _bitmapFontMessages, Constants.SCREEN_WIDTH, Constants.SCREEN_HEIGHT, graphicsDevice: GraphicsDevice);
            _spriteBatch.End();
        }
    }
}

