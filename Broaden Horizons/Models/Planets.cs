using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace BroadenHorizons
{
    public class Planet
    {
        public string Name { get; set; }
        public int XPos { get; set; }
        public int YPos { get; set; }
        public int Dimens { get; set; }
        public int Population { get; set; } = 0;
        public int Temperature { get; set; }
        public List<int> Habitat { get; set; } = [.. Enumerable.Repeat(Constants.NON_EXISTING_HABTITAT, 37)];
        public List<bool> HabitatPopulated { get; set; } = [.. Enumerable.Repeat(false, 37)];
        public List<int> Improvements { get; set; } = [.. Enumerable.Repeat(-1, 37)];
        public List<int> OccupiedByUnit { get; set; } = [.. Enumerable.Repeat(-1, 37)];
        public List<string> RegionBonuses { get; set; } = [];
        public List<int> RegionBonusRegions { get; set; } = [.. Enumerable.Repeat(-1, 37)];

        // Ownership and exploration. Status is what the human player sees, so screens read it directly;
        // rules that run for any empire use StatusFor, SetStatus and Colonize.
        public const int NoOwner = -1;
        public const int HumanEmpire = 0;
        public PlanetStatus Status { get; set; } = PlanetStatus.Unexplored;
        public int OwnerId { get; set; } = NoOwner;
        /// <summary>Exploration of the empires other than the human one.</summary>
        public Dictionary<int, PlanetStatus> RivalStatus { get; set; } = [];

        public PlanetStatus StatusFor(int empireId)
        {
            if (empireId == HumanEmpire) return Status;
            if (OwnerId == empireId) return PlanetStatus.Owned;
            return RivalStatus.GetValueOrDefault(empireId, PlanetStatus.Unexplored);
        }

        public void SetStatus(int empireId, PlanetStatus status)
        {
            if (empireId == HumanEmpire) Status = status;
            else RivalStatus[empireId] = status;
        }

        public void Colonize(int empireId)
        {
            OwnerId = empireId;
            SetStatus(empireId, PlanetStatus.Owned);
        }

        /// <summary>What the human player's last probe saw on a rival planet.</summary>
        public PlanetIntel Intel { get; set; }

        /// <summary>True when the planet is the colony of a different empire.</summary>
        public bool IsColonyOfOther(int empireId) => OwnerId != NoOwner && OwnerId != empireId;
        /// <summary>Specialists per resource, indexed by <see cref="ResourceType"/>.</summary>
        public int[] Specialists { get; set; } = new int[4];
        public int Food { get; set; } = 0;
        public int Mat { get; set; } = 0;
        public int Energy { get; set; } = 0;
        public TextureId TextureId { get; set; } = Constants.DEFAULT_PLANET_TEXTURE;
        public Color TintColor { get; set; }
    }

    public sealed class PlanetIntel
    {
        public int Turn { get; set; }
        public int Dimens { get; set; }
        public int Temperature { get; set; }
        public int Population { get; set; }
        public int Bonuses { get; set; }

        public static PlanetIntel Of(Planet planet, int turn) => new()
        {
            Turn = turn,
            Dimens = planet.Dimens,
            Temperature = planet.Temperature,
            Population = planet.Population,
            Bonuses = planet.RegionBonuses.Count
        };
    }

    public class TemperatureRange
    {
        public string Name { get; set; }
        public int MinTemp { get; set; }
        public int MaxTemp { get; set; }
        public float PopulationModifier { get; set; }   // growth factor
        public float CapacityModifier { get; set; }     // population limit factor
        public Color TintColor { get; set; }
    }

    public enum PlanetStatus
    {
        Owned = 0,
        Unexplored = 1,
        Explored = 2,
        ProbeEnRoute = 3
    }

    public class HabitatType
    {
        public string Name { get; set; }
        public HabitatTypeEnum Type { get; set; }
        public int FoodProd { get; set; }
        public int MatProd { get; set; }
        public int SciProd { get; set; }
        public int EnergyProd { get; set; }
        public int PopNeeded { get; set; }
        public int FirstProb { get; set; }
        public int SecProb { get; set; }
        public int ThirdProb { get; set; }
        public TextureId TextureId { get; set; }
    }

    public enum HabitatTypeEnum
    {
        City = 0,
        Forest = 1,
        Ocean = 2,
        Mountains = 3,
        Prairie = 4,
        Valley = 5,
        Desert = 6,
        Ruins = 7,
        Volcano = 8,
        Arctic = 9
    }

    public class PlanetImprovement
    {
        public string Name { get; set; }
        public int FoodProd { get; set; }
        public int MatProd { get; set; }
        public int SciProd { get; set; }
        public int EnergyProd { get; set; }
        public HabitatTypeEnum AllowedHabitat { get; set; }
        public UnitTypeEnum AllowedUnit { get; set; }
        public TextureId TextureId { get; set; }
        public int TurnsToBuild { get; set; }
        public int MatCost { get; set; }
        public int RequiredTech { get; set; } = -1;
    }

    /// <summary>One explanatory line of a production breakdown, tagged with the resource it belongs to.</summary>
    public class BreakdownLine
    {
        public ResourceType Resource { get; init; }
        public string Text { get; init; }
    }

    public class ProductionBreakdown
    {
        public int Food;
        public int Materials;
        public int Science;
        public int Energy;
        public List<BreakdownLine> Lines = [];

        public void AddLine(ResourceType resource, string text)
        {
            Lines.Add(new BreakdownLine { Resource = resource, Text = text });
        }
    }

    public enum ResourceType
    {
        Food,
        Materials,
        Science,
        Energy
    }
}