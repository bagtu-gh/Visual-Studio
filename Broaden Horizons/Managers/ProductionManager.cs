using System;
using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    public class ProductionManager
    {
        private Planet[] _planets;
        private List<HabitatType> _habitatTypes;
        private IReadOnlyDictionary<UnitTypeEnum, UnitType> _unitTypesByType;
        private List<PlanetImprovement> _planetImprovements;
        private RegionBonusManager _regionBonusManager;
        private UnitManager _unitManager;
        private ShipManager _shipManager;
        private List<Tech> _techs;

        public ProductionManager(
            Planet[] planets,
            List<HabitatType> habitatTypes,
            List<UnitType> unitTypes,
            List<PlanetImprovement> planetImprovements,
            RegionBonusManager regionBonusManager,
            UnitManager unitManager,
            ShipManager shipManager,
            List<Tech> techs)
        {
            _planets = planets;
            _habitatTypes = habitatTypes;
            _unitTypesByType = unitTypes.ToDictionary(unitType => unitType.Type);
            _planetImprovements = planetImprovements;
            _regionBonusManager = regionBonusManager;
            _unitManager = unitManager;
            _shipManager = shipManager;
            _techs = techs;
        }

        // Optional cache that is only enabled while a frame is being drawn (nothing mutates the game then).
        private Dictionary<int, ProductionBreakdown> _frameCache;

        public void BeginFrameCache() => _frameCache = new Dictionary<int, ProductionBreakdown>();

        public void EndFrameCache() => _frameCache = null;

        /// <summary>
        /// Calculates total production for a planet, including maintenance costs.
        /// Callers must treat the returned object as read-only while the frame cache is active.
        /// </summary>
        public ProductionBreakdown CalculateProduction(int planetIndex)
        {
            if (_frameCache != null && _frameCache.TryGetValue(planetIndex, out ProductionBreakdown cached))
                return cached;

            ProductionBreakdown computed = ComputeProduction(planetIndex);
            if (_frameCache != null)
                _frameCache[planetIndex] = computed;
            return computed;
        }

        private ProductionBreakdown ComputeProduction(int planetIndex)
        {
            var result = AggregatePlanetProduction(planetIndex);

            int populationFoodConsumption = CalculatePopulationFoodConsumption(planetIndex);
            if (populationFoodConsumption > 0)
            {
                result.Food -= populationFoodConsumption;
                result.AddLine(ResourceType.Food,
                    $"Population Consumption ({_planets[planetIndex].Population} Pop): -{populationFoodConsumption} Food");
            }

            // Unit maintenance: every unit consumes it, whatever its status or region
            foreach (var unit in _unitManager.GetUnitsOnPlanet(planetIndex))
            {
                int foodMaint = _unitTypesByType[unit.Type].FoodMaint;
                int matMaint = _unitTypesByType[unit.Type].MatMaint;

                result.Food -= foodMaint;
                result.Materials -= matMaint;

                if (foodMaint != 0) result.AddLine(ResourceType.Food, $"{unit.Name} Maintenance: -{foodMaint} Food");
                if (matMaint != 0) result.AddLine(ResourceType.Materials, $"{unit.Name} Maintenance: -{matMaint} Materials");
            }

            // Ship maintenance: maintenance is applied to the planet the ship is assigned to
            foreach (var ship in _shipManager.GetShipsOnPlanet(planetIndex))
            {
                if (ship.Status == ShipStatus.UnderConstruction) continue; // skip maintenance for ships that are still being built
                var st = GameData.ShipTypesByType[ship.TypeIndex];
                int maint = st.MaintCost;
                if (maint != 0)
                {
                    result.Materials -= maint;
                    string shipLabel = !string.IsNullOrEmpty(ship.Name) ? ship.Name : st.Name;
                    result.AddLine(ResourceType.Materials, $"{shipLabel} Maintenance: -{maint} Materials");
                }
            }

            return result;
        }

        public int CalculatePopulationFoodConsumption(int planetIndex)
        {
            int population = Math.Max(0, _planets[planetIndex].Population);
            if (population == 0) return 0;

            return (int)Math.Ceiling(population / (double)Constants.POPULATION_FOOD_CONSUMPTION);
        }

        /// <summary>
        /// Aggregates production from habitats and improvements for a planet.
        /// </summary>
        private ProductionBreakdown AggregatePlanetProduction(int planetIndex)
        {
            var result = new ProductionBreakdown();

            // Regions and improvements
            for (int t = 0; t <= Constants.MAX_PLANET_DIMENS; t++)
            {
                int habIndex = _planets[planetIndex].Habitat[t];

                if (habIndex < 0 || !_planets[planetIndex].HabitatPopulated[t])
                    continue;

                // Base habitat production
                int hab = Math.Abs(habIndex);
                var habitat = _habitatTypes[hab];
                int baseFood = habitat.FoodProd;
                int baseMat = habitat.MatProd;
                int baseSci = habitat.SciProd;
                int baseEng = habitat.EnergyProd;

                int modFood = 0;
                int modMat = 0;
                int modSci = 0;
                int modEng = 0;

                // Tech bonuses that apply to habitats
                foreach (var tech in _techs)
                {
                    if (!tech.IsResearched) continue;

                    foreach (var bonus in tech.BonusUnlocks)
                    {
                        if (bonus.Habitat == habitat.Type)
                        {
                            modFood += bonus.FoodProd;
                            modMat += bonus.MatProd;
                            modSci += bonus.SciProd;
                            modEng += bonus.EnergyProd;
                        }
                    }
                }

                // Improvements and occupied units on top of habitats
                int impIndex = _planets[planetIndex].Improvements[t];
                if (impIndex >= 0 && _planets[planetIndex].HabitatPopulated[t])
                {
                    var improvement = _planetImprovements[impIndex];
                    modFood += improvement.FoodProd;
                    modMat += improvement.MatProd;
                    modSci += improvement.SciProd;
                    modEng += improvement.EnergyProd;

                    int occupiedUnitId = _planets[planetIndex].OccupiedByUnit[t];
                    if (occupiedUnitId >= 0)
                    {
                        var occupiedUnit = _unitManager.GetUnitById(occupiedUnitId);
                        if (occupiedUnit != null)
                        {
                            UnitType unitType = _unitTypesByType[occupiedUnit.Type];
                            modFood += unitType.ExtraFoodProd;
                            modMat += unitType.ExtraMatProd;
                            modSci += unitType.ExtraSciProd;
                            modEng += unitType.ExtraEnergyProd;
                        }
                    }
                }

                result.Food += baseFood + modFood;
                result.Materials += baseMat + modMat;
                result.Science += baseSci + modSci;
                result.Energy += baseEng + modEng;

                var baseFoodLine = FormatResourceLine(ResourceType.Food, habitat.Name, t, baseFood, modFood);
                if (baseFoodLine != null) result.AddLine(ResourceType.Food, baseFoodLine);

                var baseMatLine = FormatResourceLine(ResourceType.Materials, habitat.Name, t, baseMat, modMat);
                if (baseMatLine != null) result.AddLine(ResourceType.Materials, baseMatLine);

                var baseSciLine = FormatResourceLine(ResourceType.Science, habitat.Name, t, baseSci, modSci);
                if (baseSciLine != null) result.AddLine(ResourceType.Science, baseSciLine);

                var baseEngLine = FormatResourceLine(ResourceType.Energy, habitat.Name, t, baseEng, modEng);
                if (baseEngLine != null) result.AddLine(ResourceType.Energy, baseEngLine);
            }

            // Specialists: +1 per turn each
            int[] specialists = _planets[planetIndex].Specialists;
            result.Food += specialists[(int)ResourceType.Food];
            result.Materials += specialists[(int)ResourceType.Materials];
            result.Science += specialists[(int)ResourceType.Science];
            result.Energy += specialists[(int)ResourceType.Energy];
            foreach (ResourceType resource in Enum.GetValues<ResourceType>())
            {
                int count = specialists[(int)resource];
                if (count > 0) result.AddLine(resource, $"Specialists: +{count} {resource}");
            }

            // Apply non-maintenance region bonuses that are implemented by RegionBonusManager
            _regionBonusManager.CalculateRegionBonuses(_planets[planetIndex], ref result);

            return result;
        }

        // Helper function to format the resource line
        private static string FormatResourceLine(ResourceType resourceName, string habitatName, int region, int baseAmount, int modAmount)
        {
            if (baseAmount == 0 && modAmount == 0)
                return null;

            string baseStr = Functions.GetSignedValue(baseAmount);
            string modStr = Functions.GetSignedValue(modAmount);

            if (baseAmount != 0 && modAmount != 0)
                return $"{habitatName} (Region {region}): {baseStr} ({modStr}) {resourceName}";
            else if (baseAmount != 0)
                return $"{habitatName} (Region {region}): {baseStr} {resourceName}";
            else // only modAmount != 0
                return $"{habitatName} (Region {region}): {modStr} {resourceName}";
        }

        public int CalculateProduction(int planetIndex, ResourceType resourceType)
        {
            if (planetIndex == -1)
            {
                int total = 0;
                for (int i = 0; i < _planets.Length; i++)
                {
                    if (_planets[i] != null && _planets[i].Status == PlanetStatus.Owned)
                        total += GetResourceAmount(CalculateProduction(i), resourceType);
                }
                return total;
            }

            return GetResourceAmount(CalculateProduction(planetIndex), resourceType);
        }

        private static int GetResourceAmount(ProductionBreakdown production, ResourceType resourceType)
        {
            return resourceType switch
            {
                ResourceType.Food => production.Food,
                ResourceType.Materials => production.Materials,
                ResourceType.Science => production.Science,
                ResourceType.Energy => production.Energy,
                _ => 0
            };
        }

        /// <summary>
        /// Gets a tooltip showing production breakdown for a specific resource type.
        /// </summary>
        public string GetProductionTooltip(int planetIndex, ResourceType productionType)
        {
            var production = CalculateProduction(planetIndex);
            int total = GetResourceAmount(production, productionType);
            var relevantLines = production.Lines
                .Where(line => line.Resource == productionType)
                .Select(line => line.Text)
                .ToList();
            relevantLines.Add($"Total {productionType} per Turn: {Functions.GetSignedValue(total)}");
            return $"{productionType}:\n" + string.Join("\n", relevantLines);
        }

        /// <summary>
        /// Gets a tooltip showing region production and improvements.
        /// </summary>
        public string GetRegTooltip(int planetIndex, int regIndex)
        {
            List<string> tooltipLines = new List<string>();
            int hab = Math.Abs(_planets[planetIndex].Habitat[regIndex]);
            var habitat = _habitatTypes[hab];
            tooltipLines.Add($"Region {regIndex}: {habitat.Name}");
            tooltipLines.Add($"Base Production:");
            tooltipLines.Add($" Food: {Functions.GetSignedValue(habitat.FoodProd)}");
            tooltipLines.Add($" Materials: {Functions.GetSignedValue(habitat.MatProd)}");
            tooltipLines.Add($" Science: {Functions.GetSignedValue(habitat.SciProd)}");
            tooltipLines.Add($" Energy: {Functions.GetSignedValue(habitat.EnergyProd)}");

            // Tech bonuses that apply to habitats
            foreach (var tech in _techs)
            {
                if (!tech.IsResearched) continue;

                foreach (var bonus in tech.BonusUnlocks)
                {
                    if (bonus.Habitat == habitat.Type)
                    {
                        if (bonus.FoodProd != 0)
                            tooltipLines.Add($"  Tech Bonus Food: {Functions.GetSignedValue(bonus.FoodProd)}");
                        if (bonus.MatProd != 0)
                            tooltipLines.Add($"  Tech Bonus Materials: {Functions.GetSignedValue(bonus.MatProd)}");
                        if (bonus.SciProd != 0)
                            tooltipLines.Add($"  Tech Bonus Science: {Functions.GetSignedValue(bonus.SciProd)}");
                        if (bonus.EnergyProd != 0)
                            tooltipLines.Add($"  Tech Bonus Energy: {Functions.GetSignedValue(bonus.EnergyProd)}");
                    }
                }
            }

            if (_planets[planetIndex].HabitatPopulated[regIndex])
            {
                tooltipLines.Add($"Population: {GameData.HabitatTypes[_planets[planetIndex].Habitat[regIndex]].PopNeeded}");
            }
            else
            {
                tooltipLines.Add("Population: Unpopulated");
            }

            // Add region bonus info
            string regionBonusInfo = _regionBonusManager.GetRegionBonusTooltipInfo(_planets[planetIndex], regIndex);
            if (!string.IsNullOrEmpty(regionBonusInfo))
            {
                var regionBonusLines = regionBonusInfo.Split('\n');
                tooltipLines.AddRange(regionBonusLines);
            }

            int imp = _planets[planetIndex].Improvements[regIndex];
            if (imp >= 0)
            {
                var improvement = _planetImprovements[imp];
                tooltipLines.Add($"Improvement: {improvement.Name}");
                tooltipLines.Add($"  Food: {Functions.GetSignedValue(improvement.FoodProd)}");
                tooltipLines.Add($"  Materials: {Functions.GetSignedValue(improvement.MatProd)}");
                tooltipLines.Add($"  Science: {Functions.GetSignedValue(improvement.SciProd)}");
                tooltipLines.Add($"  Energy: {Functions.GetSignedValue(improvement.EnergyProd)}");
                int occupiedUnitId = _planets[planetIndex].OccupiedByUnit[regIndex];
                if (occupiedUnitId >= 0)
                {
                    var occupiedUnit = _unitManager.GetUnitById(occupiedUnitId);
                    if (occupiedUnit != null)
                    {
                        UnitType unitType = _unitTypesByType[occupiedUnit.Type];
                        tooltipLines.Add($"Occupied by: {unitType.Name}");
                        tooltipLines.Add($"Extra Production:");
                        tooltipLines.Add($"  Food: {Functions.GetSignedValue(unitType.ExtraFoodProd)}");
                        tooltipLines.Add($"  Materials: {Functions.GetSignedValue(unitType.ExtraMatProd)}");
                        tooltipLines.Add($"  Science: {Functions.GetSignedValue(unitType.ExtraSciProd)}");
                        tooltipLines.Add($"  Energy: {Functions.GetSignedValue(unitType.ExtraEnergyProd)}");
                    }
                }
            }
            else
            {
                tooltipLines.Add("No Improvement");
            }

            return string.Join("\n", tooltipLines);
        }

        /// <summary>
        /// Gets a global production tooltip showing all owned planets' production.
        /// </summary>
        public string BuildGlobalProductionTooltip(ResourceType productionType)
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"{productionType} (per Turn):");

            for (int i = 0; i < _planets.Length; i++)
            {
                if (_planets[i] == null || _planets[i].Status != PlanetStatus.Owned) continue;

                int total = productionType switch
                {
                    ResourceType.Food => _planets[i].Food,
                    ResourceType.Materials => _planets[i].Mat,
                    ResourceType.Energy => _planets[i].Energy,
                    _ => 0
                };
                string delta = Functions.GetSignedValue(CalculateProduction(i, productionType));

                if (productionType == ResourceType.Science)
                {
                    sb.AppendLine($"{_planets[i].Name}: {delta}");
                }
                else
                {
                    sb.AppendLine($"{_planets[i].Name}: {total} ({delta})");
                }
            }

            return sb.ToString().TrimEnd();
        }
    }
}
