using System.Text;
using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    public partial class BH
    {
        internal List<Empire> Rivals = [];
        /// <summary>Score of every player at the start of each turn: [turn][empire].</summary>
        internal List<int[]> ScoreHistory = [];
        /// <summary>Debug aid (F9): shows the owner of every planet, ignoring what has been explored.</summary>
        internal bool RevealRivals;
        internal readonly TerritoryMap _territory = new();

        private Empire CreateRival(int empireId)
        {
            var state = new RuntimeState(empireId, State.Clock) { RecruitedThisTurn = new bool[Settings.NumberOfPlanets] };
            var empire = new Empire(state, Settings, Planets, [], CloneTechnologies(GameData.Technologies), HabitatTypes,
                UnitTypes, PlanetImprovements, _regionBonusManager, _messageManager);

            empire.Session = new GameSession
            {
                Settings = Settings,
                State = state,
                World = new GameWorld
                {
                    Planets = Planets,
                    TurnActions = empire.TurnActions,
                    Technologies = empire.Techs,
                    HabitatTypes = HabitatTypes,
                    UnitTypes = UnitTypes,
                    PlanetImprovements = PlanetImprovements,
                    ShipTypes = Ships,
                    Neighbors = Neighbors
                }
            };
            empire.Session.Services = new GameServices
            {
                Production = empire.Production,
                RegionBonuses = _regionBonusManager,
                Ships = empire.Ships,
                Technology = empire.Technology,
                Units = empire.Units,
                Events = new EventManager(() => empire.Session, Rand, GameData.GameEvents),
                Messages = _messageManager, // never used: rivals open no dialogs
                EndTurn = new EndTurnManager(() => empire.Session)
            };
            empire.Ai = new OpponentAI(() => empire.Session);
            return empire;
        }

        // Rival home planets are copies of the human one, as far from each other as the galaxy allows
        private void PlaceRivals()
        {
            var homes = new List<int> { 0 };
            if (Rivals.Count > 0)
                DrawStyles();
            foreach (Empire rival in Rivals)
            {
                int best = Enumerable.Range(0, Planets.Length)
                    .Where(i => !homes.Contains(i))
                    .MaxBy(i => homes.Min(h => SquaredDistance(Planets[i], Planets[h])));
                homes.Add(best);

                CopyHomePlanet(Planets[0], Planets[best]);
                Planets[best].Colonize(rival.Id);
                rival.State.HomePlanet = best;
                rival.Units.StartingUnits(best);
                rival.Ships.StartingShips(best, Settings.StartingProbes);
            }
        }

        // Each rival gets a different style, drawn at random
        private void DrawStyles()
        {
            var styles = Enum.GetValues<RivalStyle>().OrderBy(_ => Rand.Next()).ToList();
            foreach (Empire rival in Rivals)
                SetStyle(rival, styles[rival.Id - 1]);
        }

        private static void SetStyle(Empire rival, RivalStyle style)
        {
            rival.State.Style = style;
            Players.SetRivalName(rival.Id, style);
        }

        private static long SquaredDistance(Planet a, Planet b)
        {
            long dx = a.XPos - b.XPos, dy = a.YPos - b.YPos;
            return dx * dx + dy * dy;
        }

        // Everything that affects the game is copied; name, position and colour stay
        private static void CopyHomePlanet(Planet source, Planet target)
        {
            target.Dimens = source.Dimens;
            target.Temperature = source.Temperature;
            target.Population = source.Population;
            target.Food = source.Food;
            target.Mat = source.Mat;
            target.Energy = source.Energy;
            target.Habitat = [.. source.Habitat];
            target.HabitatPopulated = [.. source.HabitatPopulated];
            target.Improvements = [.. source.Improvements];
            target.OccupiedByUnit = [.. source.OccupiedByUnit];
            target.RegionBonuses = [.. source.RegionBonuses];
            target.RegionBonusRegions = [.. source.RegionBonusRegions];
        }

        // After the human player: the rivals play in order, then the ships of every empire react to the
        // planets colonized this turn
        private void FinishTurn(List<string> summary)
        {
            int[] ownersBefore = [.. Planets.Select(p => p.OwnerId)];
            var reports = Rivals.ToDictionary(rival => rival.Id, PlayRival);

            for (int i = 0; i < Planets.Length; i++)
            {
                Planet planet = Planets[i];
                if (ownersBefore[i] == Planet.NoOwner && planet.OwnerId > Planet.HumanEmpire && planet.Status == PlanetStatus.Explored)
                    summary.Add($"{Players.Name(planet.OwnerId)} has colonized {planet.Name}.");
            }

            summary.AddRange(_shipManager.ReactToColonies(State.Turn));
            foreach (Empire rival in Rivals)
                reports[rival.Id].AddRange(rival.Ships.ReactToColonies(State.Turn));

            RecordScores();

#if DEBUG
            foreach (Empire rival in Rivals)
                summary.Add($"--- {Players.Name(rival.Id)} ({ScoreHistory[^1][rival.Id]} points) ---\n" +
                            (reports[rival.Id].Count > 0 ? string.Join("\n", reports[rival.Id]) : "Nothing to report"));
#endif
        }

#if DEBUG
        /// <summary>
        /// Developer tool to compare balance: the rival AI also plays the human empire for a number of turns,
        /// then the score chart opens.
        /// </summary>
        internal void AutoPlay(int turns, GameTime gameTime)
        {
            var player = new OpponentAI(() => Session);
            for (int i = 0; i < turns; i++)
            {
                if (!Planets.Any(p => p.OwnerId == Planet.HumanEmpire && p.Population > 0)) break;

                bool running = State.Result == GameResult.None;
                player.PlanTurn();
                _endTurnManager.EndTurn(gameTime);
                _messageManager.Dismiss(); // the turn summary
                if (running && State.Result != GameResult.None) break;
            }
            CurrentState = GameState.Scores;
        }
#endif

        private List<string> PlayRival(Empire rival)
        {
            if (!Planets.Any(p => p.OwnerId == rival.Id && p.Population > 0))
                return ["Has no colonists left"];

            // Orders carry the number of the turn just played, like the player's, so that equal trips
            // and constructions finish at the same time
            State.Clock.Turn--;
            List<string> report = rival.Ai.PlanTurn();
            State.Clock.Turn++;

            report.AddRange(rival.Session.Services.EndTurn.ResolveEmpire());
            return report;
        }

        internal void RecordScores() => ScoreHistory.Add([.. CurrentScores().Select(score => score.Total)]);

        /// <summary>Score of every player right now, indexed by empire.</summary>
        internal ScoreBreakdown[] CurrentScores() =>
        [
            ScoreBreakdown.Calculate(Planets, Techs, State),
            .. Rivals.Select(rival => ScoreBreakdown.Calculate(Planets, rival.Techs, rival.State))
        ];

        /// <summary>The player's place in the ranking; ties go to the player.</summary>
        private int HumanPosition()
        {
            ScoreBreakdown[] scores = CurrentScores();
            return 1 + scores.Skip(1).Count(score => score.Total > scores[0].Total);
        }

        private static string Ordinal(int position) => position switch
        {
            1 => "1st",
            2 => "2nd",
            3 => "3rd",
            _ => $"{position}th"
        };

        /// <summary>Owner of a planet as far as the human player knows, or Planet.NoOwner.</summary>
        internal int KnownOwner(Planet planet) =>
            RevealRivals || planet.OwnerId == Planet.HumanEmpire || planet.Status == PlanetStatus.Explored
                ? planet.OwnerId
                : Planet.NoOwner;

        /// <summary>Opens the information card of a known rival planet. False if the planet is not one.</summary>
        internal bool TryShowRivalCard(int planetIndex)
        {
            Planet planet = Planets[planetIndex];
            int owner = KnownOwner(planet);
            if (owner == Planet.NoOwner || owner == Planet.HumanEmpire)
                return false;

            var text = new StringBuilder($"Owner: {Players.Name(owner)}\n\n");
            PlanetIntel intel = planet.Intel ?? (RevealRivals ? PlanetIntel.Of(planet, State.Turn) : null);
            if (intel == null)
            {
                text.Append("No probe data yet");
            }
            else
            {
                text.Append($"Size: {intel.Dimens} regions\nTemperature: {intel.Temperature} C\n")
                    .Append($"Population: {intel.Population}\nRegion bonuses: {intel.Bonuses}\n\n")
                    .Append($"Probe data from turn {intel.Turn}");
            }

            _messageManager.Show(text.ToString(), MessageType.Info, null, planet.Name);
            _messageManager.Accent = Players.Color(owner);
            return true;
        }
    }
}
