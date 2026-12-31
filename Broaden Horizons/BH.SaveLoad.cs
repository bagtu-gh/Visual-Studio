using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    public partial class BH
    {
        // -----------------------------
        // Save DTO (public for tooling)
        // -----------------------------
        [Serializable]
        public class GameStateData
        {
            // Versioning & metadata
            public int SaveVersion { get; set; } = CurrentSaveVersion;
            public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;
            public int NumPlanets { get; set; }
            public PlanetDensity Density { get; set; } = PlanetDensity.Normal;
            public MapSize MapSize { get; set; } = MapSize.Medium;

            public bool? EventsEnabled { get; set; }

            // Camera / selection / UI state
            public int Turn;
            public Vector2 ScrollOffset;
            public int PosX, PosY;
            public int CurrentPlanet;
            public bool[] hasRecruitedThisTurn;

            // World
            public Planet[] Planets;
            public List<Unit> Units { get; set; }
            public int NextID { get; set; } = 0;
            public int TurnLimit { get; set; }
            public Difficulty Difficulty { get; set; }
            public GameResult Result { get; set; }
            public int FinalScore { get; set; }
            public int ActiveProject { get; set; } = -1;
            public int[][] ProjectPaid { get; set; }
            public bool[] ProjectDone { get; set; }
            public List<TurnAction> TurnActions;
            public RegionData[] RegionDatas;
            public string TurnLogText { get; set; } = string.Empty;

            // Tech tree
            public List<Tech> Techs { get; set; }
            public int GlobalScience { get; set; }
            public int CurrentResearch { get; set; }
            public List<HabitatBonus> GlobalHabitatBonuses { get; set; }

            // Visuals
            public List<Vector2> StarPositions { get; set; } = new();

            // Ships
            public List<Ship> Ships { get; set; } = new List<Ship>();
            public Dictionary<ShipTypeEnum, int> NextShipNumbers { get; set; }

            // Rivals
            public List<EmpireData> Rivals { get; set; } = [];
            public List<int[]> ScoreHistory { get; set; } = [];
        }

        public class EmpireData
        {
            public List<Unit> Units { get; set; } = [];
            public List<Ship> Ships { get; set; } = [];
            public Dictionary<ShipTypeEnum, int> NextShipNumbers { get; set; }
            public List<TurnAction> TurnActions { get; set; } = [];
            public List<Tech> Techs { get; set; }
            public int GlobalScience { get; set; }
            public int CurrentResearch { get; set; }
            public bool[] RecruitedThisTurn { get; set; }
            public int HomePlanet { get; set; }
            public RivalStyle Style { get; set; }
            public int ActiveProject { get; set; } = -1;
            public int[][] ProjectPaid { get; set; }
            public bool[] ProjectDone { get; set; }
        }

        internal const int CurrentSaveVersion = 9;

        // -----------------------------
        // JSON Options
        // -----------------------------
        // Enums are written by name; numbers (older saves) and names are both accepted when loading.
        private static readonly JsonSerializerOptions _saveOptions = new()
        {
            WriteIndented = true,
            IncludeFields = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        private static readonly JsonSerializerOptions _loadOptions = new()
        {
            IncludeFields = true,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        [Serializable]
        public class SaveSlotInfo
        {
            public int SlotIndex { get; set; }
            public bool Exists { get; set; }
            public int Turn { get; set; }
            public DateTime SavedAtUtc { get; set; }
            public string FilePath { get; set; } = string.Empty;
        }

        // Saves live in a per-user folder (the old behaviour of writing next to the exe / working directory
        // failed when the game was installed in a read-only location).
        internal static string GetSaveSlotPath(int slotIndex)
        {
            return Path.Combine(Constants.DATA_DIRECTORY, "Saves", $"game_save_slot{slotIndex + 1}.json");
        }

        // Where older versions stored the slot (current working directory).
        private static string GetLegacySaveSlotPath(int slotIndex)
        {
            return $"game_save_slot{slotIndex + 1}.json";
        }

        // Path to read a slot from: the new location, or a legacy save if only that exists.
        internal static string GetReadableSaveSlotPath(int slotIndex)
        {
            string path = GetSaveSlotPath(slotIndex);
            if (File.Exists(path))
                return path;

            string legacy = GetLegacySaveSlotPath(slotIndex);
            return File.Exists(legacy) ? legacy : path;
        }

        private List<SaveSlotInfo> _saveSlotInfoCache;

        internal void InvalidateSaveSlotInfoCache()
        {
            _saveSlotInfoCache = null;
        }

        /// <summary>
        /// Slot list for the Save/Load screen. Reading and parsing every save file is expensive,
        /// so it is done once and cached instead of on every frame.
        /// </summary>
        internal List<SaveSlotInfo> GetSaveSlotInfosCached()
        {
            return _saveSlotInfoCache ??= GetSaveSlotInfos();
        }

        internal List<SaveSlotInfo> GetSaveSlotInfos()
        {
            return Enumerable.Range(0, Constants.MAX_SAVE_SLOTS)
                .Select(GetSaveSlotInfo)
                .ToList();
        }

        internal SaveSlotInfo GetSaveSlotInfo(int slotIndex)
        {
            string readablePath = GetReadableSaveSlotPath(slotIndex);
            var info = new SaveSlotInfo
            {
                SlotIndex = slotIndex,
                FilePath = readablePath,
                Exists = File.Exists(readablePath)
            };

            if (!info.Exists)
            {
                return info;
            }

            try
            {
                string json = File.ReadAllText(info.FilePath);
                var state = JsonSerializer.Deserialize<GameStateData>(json, _loadOptions);
                if (state != null)
                {
                    info.Turn = state.Turn;
                    info.SavedAtUtc = state.SavedAtUtc;
                }
                else
                {
                    info.Exists = false;
                }
            }
            catch
            {
                info.Exists = false;
            }

            return info;
        }

        internal void SaveGameToSlot(int slotIndex, GameTime gameTime)
        {
            try
            {
                var state = BuildSaveState();
                string json = JsonSerializer.Serialize(state, _saveOptions);
                AtomicWrite(GetSaveSlotPath(slotIndex), json);
                InvalidateSaveSlotInfoCache();

                _messageManager.Show($"Game saved to slot {slotIndex + 1}.", MessageType.Info, null, "INFO");
            }
            catch (Exception ex)
            {
                _messageManager.Show($"Failed to save game: {ex.Message}", MessageType.Info, null, "INFO");
            }
        }

        internal void LoadGameFromSlot(int slotIndex, GameTime gameTime)
        {
            try
            {
                string path = GetReadableSaveSlotPath(slotIndex);
                if (!File.Exists(path))
                {
                    _messageManager.Show("This save slot is empty.", MessageType.Info, null, "INFO");
                    return;
                }

                string json = File.ReadAllText(path);
                GameStateData state = JsonSerializer.Deserialize<GameStateData>(json, _loadOptions);

                if (state == null)
                {
                    _messageManager.Show("Save file is empty or invalid.", MessageType.Info, null, "INFO");
                    return;
                }

                RestoreFromSaveState(state);

                CurrentState = GameState.GalaxyMap;
                _messageManager.Show($"Loaded game from slot {slotIndex + 1}.", MessageType.Info, null, "INFO");
            }
            catch (Exception ex)
            {
                _messageManager.Show($"Failed to load game: {ex.Message}", MessageType.Info, null, "INFO");
            }
        }

        // -----------------------------
        // Save/Load for numbered save slots only
        // -----------------------------

        // -----------------------------
        // Build Save State
        // -----------------------------
        private GameStateData BuildSaveState()
        {
            if (StarPositions == null) StarPositions = new List<Vector2>();

            return new GameStateData
            {
                // Metadata
                SaveVersion = CurrentSaveVersion,
                SavedAtUtc = DateTime.UtcNow,
                NumPlanets = Settings.NumberOfPlanets,
                Density = Settings.Density,
                MapSize = Settings.MapSize,

                // UI / selection
                Turn = State.Turn,
                ScrollOffset = ScrollOffset,
                PosX = PosX,
                PosY = PosY,
                CurrentPlanet = CurrentPlanet,
                hasRecruitedThisTurn = (bool[])hasRecruitedThisTurn.Clone(),

                // World
                Planets = Planets,
                Units = _unitManager._units,
                NextID = State.NextId,
                TurnLimit = Settings.TurnLimit,
                Difficulty = Settings.Difficulty,
                Result = State.Result,
                FinalScore = State.FinalScore,
                ActiveProject = State.ActiveProject,
                ProjectPaid = State.ProjectPaid,
                ProjectDone = State.ProjectDone,
                TurnActions = new List<TurnAction>(TurnActions ?? new List<TurnAction>()),
                RegionDatas = RegionDatas,
                TurnLogText = File.Exists(Constants.TURN_LOG_FILE) ? File.ReadAllText(Constants.TURN_LOG_FILE) : string.Empty,

                // Tech
                Techs = Techs,
                GlobalScience = _techManager.GlobalScience,
                CurrentResearch = _techManager.CurrentResearch,
                EventsEnabled = Settings.EventsEnabled,

                // Visuals
                StarPositions = new List<Vector2>(StarPositions),

                Rivals = [.. Rivals.Select(SaveEmpire)],
                ScoreHistory = ScoreHistory,

                // === SHIPS ===
                Ships = new List<Ship>(_shipManager.Ships ?? new List<Ship>()),
                NextShipNumbers = _shipManager.NextShipNumbers.ToDictionary(pair => pair.Key, pair => pair.Value),
            };
        }

        // -----------------------------
        // Restore from Save State
        // -----------------------------
        private void RestoreFromSaveState(GameStateData state)
        {
            if (state.SaveVersion > CurrentSaveVersion)
                throw new InvalidDataException($"Save version {state.SaveVersion} was created by a newer version of the game.");
            // Older saves are not converted
            if (state.SaveVersion < CurrentSaveVersion)
                throw new InvalidDataException($"Save version {state.SaveVersion} is from an older version of the game and cannot be loaded.");

            int savedPlanetCount = state.NumPlanets;

            if (state.Planets == null || savedPlanetCount <= 0 || state.Planets.Length != savedPlanetCount)
                throw new InvalidDataException("The save contains an invalid or inconsistent planet count.");

            if (state.Planets.Any(p => p == null))
                throw new InvalidDataException("The save contains an empty planet entry.");

            if (state.Techs != null && state.Techs.Count != GameData.Technologies.Count)
                throw new InvalidDataException("The save was made with a different technology tree and cannot be loaded.");

            if (state.Units != null && state.Units.Any(u => u == null || u.Planet < 0 || u.Planet >= savedPlanetCount))
                throw new InvalidDataException("The save contains a unit on a planet that does not exist.");

            if (state.Ships != null && state.Ships.Any(s => s == null || s.AssignedPlanet < 0 || s.AssignedPlanet >= savedPlanetCount ||
                                                         s.TargetPlanet >= savedPlanetCount))
                throw new InvalidDataException("The save contains a ship that refers to a planet that does not exist.");

            if (state.Rivals == null || state.Rivals.Count > Players.MaxRivals ||
                state.Rivals.Any(r => r?.Techs?.Count != GameData.Technologies.Count ||
                    r.HomePlanet < 0 || r.HomePlanet >= savedPlanetCount || !Enum.IsDefined(r.Style) ||
                    r.Units.Any(u => u.Planet < 0 || u.Planet >= savedPlanetCount) ||
                    r.Ships.Any(s => s.AssignedPlanet < 0 || s.AssignedPlanet >= savedPlanetCount || s.TargetPlanet >= savedPlanetCount)))
                throw new InvalidDataException("The save contains invalid rival data.");

            Settings.NumberOfPlanets = savedPlanetCount;
            Settings.Rivals = state.Rivals.Count;
            Settings.Density = state.Density;
            Settings.MapSize = state.MapSize;
            Settings.Difficulty = state.Difficulty;
            if (state.EventsEnabled.HasValue) Settings.EventsEnabled = state.EventsEnabled.Value;

            // 1) Restore World Data (Planets, TurnActions, etc. — preserves Name/Dimens/Status)
            Planets = state.Planets;
            TurnActions = state.TurnActions ?? new List<TurnAction>();

            // 2) Initialize static data (sets HabitatTypes, recreates managers, preserves Planets)
            InitializeBasicData(clearTurnLog: false, clearTurnActions: false, resetPlanetData: false);  // ← preserve loaded Planets data and TurnActions during restore

            // 3) Regenerate RegionDatas & hex positions (critical for PlanetScreen!)
            RegionDatas = new RegionData[Constants.MAX_PLANET_DIMENS + 1];  // Fresh array
            Functions.GenHex(RegionDatas); // Rebuild hex positions

            // 4) Copy Neighbors
            if (GameData.NeighborsData != null)
            {
                if (Neighbors == null || Neighbors.Length != GameData.NeighborsData.Length)
                    Neighbors = new int[GameData.NeighborsData.Length];
                Array.Copy(GameData.NeighborsData, Neighbors, GameData.NeighborsData.Length);
            }

            // 5) UI/Runtime state
            State.Turn = state.Turn;
            ScrollOffset = state.ScrollOffset;
            PosX = state.PosX;
            PosY = state.PosY;
            CurrentPlanet = state.CurrentPlanet;
            hasRecruitedThisTurn = new bool[Settings.NumberOfPlanets];
            if (state.hasRecruitedThisTurn != null)
            {
                Array.Copy(
                    state.hasRecruitedThisTurn,
                    hasRecruitedThisTurn,
                    Math.Min(state.hasRecruitedThisTurn.Length, hasRecruitedThisTurn.Length));
            }

            // Never alias the static GameData list: research progress is mutated in place.
            var restoredTechs = state.Techs != null ? state.Techs.ToList() : CloneTechnologies(GameData.Technologies);
            Techs.Clear();
            Techs.AddRange(restoredTechs);
            _techManager.GlobalScience = state.GlobalScience;
            _techManager.CurrentResearch = state.CurrentResearch;

            for (int i = 0; i < Rivals.Count; i++)
                RestoreEmpire(Rivals[i], state.Rivals[i]);
            ScoreHistory = state.ScoreHistory ?? [];

            // Cached label sizes and UI selections belong to the previous game
            _planetNameSizeCache.Clear();
            _planetScreen.ResetSelection();

            // 7) Starfield
            if (state.StarPositions != null && state.StarPositions.Count > 0)
            {
                StarPositions = [.. state.StarPositions];
            }
            else
            {
                GenerateStars();
            }

            // 8) Restore turn log file
            if (!string.IsNullOrEmpty(state.TurnLogText))
            {
                File.WriteAllText(Constants.TURN_LOG_FILE, state.TurnLogText);
            }
            else if (File.Exists(Constants.TURN_LOG_FILE))
            {
                File.Delete(Constants.TURN_LOG_FILE);
            }

            // 9) Restore ships and units (managers already recreated in InitializeBasicData)
            _shipManager.SetShipsAndId(state.Ships, state.NextShipNumbers);
            _unitManager.SetUnitsAndId(state.Units);
            State.NextId = state.NextID;
            Settings.TurnLimit = state.TurnLimit;
            State.Result = state.Result;
            State.FinalScore = state.FinalScore;
            State.SetProjects(state.ActiveProject, state.ProjectPaid, state.ProjectDone);

            // 9) Zoom is not saved: start at 100% and clamp scroll offsets
            GalaxyZoom = 1f;
            ScrollOffset.X = MathHelper.Clamp(ScrollOffset.X, 0, Settings.MapWidth - Constants.SCREEN_WIDTH);
            ScrollOffset.Y = MathHelper.Clamp(ScrollOffset.Y, 0, Settings.MapHeight - (Constants.SCREEN_HEIGHT - Constants.TOP_BAR_HEIGHT));
            PosX = (int)ScrollOffset.X;
            PosY = (int)ScrollOffset.Y;
        }

        private static EmpireData SaveEmpire(Empire empire) => new()
        {
            Units = empire.Units._units,
            Ships = [.. empire.Ships.Ships],
            NextShipNumbers = empire.Ships.NextShipNumbers.ToDictionary(pair => pair.Key, pair => pair.Value),
            TurnActions = empire.TurnActions,
            Techs = empire.Techs,
            GlobalScience = empire.Technology.GlobalScience,
            CurrentResearch = empire.Technology.CurrentResearch,
            RecruitedThisTurn = empire.State.RecruitedThisTurn,
            HomePlanet = empire.State.HomePlanet,
            Style = empire.State.Style,
            ActiveProject = empire.State.ActiveProject,
            ProjectPaid = empire.State.ProjectPaid,
            ProjectDone = empire.State.ProjectDone,
        };

        private static void RestoreEmpire(Empire empire, EmpireData data)
        {
            empire.Units.SetUnitsAndId(data.Units);
            empire.Ships.SetShipsAndId(data.Ships, data.NextShipNumbers);
            empire.TurnActions.AddRange(data.TurnActions);
            empire.Techs.Clear();
            empire.Techs.AddRange(data.Techs);
            empire.Technology.GlobalScience = data.GlobalScience;
            empire.Technology.CurrentResearch = data.CurrentResearch;
            data.RecruitedThisTurn?.AsSpan(0, Math.Min(data.RecruitedThisTurn.Length, empire.State.RecruitedThisTurn.Length))
                .CopyTo(empire.State.RecruitedThisTurn);
            empire.State.HomePlanet = data.HomePlanet;
            SetStyle(empire, data.Style);
            empire.State.SetProjects(data.ActiveProject, data.ProjectPaid, data.ProjectDone);
        }

        // -----------------------------
        // Atomic File Write
        // -----------------------------
        private static void AtomicWrite(string path, string content)
        {
            string directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string temp = path + ".tmp";
            File.WriteAllText(temp, content);
            if (File.Exists(path))
            {
                File.Replace(temp, path, null);
            }
            else
            {
                File.Move(temp, path);
            }
        }
    }
}
