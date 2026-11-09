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
        private readonly List<RegionBonus> _regionBonusTypes;
        private List<HabitatType> _HabitatTypes;

        public List<RegionBonus> RegionBonusTypes => _regionBonusTypes;

        public RegionBonusManager(Random rand, List<HabitatType> HabitatTypes)
        {
            _rand = rand;
            _regionBonusTypes = new List<RegionBonus>();
            _HabitatTypes = HabitatTypes ?? new List<HabitatType>();
        }

        public void UpdateHabitats(List<HabitatType> HabitatTypes)
        {
            _HabitatTypes = HabitatTypes ?? new List<HabitatType>();
        }

        public void InitializeRegionBonuses()
        {
            _regionBonusTypes.Clear();

            _regionBonusTypes.AddRange(
            [
                // Common bonuses (high probability)
                new RegionBonus { Name = "Mineral Vein", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Mountains, HabitatTypeEnum.Valley }, BonusType = ResourceType.Materials, BaseBonus = 1, RarityWeight = 80, TextureId = TextureId.Resource1 },
                new RegionBonus { Name = "Fertile Soil", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Prairie, HabitatTypeEnum.Valley, HabitatTypeEnum.Forest }, BonusType = ResourceType.Food, BaseBonus = 1, RarityWeight = 75, TextureId = TextureId.Resource2 },
                new RegionBonus { Name = "Crystal Deposits", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Mountains, HabitatTypeEnum.Desert }, BonusType = ResourceType.Science, BaseBonus = 1, RarityWeight = 70, TextureId = TextureId.Resource3 },
                
                // Medium rarity
                new RegionBonus { Name = "Iron Ore", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Mountains, HabitatTypeEnum.Volcano }, BonusType = ResourceType.Materials, BaseBonus = 2, RarityWeight = 50, TextureId = TextureId.Resource4 },
                new RegionBonus { Name = "Ancient Settlement", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Ruins }, BonusType = ResourceType.Science, BaseBonus = 2, RarityWeight = 45, TextureId = TextureId.Resource5 },
                new RegionBonus { Name = "High-Class Timber", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Forest, HabitatTypeEnum.Valley }, BonusType = ResourceType.Materials, BaseBonus = 2, RarityWeight = 60, TextureId = TextureId.Resource6 },
                
                // Rare bonuses (low probability, high bonus)
                new RegionBonus { Name = "Gold Vein", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Mountains, HabitatTypeEnum.Desert }, BonusType = ResourceType.Materials, BaseBonus = 3, RarityWeight = 20, TextureId = TextureId.Resource7 },
                new RegionBonus { Name = "Exotic Flora", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Forest, HabitatTypeEnum.Valley }, BonusType = ResourceType.Food, BaseBonus = 2, RarityWeight = 30, TextureId = TextureId.Resource8 },
                new RegionBonus { Name = "Quantum Crystals", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Arctic, HabitatTypeEnum.Ruins }, BonusType = ResourceType.Science, BaseBonus = 3, RarityWeight = 15, TextureId = TextureId.Resource9 },
                new RegionBonus { Name = "Geothermal Vents", AllowedHabitats = new List<HabitatTypeEnum> { HabitatTypeEnum.Volcano }, BonusType = ResourceType.Energy, BaseBonus = 2, RarityWeight = 25, TextureId = TextureId.Resource10 }
            ]);
        }

        public Texture2D CreateRegionBonusCircleTexture(TextureId regionBonusId, GraphicsDevice graphicsDevice)
        {
            Texture2D texture = new Texture2D(graphicsDevice, 32, 32);
            Color[] data = new Color[32 * 32];

            // Simple colored circle based on region bonus type
            Color color = regionBonusId switch
            {
                TextureId.Resource1 => new Color(184, 115, 51), // Copper (brownish)
                TextureId.Resource2 => Color.Green,              // Fertile Soil
                TextureId.Resource3 => Color.Cyan,               // Crystals
                TextureId.Resource4 => Color.Gray,               // Iron
                TextureId.Resource5 => new Color(255, 140, 0),   // Ancient Ruins (orange)
                TextureId.Resource6 => Color.Brown,              // Rich Timber
                TextureId.Resource7 => Color.Gold,               // Gold
                TextureId.Resource8 => Color.LimeGreen,          // Exotic Flora
                TextureId.Resource9 => Color.Violet,             // Quantum Crystals
                TextureId.Resource10 => Color.Red,                // Geothermal Vents
                TextureId.Resource11 => Color.Magenta,            // Precious Gems
                _ => Color.White
            };

            for (int x = 0; x < 32; x++)
            {
                for (int y = 0; y < 32; y++)
                {
                    float dist = (float)Math.Sqrt((x - 16) * (x - 16) + (y - 16) * (y - 16));
                    data[x + y * 32] = dist < 12 ? color : Color.Transparent;
                }
            }

            texture.SetData(data);
            return texture;
        }

        public void AssignRegionBonusesToPlanet(Planet planet, bool isStartingPlanet = false)
        {
            // Calculate max bonuses based on planet size
            int maxBonuses = Math.Max(1, planet.Dimens / Constants.REGION_BONUS_MAX_PER_PLANET);

            // For starting planet, ensure minimum bonuses
            int minBonuses = isStartingPlanet ? Constants.STARTING_PLANET_MIN_REGION_BONUSES : Constants.MIN_REGION_BONUSES;
            int targetBonuses = Math.Max(minBonuses, _rand.Next(0, maxBonuses + 1));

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

                System.Diagnostics.Debug.WriteLine($"Placed {selectedBonus.Name} in Region {region} on {planet.Name}");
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
                    Vector2 bonusCenter = new Vector2(
                        hexCenter.X,
                        hexCenter.Y - Constants.HEX_SIZE / 3
                    );

                    float bonusScale = Constants.HEX_SIZE / 2.2f / bonusTexture.Width;
                    spriteBatch.Draw(bonusTexture, bonusCenter, null, Color.White, 0f,
                        new Vector2(bonusTexture.Width / 2, bonusTexture.Height / 2),
                        bonusScale, SpriteEffects.None, 0f);
                }
            }
        }
    }
}