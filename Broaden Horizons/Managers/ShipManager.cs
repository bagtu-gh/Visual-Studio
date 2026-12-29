using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    public class ShipManager(List<TurnAction> turnAction, Planet[] planets, List<Tech> techs, MessageManager messageManager, RuntimeState runtime)
    {
        private readonly List<TurnAction> _turnAction = turnAction;
        private readonly Planet[] _planets = planets;
        private readonly List<Tech> _techs = techs;
        private readonly MessageManager _messageManager = messageManager;
        private int EmpireId => runtime.EmpireId;
        private readonly List<Ship> _ships = new List<Ship>();
        private readonly Dictionary<ShipTypeEnum, int> _nextShipNumbers = new();

        // Save/Load Support
        public IReadOnlyList<Ship> Ships => _ships;             // Read-only access
        public IReadOnlyDictionary<ShipTypeEnum, int> NextShipNumbers => _nextShipNumbers;
        public void SetShipsAndId(
            List<Ship> ships,
            IReadOnlyDictionary<ShipTypeEnum, int> nextShipNumbers)
        {
            _ships.Clear();
            if (ships != null) _ships.AddRange(ships);

            _nextShipNumbers.Clear();
            if (nextShipNumbers != null)
            {
                foreach (var (type, number) in nextShipNumbers)
                {
                    if (number > 0)
                        _nextShipNumbers[type] = number;
                }
            }
        }

        public void StartingShips(int planetId, int numberOfProbes)
        {
            ShipType probeType = GameData.ShipTypesByType[ShipTypeEnum.Probe];
            for (int i = 1; i <= numberOfProbes; i++)
            {
                int number = AllocateShipNameNumber(probeType);
                _ships.Add(new Ship
                {
                    ID = runtime.AllocateId(),
                    Name = $"{probeType.Name} {number}",
                    TypeIndex = ShipTypeEnum.Probe,
                    AssignedPlanet = planetId,
                    Status = ShipStatus.Docked,
                    CurrentPosition = new Vector2(_planets[planetId].XPos, _planets[planetId].YPos)
                });
            }
            /*var startingShip2 = new Ship
            {
                Id = runtime.AllocateId(),
                Name = "Colony Ship 2",
                TypeIndex = ShipTypeEnum.ColonyShip,
                AssignedPlanet = planetId,
                Status = ShipStatus.Docked,
                CurrentPosition = new Vector2(_planets[planetId].XPos, _planets[planetId].YPos)
            };
            _ships.Add(startingShip2);
            /*var startingShip3 = new Ship
            {
                Id = runtime.AllocateId(),
                Name = "Freighter 1",
                TypeIndex = ShipTypeEnum.Freighter,
                AssignedPlanet = planetId,
                Status = ShipStatus.Docked,
                CurrentPosition = new Vector2(_planets[planetId].XPos, _planets[planetId].YPos)
            };
            _ships.Add(startingShip3);*/
        }

        public List<int> GetAvailableShipTypes()
        {
            var available = new List<int>();
            for (int i = 0; i < GameData.ShipTypes.Count; i++)
            {
                var st = GameData.ShipTypes[i];
                if (st.RequiredTech == -1 || _techs[st.RequiredTech].IsResearched)
                    available.Add(i);
            }
            return available;
        }

        public List<Ship> GetShipsOnPlanet(int planetId)
        {
            return _ships.FindAll(u => u.AssignedPlanet == planetId);
        }

        // A ship is maintained by the planet it is assigned to; if the empire does not own that
        // planet, the home planet pays
        private int MaintenancePlanet(Ship ship) =>
            _planets[ship.AssignedPlanet].StatusFor(EmpireId) == PlanetStatus.Owned ? ship.AssignedPlanet : runtime.HomePlanet;

        public List<Ship> GetShipsMaintainedBy(int planetId) => _ships.FindAll(s => MaintenancePlanet(s) == planetId);

        public List<Ship> GetShipsInTransit()
        {
            return _ships.FindAll(u => u.Status == ShipStatus.InTransit);
        }

        public Ship GetShipById(int id)
        {
            return _ships.FirstOrDefault(s => s.ID == id);
        }

        public void StartBuildingShip(int planetId, ShipType st, int turn)
        {
            _planets[planetId].Mat -= st.MatCost;

            int number = AllocateShipNameNumber(st);

            Ship ship = new Ship
            {
                ID = runtime.AllocateId(),
                Name = $"{st.Name} {number}",
                TypeIndex = st.Type,
                AssignedPlanet = planetId,
                Status = ShipStatus.UnderConstruction
            };
            _ships.Add(ship);
            _turnAction.Add(new TurnAction
            {
                ActionTurn = turn,
                TurnFinal = turn + st.TurnsToBuild,
                PlanetCode = planetId,
                ID = ship.ID,
                ActionType = ActionType.BuildingShip
            });
        }

        private int AllocateShipNameNumber(ShipType shipType)
        {
            if (!_nextShipNumbers.TryGetValue(shipType.Type, out int number))
                number = 1;

            while (_ships.Any(ship => ship.Name == $"{shipType.Name} {number}"))
                number++;

            _nextShipNumbers[shipType.Type] = number + 1;
            return number;
        }

        public List<string> ProcessEndTurn(int currentTurn)
        {
            var messages = new List<string>();

            foreach (var ship in GetActiveShips().ToList())
            {
                ProcessShip(ship, currentTurn, messages);
            }

            return messages;
        }

        private IEnumerable<Ship> GetActiveShips()
        {
            return _ships.Where(s =>
                s.Status == ShipStatus.InTransit ||
                (s.TypeIndex == ShipTypeEnum.Terraformer &&
                 s.Status == ShipStatus.Docked));
        }

        private void ProcessShip(Ship ship, int currentTurn, List<string> messages)
        {
            switch (ship.TypeIndex)
            {
                case ShipTypeEnum.Probe:
                    ProcessProbe(ship, currentTurn, messages);
                    break;

                case ShipTypeEnum.Freighter:
                    ProcessFreighter(ship, currentTurn, messages);
                    break;

                case ShipTypeEnum.ColonyShip:
                    ProcessColonyShip(ship, currentTurn, messages);
                    break;

                case ShipTypeEnum.Terraformer:
                    ProcessTerraformer(ship, currentTurn, messages);
                    break;
            }
        }

        // A probe is single use: it flies to its target, surveys the planet on arrival and is lost.
        private void ProcessProbe(Ship ship, int currentTurn, List<string> messages)
        {
            UpdateLinearMovement(ship, currentTurn);

            if (currentTurn < ship.FinalTurnAction)
                return;

            var targetPlanet = _planets[ship.TargetPlanet];

            bool firstVisit = targetPlanet.StatusFor(EmpireId) == PlanetStatus.ProbeEnRoute;
            if (firstVisit)
            {
                targetPlanet.SetStatus(EmpireId, PlanetStatus.Explored);
            }

            if (EmpireId == Planet.HumanEmpire && targetPlanet.IsColonyOfOther(EmpireId))
                targetPlanet.Intel = PlanetIntel.Of(targetPlanet, currentTurn);

            string discovery = firstVisit ? $"You have explored {targetPlanet.Name}" : $"New data on {targetPlanet.Name}";
            messages.Add($"{discovery}. {ship.Name} was lost on arrival.");
            _ships.Remove(ship);
        }

        private void ProcessFreighter(Ship ship, int currentTurn, List<string> messages)
        {
            UpdateLinearMovement(ship, currentTurn);

            if (currentTurn < ship.FinalTurnAction)
                return;

            var targetPlanet = _planets[ship.TargetPlanet];

            targetPlanet.Food += ship.CargoFood;
            targetPlanet.Mat += ship.CargoMat;

            messages.Add(
                $"Freighter arrived at {targetPlanet.Name}. " +
                $"Delivered {ship.CargoFood} Food and {ship.CargoMat} Materials.");

            DockShip(ship, ship.TargetPlanet);

            ship.CargoFood = 0;
            ship.CargoMat = 0;
        }

        private void ProcessColonyShip(Ship ship, int currentTurn, List<string> messages)
        {
            UpdateLinearMovement(ship, currentTurn);

            if (currentTurn < ship.FinalTurnAction)
                return;

            if (ship.TargetPlanet == ship.AssignedPlanet)
                UnloadReturningColonists(ship, messages);
            else if (_planets[ship.TargetPlanet].IsColonyOfOther(EmpireId))
                TurnColonyShipBack(ship, currentTurn, messages); // someone else got there this very turn
            else
                EstablishColony(ship, messages);
        }

        /// <summary>
        /// Called once every empire has played: ships that depend on a planet another empire has just
        /// colonized change course.
        /// </summary>
        public List<string> ReactToColonies(int currentTurn)
        {
            var messages = new List<string>();
            foreach (Ship ship in _ships)
            {
                bool inTransit = ship.Status == ShipStatus.InTransit;
                if (ship.TypeIndex == ShipTypeEnum.ColonyShip && inTransit &&
                    ship.TargetPlanet != ship.AssignedPlanet && _planets[ship.TargetPlanet].IsColonyOfOther(EmpireId))
                {
                    TurnColonyShipBack(ship, currentTurn, messages);
                }
                else if (ship.TypeIndex == ShipTypeEnum.Terraformer && ship.Status != ShipStatus.UnderConstruction)
                {
                    int planetId = inTransit ? ship.TargetPlanet : ship.AssignedPlanet;
                    if (_planets[planetId].IsColonyOfOther(EmpireId))
                        SendTerraformerHome(ship, planetId, currentTurn, messages);
                }
            }
            return messages;
        }

        // The way back takes as long as the way already flown
        private void TurnColonyShipBack(Ship ship, int currentTurn, List<string> messages)
        {
            Planet lost = _planets[ship.TargetPlanet];
            int turns = Math.Max(1, Math.Min(currentTurn, ship.FinalTurnAction) - ship.BeginTurnAction);
            Redirect(ship, ship.AssignedPlanet, currentTurn, turns);
            messages.Add($"{Players.Name(lost.OwnerId)} colonized {lost.Name}. {ship.Name} is turning back " +
                         $"and will arrive at turn {ship.FinalTurnAction}.");
        }

        private void UnloadReturningColonists(Ship ship, List<string> messages)
        {
            Planet origin = _planets[ship.AssignedPlanet];
            origin.Population += Constants.COLONY_POPULATION_COST;
            origin.Food += Constants.COLONY_FOOD_CARGO;
            origin.Mat += Constants.COLONY_MATERIAL_CARGO;
            DockShip(ship, ship.AssignedPlanet);
            messages.Add($"{ship.Name} is back at {origin.Name}: colonists and cargo have been unloaded.");
        }

        private void SendTerraformerHome(Ship ship, int lostPlanet, int currentTurn, List<string> messages)
        {
            if (ship.Status == ShipStatus.Docked)
                ship.CurrentPosition = GetPlanetPosition(ship.AssignedPlanet);

            int home = runtime.HomePlanet;
            float distance = Vector2.Distance(ship.CurrentPosition, GetPlanetPosition(home));
            int turns = Math.Max(1, (int)Math.Ceiling(distance / GameData.ShipTypesByType[ship.TypeIndex].Speed));
            Redirect(ship, home, currentTurn, turns);
            ship.AssignedPlanet = home;

            Planet lost = _planets[lostPlanet];
            messages.Add($"{Players.Name(lost.OwnerId)} colonized {lost.Name}. {ship.Name} is heading home " +
                         $"and will arrive at turn {ship.FinalTurnAction}.");
        }

        // Starts a new trip from wherever the ship is now
        private void Redirect(Ship ship, int destination, int currentTurn, int turns)
        {
            ship.RouteStart = ship.CurrentPosition;
            ship.TargetPlanet = destination;
            ship.Status = ShipStatus.InTransit;
            ship.BeginTurnAction = currentTurn;
            ship.FinalTurnAction = currentTurn + turns;
        }

        private void EstablishColony(Ship ship, List<string> messages)
        {
            var targetPlanet = _planets[ship.TargetPlanet];

            // Another colony ship may have arrived first: reinforce instead of wiping the existing colony.
            if (targetPlanet.StatusFor(EmpireId) == PlanetStatus.Owned)
            {
                targetPlanet.Population += Constants.COLONY_POPULATION_COST;
                targetPlanet.Food += Constants.COLONY_FOOD_CARGO;
                targetPlanet.Mat += Constants.COLONY_MATERIAL_CARGO;
                targetPlanet.Energy += Constants.COLONY_STARTING_ENERGY;
                messages.Add($"Colony ship reinforced {targetPlanet.Name} with {Constants.COLONY_POPULATION_COST} colonists.");
                _ships.Remove(ship);
                return;
            }

            targetPlanet.Colonize(EmpireId);
            targetPlanet.Habitat[0] = 0; // City
            targetPlanet.HabitatPopulated[0] = true;
            targetPlanet.Improvements[0] = -1;
            targetPlanet.OccupiedByUnit[0] = -1;
            targetPlanet.Population = Constants.COLONY_POPULATION_COST;
            targetPlanet.Food = Constants.COLONY_FOOD_CARGO;
            targetPlanet.Mat = Constants.COLONY_MATERIAL_CARGO;
            targetPlanet.Energy = Constants.COLONY_STARTING_ENERGY;

            messages.Add(
                $"Colony established on {targetPlanet.Name}.\n" +
                $"{Constants.COLONY_POPULATION_COST} colonists founded the first city region\n" +
                $"with {Constants.COLONY_FOOD_CARGO} food and {Constants.COLONY_MATERIAL_CARGO} materials."
            );

            _ships.Remove(ship);
        }

        private void ProcessTerraformer(Ship ship, int currentTurn, List<string> messages)
        {
            if (ship.Status != ShipStatus.InTransit)
            {
                ProcessTerraforming(ship, messages);
                return;
            }

            UpdateLinearMovement(ship, currentTurn);

            if (currentTurn < ship.FinalTurnAction)
                return;

            var targetPlanet = _planets[ship.TargetPlanet];

            messages.Add($"Terraformer arrived at {targetPlanet.Name}");

            DockShip(ship, ship.TargetPlanet);
        }

        private void ProcessTerraforming(Ship ship, List<string> messages)
        {
            var planet = _planets[ship.AssignedPlanet];
            if (planet.IsColonyOfOther(EmpireId))
                return;

            if (planet.StatusFor(EmpireId) != PlanetStatus.Owned &&
                planet.StatusFor(EmpireId) != PlanetStatus.Explored)
            {
                return;
            }

            int oldTemp = planet.Temperature;
            int delta = 0;
            var range = GameData.TemperateRange;

            if (planet.Temperature > range.MaxTemp)
            {
                delta = -Constants.TERRAFORMER_TEMP_CHANGE;
            }
            else if (planet.Temperature < range.MinTemp)
            {
                delta = Constants.TERRAFORMER_TEMP_CHANGE;
            }

            if (delta == 0)
                return;

            planet.Temperature += delta;

            messages.Add(
                $"{ship.Name} adjusted temperature on {planet.Name} " +
                $"(From {oldTemp} to {planet.Temperature})");
        }

        public Vector2 GetPlanetPosition(int planetId)
        {
            var planet = _planets[planetId];
            return new Vector2(planet.XPos, planet.YPos);
        }

        private static float GetProgress(Ship ship, int currentTurn)
        {
            if (currentTurn <= ship.BeginTurnAction)
                return 0f;

            if (currentTurn >= ship.FinalTurnAction)
                return 1f;

            int totalTurns = ship.FinalTurnAction - ship.BeginTurnAction;

            return (currentTurn - ship.BeginTurnAction) / (float)totalTurns;
        }

        private void UpdateLinearMovement(Ship ship, int currentTurn)
        {
            var origin = ship.RouteStart ?? GetPlanetPosition(ship.AssignedPlanet);
            var target = GetPlanetPosition(ship.TargetPlanet);

            ship.CurrentPosition =
                Vector2.Lerp(origin, target, GetProgress(ship, currentTurn));
        }

        private void DockShip(Ship ship, int planetId)
        {
            ship.AssignedPlanet = planetId;
            ship.Status = ShipStatus.Docked;
            ship.CurrentPosition = GetPlanetPosition(planetId);
            ship.TargetPlanet = -1;
            ship.RouteStart = null;
        }

        private void ShowResult(LaunchResult result) =>
            _messageManager.Show(result.Message, MessageType.Info, null, result.Launched ? "INFO" : "WARNING", !result.Launched);

        public void ShowProbeLaunchMenu(Ship ship, int turn)
        {
            var planetData = new List<(int PlanetIndex, string name, float Distance, int TurnsNeeded, int EnergyNeeded, bool HasEnoughEnergy, string OptionString)>();

            for (int i = 0; i < _planets.Length; i++)
            {
                PlanetStatus status = _planets[i].StatusFor(EmpireId);
                bool rivalColony = status == PlanetStatus.Explored && _planets[i].IsColonyOfOther(EmpireId) &&
                    !_ships.Any(s => s.TypeIndex == ShipTypeEnum.Probe && s.Status == ShipStatus.InTransit && s.TargetPlanet == i);

                if (i != ship.AssignedPlanet && (status == PlanetStatus.Unexplored || rivalColony))
                {
                    float distance = Vector2.Distance(
                        new Vector2(_planets[ship.AssignedPlanet].XPos, _planets[ship.AssignedPlanet].YPos),
                        new Vector2(_planets[i].XPos, _planets[i].YPos)
                    );
                    int turnsNeeded = (int)Math.Ceiling(distance / GameData.ShipTypesByType[ship.TypeIndex].Speed);
                    turnsNeeded = Math.Max(1, turnsNeeded);
                    int energyNeeded = turnsNeeded * GameData.ShipTypesByType[ship.TypeIndex].EnergyperTurn;
                    string owner = rivalColony ? $" [{Players.Name(_planets[i].OwnerId)}]" : "";
                    string optionString = $"{_planets[i].Name}{owner} ({distance:0} units) Turns to arrive: {turnsNeeded} Energy: {energyNeeded}";

                    planetData.Add((i, _planets[i].Name, distance, turnsNeeded, energyNeeded, energyNeeded <= _planets[ship.AssignedPlanet].Energy, optionString));
                }
            }

            planetData.Sort((a, b) => a.Distance.CompareTo(b.Distance));

            var optionStrings = planetData.Select(data => data.OptionString).ToList();
            var targetPlanets = planetData.Select(data => data.PlanetIndex).ToList();
            var turns = planetData.Select(data => data.TurnsNeeded).ToList();
            var energies = planetData.Select(data => data.EnergyNeeded).ToList();

            _messageManager.ShowSelection($"Choose planet to explore", optionStrings, selectedIndex =>
            {
                if (selectedIndex >= 0)
                {
                    int selectedPlanetIndex = targetPlanets[selectedIndex];
                    LaunchData launchData = new LaunchData
                    {
                        Turn = turn,
                        TurnsNeeded = turns[selectedIndex],
                        EnergyNeeded = energies[selectedIndex],
                        TargetPlanet = selectedPlanetIndex
                    };
                    ShowResult(LaunchProbeShip(ship, launchData));
                }
            }, planetData.Select(data => data.HasEnoughEnergy).ToList());
        }

        public void ShowFreighterLaunchMenu(Ship ship, int turn)
        {
            var planetData = new List<(int PlanetIndex, string name, float Distance, int TurnsNeeded, int EnergyNeeded, bool HasEnoughEnergy, string OptionString)>();
            for (int i = 0; i < _planets.Length; i++)
            {
                if (i != ship.AssignedPlanet && _planets[i].StatusFor(EmpireId) == PlanetStatus.Owned)
                {
                    float distance = Vector2.Distance(
                        new Vector2(_planets[ship.AssignedPlanet].XPos, _planets[ship.AssignedPlanet].YPos),
                        new Vector2(_planets[i].XPos, _planets[i].YPos)
                    );
                    int turnsNeeded = (int)Math.Ceiling(distance / GameData.ShipTypesByType[ship.TypeIndex].Speed);
                    turnsNeeded = Math.Max(1, turnsNeeded);
                    int energyNeeded = turnsNeeded * GameData.ShipTypesByType[ship.TypeIndex].EnergyperTurn;
                    string optionString = $"{_planets[i].Name} ({distance:0} units) Turns to arrive: {turnsNeeded} Energy: {energyNeeded}";
                    planetData.Add((i, _planets[i].Name, distance, turnsNeeded, energyNeeded, energyNeeded <= _planets[ship.AssignedPlanet].Energy, optionString));
                }
            }

            if (planetData.Count == 0)
            {
                _messageManager.Show("No other owned planets to send cargo to", MessageType.Info, null, "INFO");
                return;
            }

            planetData.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            var optionStrings = planetData.Select(data => data.OptionString).ToList();

            _messageManager.ShowSelection("Choose destination planet for Freighter", optionStrings, selectedIndex =>
            {
                if (selectedIndex >= 0)
                {
                    int targetPlanet = planetData[selectedIndex].PlanetIndex;
                    StartFreighterCargoSelection(ship, targetPlanet, turn, planetData[selectedIndex].EnergyNeeded, planetData[selectedIndex].TurnsNeeded);
                }
            }, planetData.Select(data => data.HasEnoughEnergy).ToList());
        }

        public void ShowTerraformerLaunchMenu(Ship ship, int turn)
        {
            var planetData = new List<(int PlanetIndex, string name, float Distance, int TurnsNeeded, int EnergyNeeded, bool HasEnoughEnergy, string OptionString)>();

            for (int i = 0; i < _planets.Length; i++)
            {
                if (i != ship.AssignedPlanet && !_planets[i].IsColonyOfOther(EmpireId) && (_planets[i].StatusFor(EmpireId) == PlanetStatus.Explored || _planets[i].StatusFor(EmpireId) == PlanetStatus.Owned))
                {
                    float distance = Vector2.Distance(
                        new Vector2(_planets[ship.AssignedPlanet].XPos, _planets[ship.AssignedPlanet].YPos),
                        new Vector2(_planets[i].XPos, _planets[i].YPos)
                    );
                    int turnsNeeded = (int)Math.Ceiling(distance / GameData.ShipTypesByType[ship.TypeIndex].Speed);
                    turnsNeeded = Math.Max(1, turnsNeeded);
                    int energyNeeded = turnsNeeded * GameData.ShipTypesByType[ship.TypeIndex].EnergyperTurn;
                    string optionString = $"{_planets[i].Name} ({distance:0} units) Temp: {_planets[i].Temperature} Turns: {turnsNeeded} Energy: {energyNeeded}";

                    planetData.Add((i, _planets[i].Name, distance, turnsNeeded, energyNeeded, energyNeeded <= _planets[ship.AssignedPlanet].Energy, optionString));
                }
            }

            planetData.Sort((a, b) => a.Distance.CompareTo(b.Distance));

            var optionStrings = planetData.Select(data => data.OptionString).ToList();
            var targetPlanets = planetData.Select(data => data.PlanetIndex).ToList();
            var turns = planetData.Select(data => data.TurnsNeeded).ToList();
            var energies = planetData.Select(data => data.EnergyNeeded).ToList();

            _messageManager.ShowSelection($"Choose planet to travel to", optionStrings, selectedIndex =>
            {
                if (selectedIndex >= 0)
                {
                    int selectedPlanetIndex = targetPlanets[selectedIndex];
                    LaunchData launchData = new LaunchData
                    {
                        Turn = turn,
                        TurnsNeeded = turns[selectedIndex],
                        EnergyNeeded = energies[selectedIndex],
                        TargetPlanet = selectedPlanetIndex
                    };
                    ShowResult(LaunchTerraformerShip(ship, selectedPlanetIndex, turn, energies[selectedIndex], turns[selectedIndex]));
                }
            }, planetData.Select(data => data.HasEnoughEnergy).ToList());
        }

        private void StartFreighterCargoSelection(Ship ship, int targetPlanet, int turn, int energyCost, int turnsNeeded)
        {
            var originPlanet = _planets[ship.AssignedPlanet];
            int maxFood = originPlanet.Food;
            int maxMat = originPlanet.Mat;
            int capacity = GameData.ShipTypesByType[ship.TypeIndex].Capacity;

            _messageManager.ShowFreighterCargoSelection($"Select cargo for freighter to {_planets[targetPlanet].Name} (Capacity: {capacity})", maxFood, maxMat, capacity, (foodAmount, matAmount) =>
            {
                ShowResult(LaunchFreighter(ship, targetPlanet, foodAmount, matAmount, turn, energyCost, turnsNeeded));
            });
        }

        public LaunchResult LaunchFreighter(Ship ship, int targetPlanet, int foodAmount, int matAmount, int turn, int energyCost, int turnsNeeded)
        {
            var origin = _planets[ship.AssignedPlanet];

            // Deduct resources
            origin.Food -= foodAmount;
            origin.Mat -= matAmount;
            origin.Energy -= energyCost;

            // Setup ship
            ship.BeginTurnAction = turn;
            ship.TargetPlanet = targetPlanet;
            ship.Status = ShipStatus.InTransit;
            ship.FinalTurnAction = turn + turnsNeeded;
            ship.CargoFood = foodAmount;
            ship.CargoMat = matAmount;
            ship.RouteStart = null;

            return LaunchResult.Ok($"Freighter launched to {_planets[targetPlanet].Name} with {foodAmount} Food and {matAmount} Materials.\n" +
                                $"It will arrive in {turnsNeeded} turns.");
        }

        public LaunchResult LaunchTerraformerShip(Ship ship, int targetPlanet, int turn, int energyCost, int turnsNeeded)
        {
            var origin = _planets[ship.AssignedPlanet];

            // Setup ship
            ship.BeginTurnAction = turn;
            ship.TargetPlanet = targetPlanet;
            ship.Status = ShipStatus.InTransit;
            ship.FinalTurnAction = turn + turnsNeeded;
            origin.Energy -= energyCost;
            ship.RouteStart = null;
            return LaunchResult.Ok($"Terraformer launched to {_planets[targetPlanet].Name}.\n" +
                                   $"It will arrive in {turnsNeeded} turns.");
        }

        public void ShowColonyLaunchMenu(Ship ship, int turn)
        {
            var origin = _planets[ship.AssignedPlanet];

            if (!CanPrepareColonyShip(ship, out string reason))
            {
                _messageManager.Show(reason, MessageType.Info, null, "WARNING", true);
                return;
            }

            var planetData = new List<(int PlanetIndex, string Name, float Distance, int TurnsNeeded, int EnergyNeeded, bool CanLaunch, string OptionString)>();

            for (int i = 0; i < _planets.Length; i++)
            {
                if (i != ship.AssignedPlanet && _planets[i].StatusFor(EmpireId) == PlanetStatus.Explored)
                {
                    float distance = Vector2.Distance(
                        new Vector2(origin.XPos, origin.YPos),
                        new Vector2(_planets[i].XPos, _planets[i].YPos)
                    );

                    int turnsNeeded = (int)Math.Ceiling(distance / GameData.ShipTypesByType[ship.TypeIndex].Speed);
                    turnsNeeded = Math.Max(1, turnsNeeded);
                    int energyNeeded = turnsNeeded * GameData.ShipTypesByType[ship.TypeIndex].EnergyperTurn;

                    bool canLaunch = CanLaunchColonyShip(ship, i, energyNeeded, out _);

                    string optionString =
                        $"{_planets[i].Name} ({distance:0} units) Turns: {turnsNeeded} " +
                        $"Energy: {energyNeeded} Pop: {Constants.COLONY_POPULATION_COST} " +
                        $"Food: {Constants.COLONY_FOOD_CARGO} Mat: {Constants.COLONY_MATERIAL_CARGO}";

                    planetData.Add((i, _planets[i].Name, distance, turnsNeeded, energyNeeded, canLaunch, optionString));
                }
            }

            if (planetData.Count == 0)
            {
                _messageManager.Show("No explored planets are available for colonization.", MessageType.Info, null, "WARNING");
                return;
            }

            if (!planetData.Any(data => data.CanLaunch))
            {
                _messageManager.Show("No planet can receive this colony ship right now (not enough energy, or another colony ship is already on its way).", MessageType.Info, null, "WARNING");
                return;
            }

            planetData.Sort((a, b) => a.Distance.CompareTo(b.Distance));

            var optionStrings = planetData.Select(data => data.OptionString).ToList();

            _messageManager.ShowSelection("Choose planet to colonize", optionStrings, selectedIndex =>
            {
                if (selectedIndex >= 0)
                {
                    var selected = planetData[selectedIndex];
                    ShowResult(LaunchColonyShip(ship, selected.PlanetIndex, turn, selected.EnergyNeeded, selected.TurnsNeeded));
                }
            }, planetData.Select(data => data.CanLaunch).ToList());
        }

        public LaunchResult LaunchColonyShip(Ship ship, int targetPlanet, int turn, int energyCost, int turnsNeeded)
        {
            var origin = _planets[ship.AssignedPlanet];

            if (!CanLaunchColonyShip(ship, targetPlanet, energyCost, out string reason))
            {
                return LaunchResult.Fail(reason);
            }

            origin.Population -= Constants.COLONY_POPULATION_COST;
            origin.Food -= Constants.COLONY_FOOD_CARGO;
            origin.Mat -= Constants.COLONY_MATERIAL_CARGO;
            origin.Energy -= energyCost;

            ship.BeginTurnAction = turn;
            ship.TargetPlanet = targetPlanet;
            ship.Status = ShipStatus.InTransit;
            ship.FinalTurnAction = turn + Math.Max(1, turnsNeeded);
            ship.RouteStart = null;

            return LaunchResult.Ok(
                $"Colony ship launched to {_planets[targetPlanet].Name}.\n" +
                $"It carries {Constants.COLONY_POPULATION_COST} colonists, {Constants.COLONY_FOOD_CARGO} food, " +
                $"{Constants.COLONY_MATERIAL_CARGO} materials and will arrive in {turnsNeeded} turns.");
        }

        private bool CanLaunchColonyShip(Ship ship, int targetPlanet, int energyCost, out string reason)
        {
            reason = "";

            if (targetPlanet < 0 || targetPlanet >= _planets.Length)
            {
                reason = "Invalid colony destination.";
                return false;
            }

            if (!CanPrepareColonyShip(ship, out reason))
                return false;

            if (_planets[targetPlanet].StatusFor(EmpireId) != PlanetStatus.Explored || _planets[targetPlanet].IsColonyOfOther(EmpireId))
            {
                reason = "Only explored, unowned planets can be colonized.";
                return false;
            }

            if (_ships.Any(s => s != ship && s.TypeIndex == ShipTypeEnum.ColonyShip &&
                                s.Status == ShipStatus.InTransit && s.TargetPlanet == targetPlanet))
            {
                reason = "Another colony ship is already heading to this planet.";
                return false;
            }

            var origin = _planets[ship.AssignedPlanet];

            if (origin.Energy < energyCost)
            {
                reason = "Not enough energy to launch!";
                return false;
            }

            return true;
        }

        private bool CanPrepareColonyShip(Ship ship, out string reason)
        {
            reason = "";

            if (ship.Status != ShipStatus.Docked)
            {
                reason = "The colony ship must be docked before launch.";
                return false;
            }

            var origin = _planets[ship.AssignedPlanet];
            int freePopulation = Functions.GetPlanetPopulation(origin, PopulationAllocationType.Unassigned);

            if (freePopulation < Constants.COLONY_POPULATION_COST || origin.Food < Constants.COLONY_FOOD_CARGO || origin.Mat < Constants.COLONY_MATERIAL_CARGO)
            {
                var populationStatus = freePopulation < Constants.COLONY_POPULATION_COST ? "Insufficient" : "Sufficient";
                var foodStatus = origin.Food < Constants.COLONY_FOOD_CARGO ? "Insufficient" : "Sufficient";
                var materialsStatus = origin.Mat < Constants.COLONY_MATERIAL_CARGO ? "Insufficient" : "Sufficient";

                reason = $"Not enough resources.\nColonization requires {Constants.COLONY_POPULATION_COST} unassigned colonists ({populationStatus}),\n{Constants.COLONY_FOOD_CARGO} food ({foodStatus}), and {Constants.COLONY_MATERIAL_CARGO} materials ({materialsStatus}).";
                if (freePopulation < Constants.COLONY_POPULATION_COST)
                    reason += "\nDismiss specialists or stop production in a region.";
                return false;
            }

            return true;
        }

        public LaunchResult LaunchProbeShip(Ship ship, LaunchData data, List<int> loadUnits = null)
        {
            // One-way trip: the probe is lost on arrival, so only the way there is paid
            int travelTurns = Math.Max(1, data.TurnsNeeded);
            int travelEnergy = Math.Max(0, data.EnergyNeeded);

            // Check energy on origin planet (deduct from AssignedPlanet)
            if (_planets[ship.AssignedPlanet].Energy < travelEnergy)
            {
                return LaunchResult.Fail("Not enough energy to launch!");
            }

            _planets[ship.AssignedPlanet].Energy -= travelEnergy;

            ship.BeginTurnAction = data.Turn;
            ship.TargetPlanet = data.TargetPlanet;
            ship.Status = ShipStatus.InTransit;
            ship.FinalTurnAction = data.Turn + travelTurns;

            if (_planets[ship.TargetPlanet].StatusFor(EmpireId) == PlanetStatus.Unexplored)
            {
                _planets[ship.TargetPlanet].SetStatus(EmpireId, PlanetStatus.ProbeEnRoute);
            }
            ship.RouteStart = null;
            return LaunchResult.Ok($"Probe launched to {_planets[ship.TargetPlanet].Name}.\nIt will arrive there at turn {ship.FinalTurnAction} and will be lost after surveying it.");
        }

        public void HandleShipClicked(Ship ship, List<TurnAction> turnActions, Planet[] planets, MessageManager messageManager)
        {
            if (ship.Status == ShipStatus.Docked)
            {
                switch (ship.TypeIndex)
                {
                    case ShipTypeEnum.Probe:
                        ShowProbeLaunchMenu(ship, runtime.Turn);
                        break;
                    case ShipTypeEnum.ColonyShip:
                        ShowColonyLaunchMenu(ship, runtime.Turn);
                        break;
                    case ShipTypeEnum.Freighter:
                        ShowFreighterLaunchMenu(ship, runtime.Turn);
                        break;
                    case ShipTypeEnum.Terraformer:
                        ShowTerraformerLaunchMenu(ship, runtime.Turn);
                        break;
                }
            }
            else if (ship.Status == ShipStatus.InTransit)
            {
                string heading = ship.TargetPlanet == ship.AssignedPlanet && ship.RouteStart != null ? "returning" : "travelling";
                messageManager.Show($"Your {ship.Name} is {heading} to {planets[ship.TargetPlanet].Name}", MessageType.Info, null, "INFO");
            }
            else if (ship.Status == ShipStatus.UnderConstruction)
            {
                var ta = turnActions.FirstOrDefault(t => t.ID == ship.ID);
                string when = ta != null ? $"They will be available at turn {ta.TurnFinal}" : "It will be available soon";
                messageManager.Show($"Your {ship.Name} is being built. {when}", MessageType.Info, null, "INFO");
            }
        }
    }
}