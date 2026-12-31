using System.Collections.Generic;
using System;
using System.IO;
using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    public static class Constants
    {
        public const int SCREEN_WIDTH = 1600;
        public const int SCREEN_HEIGHT = 900;
        public const int MOUSE_WHEEL_NOTCH = 120;             // scroll wheel units in one notch


        // Galaxy map dimensions for each size option (all 16:9, none smaller than the window)
        public static readonly IReadOnlyDictionary<MapSize, (int Width, int Height)> MapDimensions =
            new Dictionary<MapSize, (int Width, int Height)>
            {
                [MapSize.Small] = (1920, 1080),
                [MapSize.Medium] = (2560, 1440),
                [MapSize.Large] = (3200, 1800),
                [MapSize.Huge] = (3840, 2160)
            };
        // Number of planets for each map size: Sparse, Normal, Dense
        public static readonly IReadOnlyDictionary<MapSize, int[]> PlanetCounts = new Dictionary<MapSize, int[]>
        {
            [MapSize.Small] = [12, 18, 26],
            [MapSize.Medium] = [18, 28, 40],
            [MapSize.Large] = [25, 40, 55],
            [MapSize.Huge] = [35, 55, 75]
        };

        // Minimum distance between planets = factor * side of the square of map that each planet gets.
        // Higher values spread them more evenly; above 0.75 they may not all fit.
        public const double PLANET_SPACING_FACTOR = 0.7;
        public const int MAP_EDGE_MARGIN = 100;
        public const int TERRAFORMER_TEMP_CHANGE = 1;
        public const int POPULATION_FOOD_CONSUMPTION = 75;

        // Population limit: (city + per explored region) x temperature capacity factor
        public const int CITY_POPULATION_CAPACITY = 100;
        public const int REGION_POPULATION_CAPACITY = 45;
        // Growth and famine
        public const int GROWTH_PER_SURPLUS_FOOD = 2;
        public const float MAX_GROWTH_FRACTION = 0.10f;
        public const int FAMINE_LOSS_PER_FOOD = 5;
        // Free colonists needed for one specialist (+1 per turn of the chosen resource)
        public const int SPECIALIST_POP = 50;
        public const int SCROLL_SPEED = 20;
        public const float GALAXY_MAX_ZOOM = 2f;              // closest zoom level on the galaxy map (1 = 100%)
        public const float GALAXY_ZOOM_STEP = 1.15f;          // zoom factor per mouse wheel notch on the galaxy map
        public const int MIN_PLANET_DIMENS = 12;
        public const int MAX_PLANET_DIMENS = 36;
        public const int HEX_NEIGHBOR_COUNT = 6;
        public const int NON_EXISTING_HABTITAT = -99;
        public const float PLANET_GALAXY_SCALE = 75f;
        // Ships on the galaxy map: a picture inside a bright rim, so that it stands out against space
        public const float SHIP_ICON_SIZE = 40f;          // at zoom 1
        public const float SHIP_ICON_MIN_SIZE = 28f;      // however far the map is zoomed out
        public const int SHIP_ICON_RIM = 3;
        public static readonly Color SHIP_ICON_BACKGROUND = new(25, 35, 65);
        public const int SHIP_ROUTE_DOT_SIZE = 2;
        public const float SHIP_ROUTE_DOT_SPACING = 20f;
        public const float SHIP_ROUTE_ARROW_SPACING = 400f;
        public const float SHIP_ROUTE_ARROW_SIZE = 8f;
        public const int SHIP_ROUTE_ARROW_THICKNESS = 1;
        public static readonly Color SHIP_ROUTE_COLOR = new(200, 100, 25, 190);
        public const int HEX_SIZE = 115;

        // Region tiles are drawn slightly smaller than their cell, which leaves a gap between neighbours
        public const float HEX_TILE_SCALE = 0.99f;
        public const int HEX_BORDER_WIDTH = 3;
        public static readonly Color HEX_BORDER_COLOR = new(14, 18, 32);
        public static readonly Color REGION_HIGHLIGHT_EXPLORE = Color.Red;
        public static readonly Color REGION_HIGHLIGHT_MOVE = Color.CornflowerBlue;
        public static readonly Color REGION_HIGHLIGHT_ACTION = Color.LimeGreen;
        public static readonly Color REGION_HIGHLIGHT_LEAVE_IMPROVEMENT = Color.Red;
        public static readonly Color REGION_HIGHLIGHT_BUILDABLE = new(210, 90, 255); // regions a builder can still improve
        public static readonly Color REGION_HIGHLIGHT_SELECTED = new(255, 215, 0);

        // Layout inside a region hexagon: icon sizes, and vertical offsets from its centre.
        // Top: region bonus. Middle: improvement and its worker. Lower: other units. Bottom: region number.
        public const int HEX_BONUS_SIZE = 30;
        public const int HEX_BONUS_Y = -41;
        public const int HEX_MAIN_SIZE = 38;                  // improvement and worker
        public const int HEX_MAIN_Y = 0;
        public const int HEX_MAIN_SPACING = 42;               // between their centres
        public const int HEX_LOWER_SIZE = 24;                 // units below an improvement
        public const int HEX_LOWER_Y = 29;
        public const int HEX_LONE_UNIT_SIZE = 44;             // one or two units in a region without improvement
        public const int HEX_CROWDED_UNIT_SIZE = 30;          // three or more units in a region without improvement
        public const int HEX_NUMBER_Y = 49;
        public const float HEX_TEXT_SCALE = 0.8f;             // region number and "+N" counter
        public const int HEX_DIGIT_CENTRE = 16;               // from the top of a text line to the middle of the digits in font.fnt

        // Planet Menu
        public const int UNIT_MENU_X = 25;
        public const int UNIT_MENU_START_Y = 110;
        public const int UNIT_MENU_ROW_HEIGHT = 80;           // height of a row in the scrollable side menus (9 rows fit on screen)
        public const int UNIT_MENU_PANEL_WIDTH = 300;         // width of the left menu (clipping and mouse wheel zone)
        public const int UNIT_MENU_PADDING = 10;
        public const float UNEXPLORED_SCALE = 0.08f;
        public const int RECRUIT_MENU_X = 1225;

        public const int NUM_STARS = 1200;                    // on a Medium map plus its margins; scaled with the map area
        public const int TURNS_TO_EXPLORE1 = 2;
        public const int TURNS_TO_EXPLORE2 = 4;
        public const int TURNS_TO_EXPLORE3 = 5;

        public const int MENU_BUTTON_WIDTH = 200;
        public const int MENU_BUTTON_HEIGHT = 50;
        public const int MENU_BUTTON_SPACING = 40;
        public const int MENU_BUTTON_BOTTOM_MARGIN = 60;
        public const int MAX_SAVE_SLOTS = 5;
        public static readonly Color BACKGROUND_COLOR = Color.LightSkyBlue;

        // Top bar layout
        public const int TOP_BAR_HEIGHT = 60;
        public const int TOP_BAR_BUTTON_WIDTH = 46;
        public const int TOP_BAR_BUTTON_HEIGHT = 44;
        public const int TOP_BAR_BUTTON_SPACING = 10;
        public const int TOP_BAR_ICON_SIZE = 32;
        public const int TOOLTIP_EDGE_THRESHOLD_RIGHT = 150;
        public const int TOOLTIP_EDGE_THRESHOLD_BOTTOM = 120;
        public static readonly Color TOP_BAR_COLOR = new(30, 40, 66);   // the same on every screen
        public static readonly Color TOP_BAR_BUTTON_COLOR = new(36, 88, 170);
        public static readonly Color TOP_BAR_BUTTON_HIGHLIGHT_COLOR = new(58, 118, 205);
        public static readonly Color TOP_BAR_BUTTON_COLOR_MSG = Color.Red;
        public static readonly Color TOP_BAR_BUTTON_HIGHLIGHT_COLOR_MSG = Color.MediumVioletRed;
        public const int PLANET_TOP_BAR_IMGTEXT_PAD = 10;
        public const int PLANET_TOP_BAR_LEFT_PAD = 15;
        public const int PLANET_TOP_BAR_TEXT_DIST = 20;

        // Tech tree layout
        public const int TECH_TREE_BOX_WIDTH = 175;
        public const int TECH_TREE_BOX_HEIGHT = 80;
        public const int TECH_TREE_HORIZ_MARGIN = 50;
        public const int TECH_TREE_XDISTANCE = 300;
        public const int TECH_TREE_LEGEND_HEIGHT = 44;        // fixed bar at the bottom of the tech tree

        // Tech tree colors: fill and border of each technology state
        public static readonly Color TECH_BACKGROUND = new(13, 19, 36);
        public static readonly Color TECH_LEGEND_BACKGROUND = new(30, 40, 66);
        public static readonly (Color Fill, Color Border, Color Text) TECH_RESEARCHED = (new(24, 104, 92), new(88, 214, 188), Color.White);
        public static readonly (Color Fill, Color Border, Color Text) TECH_IN_PROGRESS = (new(74, 58, 30), new(245, 184, 60), Color.White);
        public static readonly (Color Fill, Color Border, Color Text) TECH_CAN_RESEARCH = (new(36, 88, 170), new(130, 196, 255), Color.White);
        public static readonly (Color Fill, Color Border, Color Text) TECH_NEEDS_SCIENCE = (new(34, 43, 68), new(122, 146, 204), new(196, 206, 232));
        public static readonly (Color Fill, Color Border, Color Text) TECH_LOCKED = (new(28, 35, 55), new(56, 67, 96), new(140, 152, 180));
        public static readonly Color TECH_PROGRESS_FILL = new(166, 112, 24);
        public static readonly Color TECH_LINE = new(58, 70, 100);
        public static readonly Color TECH_LINE_RESEARCHED = new(72, 190, 166);

        public static readonly Color MenuSelectedColor = Color.DarkGreen;
        public static readonly Color MenuNonSelectedColor = Color.LightSeaGreen;

        // Dark theme of the game options and save/load screens
        public static readonly Color UI_BACKGROUND = new(13, 19, 36);
        public static readonly Color UI_CARD = new(24, 32, 54);
        public static readonly Color UI_CARD_HOVER = new(36, 50, 84);
        public static readonly Color UI_BORDER = new(56, 70, 104);
        public static readonly Color UI_SELECTED = new(36, 88, 170);
        public static readonly Color UI_SELECTED_BORDER = new(130, 196, 255);
        public static readonly Color UI_TEXT = new(236, 240, 250);
        public static readonly Color UI_TEXT_DIM = new(190, 200, 225);
        public static readonly Color UI_MUTED = new(140, 154, 188);
        public static readonly Color UI_START_BUTTON = new(40, 140, 100);
        public static readonly IReadOnlyDictionary<Difficulty, Color> DifficultyColors = new Dictionary<Difficulty, Color>
        {
            [Difficulty.Easy] = new(70, 200, 140),
            [Difficulty.Normal] = new(245, 184, 60),
            [Difficulty.Hard] = new(235, 100, 90)
        };

        // Vertical scroll bars (shared by lists, side menus and dialogs)
        public const int SCROLLBAR_WIDTH = 6;
        public const int SCROLLBAR_MIN_THUMB = 24;


        // Defaults for planet production
        // Starting values per difficulty: food, materials, science, energy, population, probes
        public static readonly IReadOnlyDictionary<Difficulty, DifficultyProfile> DifficultyProfiles = new Dictionary<Difficulty, DifficultyProfile>
        {
            { Difficulty.Easy, new DifficultyProfile(12, 10, 6, 15, 90, 2) },
            { Difficulty.Normal, new DifficultyProfile(8, 4, 2, 6, 75, 1) },
            { Difficulty.Hard, new DifficultyProfile(6, 2, 0, 4, 65, 0) }
        };
        public const TextureId DEFAULT_PLANET_TEXTURE = TextureId.Planet;

        // Colony ship constants
        public const int COLONY_POPULATION_COST = 75;
        public const int COLONY_FOOD_CARGO = 12;
        public const int COLONY_MATERIAL_CARGO = 8;
        public const int COLONY_STARTING_ENERGY = 5;


        public static readonly int REGION_BONUS_MAX_PER_PLANET = 6; // Divisor for planet dimensions to get max region bonuses
        public static readonly int REGION_BONUS_MIN_PER_PLANET = 12; // Divisor for planet dimensions to get min region bonuses
        public static readonly int MIN_REGION_BONUSES = 1;
        public static readonly int STARTING_PLANET_MIN_REGION_BONUSES = 2;

        // Planet gen tuning
        public const int MAX_PLANET_ATTEMPTS = 30;
        public const int STARTING_PLANET_MIN_SIZE = 22;

        // Event system
        public const float PROB_EVENT = 0.1f;

        // File paths (centralize)
        private static string _helpText;
        public static string HELP_TEXT
        {
            get
            {
                if (_helpText == null)
                {
                    try
                    {
                        // Prefer the file next to the executable (works from any working directory)
                        string basePath = Path.Combine(AppContext.BaseDirectory, "Content", "help_text.txt");
                        _helpText = File.ReadAllText(basePath);
                    }
                    catch
                    {
                        try
                        {
                            // Fall back to the current working directory
                            string contentPath = Path.Combine("Content", "help_text.txt");
                            _helpText = File.ReadAllText(contentPath);
                        }
                        catch (Exception ex)
                        {
                            _helpText = $"Help text could not be loaded: {ex.Message}\n\nTried: {Path.Combine(AppContext.BaseDirectory, "Content", "help_text.txt")}\nTried: Content/help_text.txt";
                        }
                    }
                }
                return _helpText;
            }
        }

        // Per-user writable folder for saves and the turn log (the install folder may be read-only).
        public static readonly string DATA_DIRECTORY = ResolveDataDirectory();
        public static readonly string TURN_LOG_FILE = Path.Combine(DATA_DIRECTORY, "TurnLog.txt");

        private static string ResolveDataDirectory()
        {
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "BroadenHorizons");
                Directory.CreateDirectory(dir);
                return dir;
            }
            catch
            {
                return AppContext.BaseDirectory;
            }
        }
    }
}