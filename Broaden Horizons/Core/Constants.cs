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
        public const int MIN_PLANET_DISTANCE = 150;
        public const int TERRAFORMER_TEMP_CHANGE = 1;
        public const float POPULATION_BASE_GROWTH = 0.04f;
        public const float POPULATION_FOOD_GROWTH = 0.01f;
        public const int POPULATION_FOOD_CONSUMPTION = 75;
        public const int SCROLL_SPEED = 20;
        public const int MIN_PLANET_DIMENS = 12;
        public const int MAX_PLANET_DIMENS = 36;
        public const int HEX_NEIGHBOR_COUNT = 6;
        public const int NON_EXISTING_HABTITAT = -99;
        public const float PLANET_GALAXY_SCALE = 75f;
        public const int HEX_SIZE = 115;

        // Planet Menu
        public const int UNIT_MENU_X = 25;
        public const int UNIT_MENU_START_Y = 110;
        public const int UNIT_MENU_ROW_HEIGHT = 80;           // height of a row in the scrollable side menus (9 rows fit on screen)
        public const int UNIT_GRID_ICON_SIZE = 90;            // pixel height the unit icons on the region grid are scaled from (was ROW_HEIGHT - PADDING)
        public const int UNIT_MENU_PANEL_WIDTH = 300;         // width of the left menu (clipping and mouse wheel zone)
        public const int UNIT_MENU_PADDING = 10;
        public const float UNEXPLORED_SCALE = 0.08f;
        public const float UNIT_GRID_SCALE = 0.45f;
        public const int RECRUIT_MENU_X = 1225;

        public const int NUM_STARS = 300;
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
        public const int TOP_BAR_BUTTON_WIDTH = 130;
        public const int TOP_BAR_BUTTON_HEIGHT = 40;
        public const int TOP_BAR_BUTTON_SPACING = 15;
        public const int TOOLTIP_EDGE_THRESHOLD_RIGHT = 150;
        public const int TOOLTIP_EDGE_THRESHOLD_BOTTOM = 120;
        public static readonly Color TOP_BAR_BUTTON_COLOR = Color.Blue;
        public static readonly Color TOP_BAR_BUTTON_HIGHLIGHT_COLOR = Color.DarkBlue;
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
        public static readonly Color TECH_RESEARCHED = Color.Blue;
        public static readonly Color TECH_IN_PROGRESS = Color.DarkGray;
        public static readonly Color TECH_CAN_RESEARCH = Color.Green;
        public static readonly Color TECH_NOT_RESEARCHABLE = Color.LightCoral;

        public static readonly Color MenuSelectedColor = Color.DarkGreen;
        public static readonly Color MenuNonSelectedColor = Color.LightSeaGreen;

        public const float LIST_ROW_HEIGHT = 48f;
        public const float LIST_HEADER_HEIGHT = 48f;

        // Defaults for planet production
        // Starting resources per preset: food, materials, science, energy
        public static readonly IReadOnlyDictionary<StartingPreset, int[]> StartingResources = new Dictionary<StartingPreset, int[]>
        {
            { StartingPreset.Scarce, new int[] {6, 2, 0, 4} },
            { StartingPreset.Standard, new int[] {8, 4, 2, 6} },
            { StartingPreset.Abundant, new int[] {12, 10, 6, 15} }
        };
        public const int STARTING_POPULATION = 70;
        public const int STARTING_PROBES = 1;   // probes are single use, so the game starts with a couple
        public const TextureId DEFAULT_PLANET_TEXTURE = TextureId.Planet;

        // Colony ship constants
        public const int COLONY_POPULATION_COST = 75;
        public const int COLONY_FOOD_CARGO = 12;
        public const int COLONY_MATERIAL_CARGO = 8;
        public const int COLONY_STARTING_ENERGY = 5;


        public static readonly int REGION_BONUS_MAX_PER_PLANET = 6; // Divisor for planet dimensions to get max region bonuses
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