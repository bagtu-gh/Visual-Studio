using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    /// <summary>Texts that explain what each unit and ship does, built from the game data.</summary>
    public static class UnitInfo
    {
        public static string Describe(UnitType unit)
        {
            var lines = new List<string> { unit.Name.ToUpper() };

            if (unit.Type == UnitTypeEnum.Explorers)
                lines.Add("Surveys unexplored regions.");
            else if (unit.Type == UnitTypeEnum.Builders)
                lines.Add("Builds improvements in the region where it stands.");
            else
            {
                lines.Add($"In an improvement adds {Functions.FormatYield(unit.ExtraFoodProd, unit.ExtraMatProd, unit.ExtraSciProd, unit.ExtraEnergyProd)}.");
                lines.Add("It can work in:");
                lines.AddRange(GameData.PlanetImprovements
                    .Where(i => i.AllowedUnit == unit.Type)
                    .Select(i => $"  {i.Name} ({i.AllowedHabitat}): {Functions.FormatYield(i.FoodProd, i.MatProd, i.SciProd, i.EnergyProd)}"));
            }

            lines.Add($"Cost: {unit.FoodCost} Food, {unit.MatCost} Materials, {unit.PopCost} population");
            lines.Add($"Ready in {unit.RecruitTurns} turns. Upkeep: {unit.FoodMaint} Food, {unit.MatMaint} Materials per turn");
            return string.Join("\n", lines);
        }

        public static string Describe(ShipType ship)
        {
            string purpose = ship.Type switch
            {
                ShipTypeEnum.Probe => "Flies to an unexplored planet, reveals it and is lost.",
                ShipTypeEnum.ColonyShip => $"Founds a colony on an explored planet.\nNeeds {Constants.COLONY_POPULATION_COST} free colonists, {Constants.COLONY_FOOD_CARGO} Food and {Constants.COLONY_MATERIAL_CARGO} Materials to launch.",
                ShipTypeEnum.Freighter => $"Carries up to {ship.Capacity} Food and Materials between your planets.",
                ShipTypeEnum.Terraformer => "While docked, moves the planet temperature towards temperate.",
                _ => ""
            };

            return $"{ship.Name.ToUpper()}\n{purpose}\n" +
                   $"Cost: {ship.MatCost} Materials. Ready in {ship.TurnsToBuild} turns\n" +
                   $"Speed {ship.Speed}, {ship.EnergyperTurn} Energy per travel turn, upkeep {ship.MaintCost} Materials";
        }
    }
}
