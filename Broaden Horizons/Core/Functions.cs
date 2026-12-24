using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    public class Functions
    {
        public static void GenHex(RegionData[] regionDatas)
        {
            float xIni = Constants.SCREEN_WIDTH / 2f;
            float yIni = Constants.SCREEN_HEIGHT / 2f + 50f;
            float[] cosAngles = new float[6];
            float[] sinAngles = new float[6];
            for (int i = 0; i < 6; i++)
            {
                double angle = 2 * Math.PI / 6 * i;
                cosAngles[i] = (float)Math.Cos(angle);
                sinAngles[i] = (float)Math.Sin(angle);
            }

            regionDatas[0].XC = xIni;
            regionDatas[0].YC = yIni;

            for (int n = 1; n <= 6; n++)
            {
                regionDatas[n].XC = xIni + Constants.HEX_SIZE * cosAngles[n - 1];
                regionDatas[n].YC = yIni + Constants.HEX_SIZE * sinAngles[n - 1];
            }

            for (int n = 7, j = 0; n <= 18; n++, j++)
            {
                int t = j % 2;
                int k = j / 2;
                regionDatas[n].XC = xIni + Constants.HEX_SIZE * ((2 - t) * cosAngles[k] + t * cosAngles[(k + 1) % 6]);
                regionDatas[n].YC = yIni + Constants.HEX_SIZE * ((2 - t) * sinAngles[k] + t * sinAngles[(k + 1) % 6]);
            }

            for (int n = 19, j = 0; n <= 36; n++, j++)
            {
                int t = j % 3;
                int k = j / 3;
                regionDatas[n].XC = xIni + Constants.HEX_SIZE * ((3 - t) * cosAngles[k] + t * cosAngles[(k + 1) % 6]);
                regionDatas[n].YC = yIni + Constants.HEX_SIZE * ((3 - t) * sinAngles[k] + t * sinAngles[(k + 1) % 6]);
            }
        }

        public static int GetClickedReg(RegionData[] regionDatas, int mx, int my)
        {
            float minDist = float.MaxValue;
            int closest = -1;
            float threshold = Constants.HEX_SIZE / 2f;
            for (int t = 0; t <= Constants.MAX_PLANET_DIMENS; t++)
            {
                float dx = mx - regionDatas[t].XC;
                float dy = my - regionDatas[t].YC;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                if (dist < minDist)
                {
                    minDist = dist;
                    closest = t;
                }
            }
            if (minDist < threshold) return closest;
            return -1;
        }

        public static string GetSignedValue(int value)
        {
            if (value > 0) return "+" + value.ToString();
            else return value.ToString();
        }

        /// <summary>Lists only the resources that are not zero, e.g. "+2 Materials, -1 Energy".</summary>
        public static string FormatYield(int food, int materials, int science, int energy)
        {
            var parts = new List<string>();
            if (food != 0) parts.Add($"{GetSignedValue(food)} Food");
            if (materials != 0) parts.Add($"{GetSignedValue(materials)} Materials");
            if (science != 0) parts.Add($"{GetSignedValue(science)} Science");
            if (energy != 0) parts.Add($"{GetSignedValue(energy)} Energy");
            return parts.Count > 0 ? string.Join(", ", parts) : "nothing";
        }

        public static int GetTurnsToExplore(int region)
        {
            if (region <= 6) return Constants.TURNS_TO_EXPLORE1;
            else if (region <= 18) return Constants.TURNS_TO_EXPLORE2;
            else return Constants.TURNS_TO_EXPLORE3;
        }

        public static Color GetRandomColor()
        {
            Random Rand = new();
            return new Color(
                Rand.Next(256),
                Rand.Next(256),
                Rand.Next(256)
            );
        }

        private static readonly TemperatureRange UnknownTemperatureRange = new()
        {
            Name = "Unknown",
            MinTemp = int.MinValue,
            MaxTemp = int.MaxValue,
            PopulationModifier = 0f,
            CapacityModifier = 0f,
            TintColor = Color.Gray
        };

        public static TemperatureRange GetTemperatureRangeData(int temperature)
        {
            foreach (var range in GameData.TemperatureRanges)
            {
                if (temperature >= range.MinTemp && temperature <= range.MaxTemp)
                    return range;
            }
            return UnknownTemperatureRange; // default values
        }
        /// <summary>Regions already explored, not counting the city.</summary>
        public static int GetExploredRegionCount(Planet planet)
        {
            int count = 0;
            for (int i = 1; i <= Constants.MAX_PLANET_DIMENS; i++)
            {
                if (planet.Habitat[i] >= 0)
                    count++;
            }
            return count;
        }

        public static int GetMaxPopulation(Planet planet)
        {
            int capacity = Constants.CITY_POPULATION_CAPACITY +
                           Constants.REGION_POPULATION_CAPACITY * GetExploredRegionCount(planet);
            return (int)Math.Round(capacity * GetTemperatureRangeData(planet.Temperature).CapacityModifier);
        }

        /// <summary>
        /// Population growth for one turn from the food surplus. Deficits cause no change here:
        /// people are only lost when the food stock runs out (see <see cref="GetFamineLoss"/>).
        /// </summary>
        public static int CalculatePopulationChange(Planet planet, int deltaFood)
        {
            if (deltaFood <= 0 || planet.Population <= 0) return 0;

            // A planet above its limit does not grow, but it does not lose people either
            int room = GetMaxPopulation(planet) - planet.Population;
            if (room <= 0) return 0;

            float temperatureFactor = GetTemperatureRangeData(planet.Temperature).PopulationModifier;
            int growth = (int)Math.Round(deltaFood * Constants.GROWTH_PER_SURPLUS_FOOD * temperatureFactor, MidpointRounding.AwayFromZero);
            int maxGrowth = Math.Max(1, (int)(planet.Population * Constants.MAX_GROWTH_FRACTION));
            return Math.Min(Math.Clamp(growth, 1, maxGrowth), room);
        }

        /// <summary>Colonists lost when the food stock is below zero.</summary>
        public static int GetFamineLoss(int population, int foodStock) =>
            foodStock < 0 ? Math.Min(population, -foodStock * Constants.FAMINE_LOSS_PER_FOOD) : 0;

        public static string GetPopModifier(Planet planet, int DeltaFood)
        {
            // Expected change next turn, including famine
            int foodAfter = planet.Food + DeltaFood;
            int change = foodAfter < 0
                ? -GetFamineLoss(planet.Population, foodAfter)
                : CalculatePopulationChange(planet, DeltaFood);
            return GetSignedValue(change);
        }

        public static int GetPlanetPopulation(Planet planet, PopulationAllocationType type)
        {
            int count = 0;
            for (int i = 0; i <= Constants.MAX_PLANET_DIMENS; i++)
            {
                if (planet.Habitat[i] >= 0 && planet.HabitatPopulated[i])
                {
                    count += GameData.HabitatTypes[planet.Habitat[i]].PopNeeded;
                }
            }
            count += planet.Specialists.Sum() * Constants.SPECIALIST_POP;
            return type switch
            {
                PopulationAllocationType.Assigned => count,
                PopulationAllocationType.Unassigned => planet.Population - count,
                _ => 0
            };
        }
    }
}
