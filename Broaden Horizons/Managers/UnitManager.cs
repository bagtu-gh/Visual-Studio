using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    public class UnitManager(Planet[] planets, List<TurnAction> worldTurnActions, RuntimeState runtime, List<UnitType> unitTypes)
    {
        public Planet[] _planets => planets;
        private readonly List<UnitType> _unitTypes = unitTypes;
        private readonly IReadOnlyDictionary<UnitTypeEnum, UnitType> _unitTypesByType =
            unitTypes.ToDictionary(unitType => unitType.Type);
        public List<Unit> _units = [];

        // Save/Load Support
        public void SetUnitsAndId(List<Unit> units)
        {
            _units.Clear();
            if (units != null) _units.AddRange(units);
        }

        public Unit GetUnitById(int id)
        {
            return _units.FirstOrDefault(u => u.ID == id);
        }

        public List<Unit> GetUnitsOnPlanet(int planetId)
        {
            return [.. _units.FindAll(u => u.Planet == planetId).OrderBy(u => u.ID)];
        }

        public static List<int> GetAvailableUnitTypes(List<Tech> techs)
        {
            var result = new List<int>();
            for (int i = 0; i < GameData.UnitTypes.Count; i++)
            {
                var ut = GameData.UnitTypes[i];
                if (ut.RequiredTech == -1 || techs[ut.RequiredTech].IsResearched)
                {
                    result.Add(i);
                }
            }
            return result;
        }
        
        public void StartingUnits(int PlanetId)
        {
            // Add a starting explorer to the home planet
            var startingUnit = new Unit
            {
                ID = runtime.AllocateId(),
                Name = _unitTypesByType[UnitTypeEnum.Explorers].Name,
                Type = UnitTypeEnum.Explorers,
                Planet = PlanetId,
                Region = 0,
                Status = UnitStatus.Idle
            };
            _units.Add(startingUnit);
            /*var startingUnit2 = new Unit
            {
                ID = runtime.AllocateId(),
                Name = "Builder",
                Type = UnitTypeEnum.Builders,
                Planet = PlanetId,
                Region = 0,
                Status = UnitStatus.Idle
            };
            _units.Add(startingUnit2);*/
        }

        /// <summary>
        /// Frees the improvement a unit was working in (the occupancy used to stay forever after the unit left,
        /// so the improvement kept giving the unit bonus and could not be occupied again).
        /// </summary>
        public void ReleaseOccupiedRegion(Unit unit)
        {
            if (unit == null || unit.Planet < 0 || unit.Planet >= _planets.Length) return;
            Planet planet = _planets[unit.Planet];
            for (int r = 0; r < planet.OccupiedByUnit.Count; r++)
            {
                if (planet.OccupiedByUnit[r] == unit.ID)
                    planet.OccupiedByUnit[r] = -1;
            }
        }

        /// <summary>
        /// Stops production in a region. The unit working in its improvement, if any, leaves it and becomes idle.
        /// Returns that unit, or null if the region had none.
        /// </summary>
        public Unit UnpopulateRegion(Planet planet, int region)
        {
            planet.HabitatPopulated[region] = false;

            Unit unit = GetUnitById(planet.OccupiedByUnit[region]);
            planet.OccupiedByUnit[region] = -1;
            if (unit != null)
                unit.Status = UnitStatus.Idle;

            return unit;
        }

        private static List<int> GetAvailableDestinations(Unit unit, int planetIndex, Planet planet, int[] neighbors, List<HabitatType> habitatTypes, List<UnitType> unitTypes, List<PlanetImprovement> improvements, List<TurnAction> turnActions)
        {
            var destinations = new List<int>();
            int currentReg = unit.Region;
            UnitTypeEnum unitCode = unit.Type;

            for (int j = 0; j < 6; j++)
            {
                int neigh = neighbors[currentReg * 6 + j];
                if (neigh >= 0 && neigh <= Constants.MAX_PLANET_DIMENS)
                {
                    bool add = false;
                    if (planet.Habitat[neigh] >= 0)
                        add = true;
                    // Unexplored regions only: -99 means "this region does not exist on this planet".
                    if (unitCode == UnitTypeEnum.Explorers && planet.Habitat[neigh] < 0 &&
                        planet.Habitat[neigh] != Constants.NON_EXISTING_HABTITAT)
                        add = true;
                    if (add)
                        destinations.Add(neigh);
                }
            }
            int hab = planet.Habitat[currentReg];
            int imp = planet.Improvements[currentReg];
            bool alreadyBuildingHere = turnActions != null && turnActions.Any(t =>
                t.ActionType == ActionType.Building && t.PlanetCode == planetIndex && t.TargetReg == currentReg);
            if (unitCode == UnitTypeEnum.Builders && hab >= 0 && imp == -1 && !alreadyBuildingHere)
            {
                var available = improvements
                    .Select((pi, idx) => idx)
                    .Where(idx => improvements[idx].AllowedHabitat == habitatTypes[hab].Type)
                    .ToList();

                if (available.Count > 0)
                    destinations.Add(currentReg);
            }
            // Improvements can only be occupied while their region is populated
            if (imp >= 0 && planet.HabitatPopulated[currentReg] && planet.OccupiedByUnit[currentReg] == -1 &&
                habitatTypes[hab].Type == improvements[imp].AllowedHabitat &&
                unitCode == improvements[imp].AllowedUnit)
            {
                destinations.Add(currentReg);
            }
            return destinations;
        }

        public void RecruitUnit(int planetId, int unitTypeIndex, int currentTurn)
        {
            var unitType = _unitTypes[unitTypeIndex];
            RecruitUnit(planetId, unitType, currentTurn);
        }

        public void RecruitUnit(int planetId, UnitTypeEnum unitType, int currentTurn)
        {
            RecruitUnit(planetId, _unitTypesByType[unitType], currentTurn);
        }

        private void RecruitUnit(int planetId, UnitType unitType, int currentTurn)
        {

            _planets[planetId].Food -= unitType.FoodCost;
            _planets[planetId].Mat -= unitType.MatCost;
            _planets[planetId].Population -= unitType.PopCost;

            var unit = new Unit
            {
                ID = runtime.AllocateId(),
                Name = unitType.Name,
                Type = unitType.Type,
                Planet = planetId,
                Region = 0,
                Status = UnitStatus.Busy
            };

            _units.Add(unit);

            worldTurnActions.Add(new TurnAction
            {
                ActionTurn = currentTurn,
                TurnFinal = currentTurn + unitType.RecruitTurns,
                PlanetCode = planetId,
                ID = unit.ID,
                ActionType = ActionType.RecruitingUnit
            });
        }

        public void HandleUnitClicked(
            Unit unit,
            int currentPlanetIndex,
            List<TurnAction> turnActions,
            List<UnitType> unitTypes,
            List<PlanetImprovement> improvements,
            Planet planet,
            int[] neighbors,
            List<HabitatType> habitatTypes,
            ref int selectedUnitID,
            ref List<int> possibleDestinations,
            MessageManager messageManager)
        {
            if (unit.Status == UnitStatus.Busy)
            {
                var ta = turnActions.FirstOrDefault(t => t.PlanetCode == currentPlanetIndex && t.ID == unit.ID);
                if (ta != null)
                {
                    int availableTurn = ta.TurnFinal;
                    string actionDesc = ta.ActionType switch
                    {
                        ActionType.Building => $"building {improvements[ta.ImprovementIndex].Name}",
                        ActionType.RecruitingUnit => "being recruited",
                        ActionType.MovingOrExploring => unit.Type == UnitTypeEnum.Explorers && planet.Habitat[ta.TargetReg] < 0
                            ? "surveying a new region"
                            : "moving to new region",
                        _ => "busy"
                    };

                    messageManager.Show(
                        $"{unit.Name} are {actionDesc}\nThey will be available at turn {availableTurn}",
                        MessageType.Info, null, "INFO");
                }
                else
                {
                    messageManager.Show("Unit busy", MessageType.Info, null, "INFO");
                }
            }
            else // Free unit
            {
                possibleDestinations = GetAvailableDestinations(unit, currentPlanetIndex, planet, neighbors, habitatTypes, unitTypes, improvements, turnActions);

                if (possibleDestinations.Count == 0)
                {
                    messageManager.Show("No potential actions", MessageType.Info, null, "INFO");
                    selectedUnitID = -1;
                }
            }
        }
    }
}