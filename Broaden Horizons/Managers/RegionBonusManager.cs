using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BroadenHorizons
{
    public class RegionBonus
    {
        public string Name { get; set; }
        public List<HabitatTypeEnum> AllowedHabitats { get; set; } = new List<HabitatTypeEnum>();
        public ResourceType BonusType { get; set; }
        public int BaseBonus { get; set; }
        public int RarityWeight { get; set; } // Lower = rarer
        public TextureId TextureId { get; set; }
    }

    public class RegionBonusManager
    {
        private readonly Random _rand;
        private readonly IReadOnlyList<RegionBonus> _regionBonusTypes;
        private List<HabitatType> _HabitatTypes;

        public IReadOnlyList<RegionBonus> RegionBonusTypes => _regionBonusTypes;

        public RegionBonusManager(Random rand, List<HabitatType> HabitatTypes)
        {
            _rand = rand;
            _regionBonusTypes = GameData.RegionBonusTypes;
            _HabitatTypes = HabitatTypes ?? new List<HabitatType>();
        }

        public void UpdateHabitats(List<HabitatType> HabitatTypes)
        {
            _HabitatTypes = HabitatTypes ?? new List<HabitatType>();
        }

        public void AssignRegionBonusesToPlanet(Planet planet, bool isStartingPlanet = false)
        {
            // Calculate max bonuses based on planet size
            int maxBonuses = Math.Max(1, planet.Dimens / Constants.REGION_BONUS_MAX_PER_PLANET);

            // For starting planet, ensure minimum bonuses
            int minBonuses = isStartingPlanet ? Constants.STARTING_PLANET_MIN_REGION_BONUSES : Constants.MIN_REGION_BONUSES;
            // Bigger planets also guarantee more bonuses
            minBonuses = Math.Max(minBonuses, planet.Dimens / Constants.REGION_BONUS_MIN_PER_PLANET);
            int targetBonuses = _rand.Next(minBonuses, Math.Max(minBonuses, maxBonuses) + 1);

            // Get all valid habitat regions
            List<int> validRegions = new List<int>();
            for (int r = 1; r <= Constants.MAX_PLANET_DIMENS; r++)
            {
                if (planet.Habitat[r] != Constants.NON_EXISTING_HABTITAT && planet.RegionBonusRegions[r] == -1)
                {
                    validRegions.Add(r);
                }
            }

            if (validRegions.Count == 0) return;

            List<int> selectedBonusIndices = new List<int>();
            HashSet<string> usedBonusNames = new HashSet<string>(); // Prevent duplicates

            for (int i = 0; i < targetBonuses && validRegions.Count > 0; i++)
            {
                // Only consider unused bonuses that fit at least one free region. (Before, a bonus could be
                // rolled that had no matching region, wasting the roll, and the weights ignored used bonuses.)
                List<int> candidates = new List<int>();
                for (int b = 0; b < _regionBonusTypes.Count; b++)
                {
                    RegionBonus bonus = _regionBonusTypes[b];
                    if (usedBonusNames.Contains(bonus.Name)) continue;
                    if (validRegions.Any(r => bonus.AllowedHabitats.Contains(_HabitatTypes[Math.Abs(planet.Habitat[r])].Type)))
                        candidates.Add(b);
                }

                if (candidates.Count == 0) break;

                int totalWeight = Math.Max(1, candidates.Sum(b => _regionBonusTypes[b].RarityWeight));
                int randomValue = _rand.Next(1, totalWeight + 1);
                int cumulativeWeight = 0;
                int selectedBonusIndex = candidates[candidates.Count - 1];
                foreach (int b in candidates)
                {
                    cumulativeWeight += _regionBonusTypes[b].RarityWeight;
                    if (randomValue <= cumulativeWeight)
                    {
                        selectedBonusIndex = b;
                        break;
                    }
                }

                var selectedBonus = _regionBonusTypes[selectedBonusIndex];
                usedBonusNames.Add(selectedBonus.Name);

                // Pick a random matching region (instead of always the lowest-numbered one)
                List<int> matching = validRegions
                    .Where(r => selectedBonus.AllowedHabitats.Contains(_HabitatTypes[Math.Abs(planet.Habitat[r])].Type))
                    .ToList();
                int region = matching[_rand.Next(matching.Count)];

                planet.RegionBonusRegions[region] = selectedBonusIndex;
                planet.RegionBonuses.Add(selectedBonus.Name);
                selectedBonusIndices.Add(selectedBonusIndex);
                validRegions.Remove(region);

                string habitatName = _HabitatTypes[Math.Abs(planet.Habitat[region])].Name;
                System.Diagnostics.Debug.WriteLine(
                    $"Placed {selectedBonus.Name} in region ID {region} ({habitatName}) on {planet.Name}");
            }
            System.Diagnostics.Debug.WriteLine($"Assigned {selectedBonusIndices.Count} bonuses to {planet.Name} (Target: {targetBonuses}, Max: {maxBonuses})");
        }

        public void CalculateRegionBonuses(Planet planet, ref ProductionBreakdown result)
        {
            for (int t = 0; t <= Constants.MAX_PLANET_DIMENS; t++)
            {
                int bonusIndex = planet.RegionBonusRegions[t];
                if (bonusIndex >= 0 && planet.Habitat[t] >= 0 && planet.HabitatPopulated[t]) // Only count explored bonuses and populated habitats
                {
                    var bonus = _regionBonusTypes[bonusIndex];
                    switch (bonus.BonusType)
                    {
                        case ResourceType.Food:
                            result.Food += bonus.BaseBonus;
                            break;
                        case ResourceType.Materials:
                            result.Materials += bonus.BaseBonus;
                            break;
                        case ResourceType.Science:
                            result.Science += bonus.BaseBonus;
                            break;
                        case ResourceType.Energy:
                            result.Energy += bonus.BaseBonus;
                            break;
                    }
                    result.AddLine(bonus.BonusType, $"{bonus.Name} (Region {t}): +{bonus.BaseBonus} {bonus.BonusType}");
                }
            }
        }

        public string GetRegionBonusTooltipInfo(Planet planet, int regionIndex)
        {
            int bonusIndex = planet.RegionBonusRegions[regionIndex];

            if (bonusIndex >= 0)
            {
                var bonus = _regionBonusTypes[bonusIndex];
                return $"Bonus: {bonus.Name}\nYield: +{bonus.BaseBonus} {bonus.BonusType}";
            }

            return "";
        }

        public void DrawRegionBonus(Planet planet, int regionIndex, Vector2 hexCenter, SpriteBatch spriteBatch, Dictionary<TextureId, Texture2D> textures)
        {
            int bonusIndex = planet.RegionBonusRegions[regionIndex];
            if (bonusIndex >= 0)
            {
                var bonus = _regionBonusTypes[bonusIndex];
                if (textures.TryGetValue(bonus.TextureId, out Texture2D bonusTexture))
                {
                    int size = Constants.HEX_BONUS_SIZE;
                    var area = new Rectangle((int)(hexCenter.X - size / 2f), (int)(hexCenter.Y + Constants.HEX_BONUS_Y - size / 2f), size, size);
                    spriteBatch.Draw(bonusTexture, area, Color.White);
                }
            }
        }
    }
}
