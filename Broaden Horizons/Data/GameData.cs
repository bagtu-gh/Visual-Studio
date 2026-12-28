using Microsoft.Xna.Framework;

namespace BroadenHorizons
{
    public static class GameData
    {
        public static readonly List<string> PlanetNames =
        [
            "Ceti Alpha one", "Orionis I", "Alioth", "Fussbar", "Cumo", "Mirak", "Izar", "Arcturus", "Canes Ceti", "Draco",
            "Altair", "Albireo", "Mekbuda", "Sol", "Vega", "Taulus", "Tholia", "Lynch", "Talos", "Gorn",
            "Vendor", "Romulus", "Remus", "Gothos", "Rator", "Memory Alpha", "Time Planet", "Ross", "Anto", "Cygnet",
            "Delta", "Wrigley", "Kzin", "Regula", "Gamma", "Omicron", "Gamma Hydra", "Beta Xela", "Tarsus", "Vela",
            "Rigel", "Organia", "Ka'Hat", "Toman", "Ikaal", "Kandru", "Klamuth", "Kahless", "Graf", "Arkto",
            "Kazh", "Kumar", "Korvus", "Sif", "Kanthu", "Karhammur", "Krell", "Kura", "Orion", "Sirius",
            "Bellatrix", "Saiph", "RomII", "Lacerta", "Praesepe", "Castor", "Fornax", "Mira", "Delphi", "Cleopatra",
            "Lynx Ceti", "Beta Auriga", "Caeladium", "Eranda", "Ceros", "Alycyone", "Procyon", "Innes", "Achernar", "Pyxis",
            "Corvus", "Bernices", "Cassiopeia", "Taurus", "Crete", "Aries Ceti", "Libra", "Bootes", "Arigo", "Caelum",
            "Grus", "Equuleus", "Capricornus", "Phoenix", "Kzoz", "Lyra", "Corona", "Scorpius", "Australis", "Sagitta",
            "Shaddan", "Kameon", "Rappaport", "Chanda", "Chirpsithra", "Sheegupt", "Antilia", "Forel", "Lottl", "Zarop-Opar",
            "Castolia", "Sarol", "Ftokteek", "Kchipreesee", "Hallone", "Kthistlmup", "Packlidia", "Leshy", "Ordadz", "Cylon",
            "Cimtar", "Toltek", "Galaxtia", "Madagon", "Carillon", "Kobol", "Uri", "Ovion", "Camelot", "Tataween",
            "Dagaba", "Cleandria", "Endor", "Kugo", "Holstein", "Jernsey", "Heiffer", "New Bohemia", "Amazonia", "Tesla",
            "Casablanca", "Azores", "Chrome", "Orkney World", "Mills", "Limball", "Bazal", "Bonzi", "Zippi", "Yoggoth", "Krypton"
        ];

        /// <summary>The ideal temperature band terraformers push planets toward.</summary>
        public static TemperatureRange TemperateRange =>
            TemperatureRanges.First(r => r.Name == "Temperate");

        public static readonly List<TemperatureRange> TemperatureRanges =
        [
            new TemperatureRange { Name = "Frigid", MinTemp = -50, MaxTemp = -21, PopulationModifier = 0.3f, CapacityModifier = 0.6f, TintColor = new Color(100, 180, 255) },
            new TemperatureRange { Name = "Cold", MinTemp = -20, MaxTemp = 15, PopulationModifier = 0.6f, CapacityModifier = 0.8f, TintColor = new Color(135, 206, 250) },
            new TemperatureRange { Name = "Temperate", MinTemp = 16, MaxTemp = 40, PopulationModifier = 1.0f, CapacityModifier = 1.0f, TintColor = new Color(144, 238, 144) },
            new TemperatureRange { Name = "Hot", MinTemp = 41, MaxTemp = 65, PopulationModifier = 0.7f, CapacityModifier = 0.8f, TintColor = new Color(255, 165, 0) },
            new TemperatureRange { Name = "Scorching", MinTemp = 66, MaxTemp = 100, PopulationModifier = 0.4f, CapacityModifier = 0.6f, TintColor = new Color(220, 50, 50) }
        ];

        public static readonly int[] NeighborsData =
        [
            1, 2, 3, 4, 5, 6,
            0, 2, 6, 7, 8, 18,
            0, 1, 3, 8, 9, 10,
            0, 2, 4, 10, 11, 12,
            0, 3, 5, 12, 13, 14,
            0, 4, 6, 14, 15, 16,
            0, 1, 5, 16, 17, 18,
            1, 8, 18, 19, 20, 36,
            1, 2, 7, 9, 20, 21,
            2, 8, 10, 21, 22, 23,
            2, 3, 9, 11, 23, 24,
            3, 10, 12, 24, 25, 26,
            3, 4, 11, 13, 26, 27,
            4, 12, 14, 27, 28, 29,
            4, 5, 13, 15, 29, 30,
            5, 14, 16, 30, 31, 32,
            5, 6, 15, 17, 32, 33,
            6, 16, 18, 33, 34, 35,
            1, 6, 7, 17, 35, 36,
            7, 20, 36, -1, -1, -1,
            7, 8, 19, 21, -1, -1,
            8, 9, 20, 22, -1, -1,
            9, 21, 23, -1, -1, -1,
            9, 10, 22, 24, -1, -1,
            10, 11, 23, 25, -1, -1,
            11, 24, 26, -1, -1, -1,
            11, 12, 25, 27, -1, -1,
            12, 13, 26, 28, -1, -1,
            13, 27, 29, -1, -1, -1,
            13, 14, 28, 30, -1, -1,
            14, 15, 29, 31, -1, -1,
            15, 30, 32, -1, -1, -1,
            15, 16, 31, 33, -1, -1,
            16, 17, 32, 34, -1, -1,
            17, 33, 35, -1, -1, -1,
            17, 18, 34, 36, -1, -1,
            7, 18, 19, 35, -1, -1
        ];

        public static readonly List<HabitatType> HabitatTypes =
        [
            new HabitatType { Name = "City", Type = HabitatTypeEnum.City, FoodProd = 3, MatProd = 3, SciProd = 1, EnergyProd = 1, PopNeeded = 50, FirstProb = 0, SecProb = 0, ThirdProb = 0, TextureId = TextureId.City },
            new HabitatType { Name = "Forest", Type = HabitatTypeEnum.Forest, FoodProd = 2, MatProd = 3, SciProd = 1, EnergyProd = 0, PopNeeded = 25, FirstProb = 15, SecProb = 12, ThirdProb = 8, TextureId = TextureId.Forest },
            new HabitatType { Name = "Ocean", Type = HabitatTypeEnum.Ocean, FoodProd = 3, MatProd = 0, SciProd = 2, EnergyProd = 0, PopNeeded = 25, FirstProb = 30, SecProb = 24, ThirdProb = 16, TextureId = TextureId.Ocean },
            new HabitatType { Name = "Mountains", Type = HabitatTypeEnum.Mountains, FoodProd = 1, MatProd = 3, SciProd = 1, EnergyProd = 0, PopNeeded = 25, FirstProb = 45, SecProb = 36, ThirdProb = 24, TextureId = TextureId.Mountains },
            new HabitatType { Name = "Prairie", Type = HabitatTypeEnum.Prairie, FoodProd = 3, MatProd = 1, SciProd = 1, EnergyProd = 0, PopNeeded = 25, FirstProb = 60, SecProb = 48, ThirdProb = 32, TextureId = TextureId.Prairie },
            new HabitatType { Name = "Valley", Type = HabitatTypeEnum.Valley, FoodProd = 3, MatProd = 2, SciProd = 1, EnergyProd = 0, PopNeeded = 25, FirstProb = 72, SecProb = 60, ThirdProb = 40, TextureId = TextureId.Valley },
            new HabitatType { Name = "Desert", Type = HabitatTypeEnum.Desert, FoodProd = 1, MatProd = 2, SciProd = 2, EnergyProd = 0, PopNeeded = 25, FirstProb = 84, SecProb = 70, ThirdProb = 55, TextureId = TextureId.Desert },
            new HabitatType { Name = "Ruins", Type = HabitatTypeEnum.Ruins, FoodProd = 1, MatProd = 1, SciProd = 3, EnergyProd = 0, PopNeeded = 25, FirstProb = 92, SecProb = 84, ThirdProb = 70, TextureId = TextureId.Ruins },
            new HabitatType { Name = "Volcano", Type = HabitatTypeEnum.Volcano, FoodProd = 1, MatProd = 3, SciProd = 2, EnergyProd = 0, PopNeeded = 25, FirstProb = 96, SecProb = 92, ThirdProb = 85, TextureId = TextureId.Volcano },
            new HabitatType { Name = "Arctic", Type = HabitatTypeEnum.Arctic, FoodProd = 1, MatProd = 1, SciProd = 2, EnergyProd = 0, PopNeeded = 25, FirstProb = 100, SecProb = 100, ThirdProb = 100, TextureId = TextureId.Arctic }
        ];

        public static readonly List<UnitType> UnitTypes =
        [
            new UnitType { Name = "Explorers", Type = UnitTypeEnum.Explorers, FoodCost = 12, MatCost = 2, PopCost = 25, FoodMaint = 1, MatMaint = 1, TextureId = TextureId.Explorer, RecruitTurns = 2, RequiredTech = 0 },
            new UnitType { Name = "Builders", Type = UnitTypeEnum.Builders, FoodCost = 20, MatCost = 5, PopCost = 50, FoodMaint = 1, MatMaint = 1, TextureId = TextureId.Builder, RecruitTurns = 3, RequiredTech = 0 },
            new UnitType { Name = "Providers", Type = UnitTypeEnum.Providers, FoodCost = 15, MatCost = 2, PopCost = 50, FoodMaint = 1, MatMaint = 1, ExtraFoodProd = 4, TextureId = TextureId.Provider, RecruitTurns = 2, RequiredTech = 13 },
            new UnitType { Name = "Prospectors", Type = UnitTypeEnum.Prospectors, FoodCost = 18, MatCost = 3, PopCost = 50, FoodMaint = 1, MatMaint = 1, ExtraMatProd = 4, TextureId = TextureId.Prospector, RecruitTurns = 2, RequiredTech = 1 },
            new UnitType { Name = "Scientists", Type = UnitTypeEnum.Scientists, FoodCost = 15, MatCost = 0, PopCost = 50, FoodMaint = 1, MatMaint = 1, ExtraSciProd = 3, TextureId = TextureId.Scientist, RecruitTurns = 2, RequiredTech = 2 },
            new UnitType { Name = "Engineers", Type = UnitTypeEnum.Engineers, FoodCost = 18, MatCost = 3, PopCost = 50, FoodMaint = 1, MatMaint = 1, ExtraEnergyProd = 3, TextureId = TextureId.Engineer, RecruitTurns = 2, RequiredTech = 4 }
        ];

        public static readonly IReadOnlyDictionary<UnitTypeEnum, UnitType> UnitTypesByType =
            UnitTypes.ToDictionary(unitType => unitType.Type);

        public static readonly List<PlanetImprovement> PlanetImprovements =
        [
            new PlanetImprovement { Name = "Urban Development", FoodProd = 0, MatProd = 1, SciProd = 1, EnergyProd = 1, AllowedHabitat = HabitatTypeEnum.City, AllowedUnit = UnitTypeEnum.Scientists, TextureId = TextureId.UrbanDevelopment, TurnsToBuild = 3, MatCost = 30, RequiredTech = 3 },
            new PlanetImprovement { Name = "Woodcutter Camp", FoodProd = -1, MatProd = 2, SciProd = 0, EnergyProd = 0, AllowedHabitat = HabitatTypeEnum.Forest, AllowedUnit = UnitTypeEnum.Prospectors, TextureId = TextureId.WoodcutterCamp, TurnsToBuild = 3, MatCost = 30, RequiredTech = 1 },
            new PlanetImprovement { Name = "Hunting Camp", FoodProd = 3, MatProd = -1, SciProd = 0, EnergyProd = 0, AllowedHabitat = HabitatTypeEnum.Forest, AllowedUnit = UnitTypeEnum.Providers, TextureId = TextureId.HuntingCamp, TurnsToBuild = 3, MatCost = 30, RequiredTech = 13 },
            new PlanetImprovement { Name = "Aquaculture Farm", FoodProd = 3, MatProd = 0, SciProd = 0, EnergyProd = 0, AllowedHabitat = HabitatTypeEnum.Ocean, AllowedUnit = UnitTypeEnum.Providers, TextureId = TextureId.AquacultureFarm, TurnsToBuild = 3, MatCost = 35, RequiredTech = 14 },
            new PlanetImprovement { Name = "Mines", FoodProd = 0, MatProd = 2, SciProd = 0, EnergyProd = -1, AllowedHabitat = HabitatTypeEnum.Mountains, AllowedUnit = UnitTypeEnum.Prospectors, TextureId = TextureId.Mines, TurnsToBuild = 3, MatCost = 30, RequiredTech = 1 },
            new PlanetImprovement { Name = "Crop Intensification", FoodProd = 2, MatProd = 0, SciProd = 0, EnergyProd = 0, AllowedHabitat = HabitatTypeEnum.Prairie, AllowedUnit = UnitTypeEnum.Providers, TextureId = TextureId.CropIntensification, TurnsToBuild = 3, MatCost = 35, RequiredTech = 17 },
            new PlanetImprovement { Name = "Irrigation Systems", FoodProd = 2, MatProd = 0, SciProd = 0, EnergyProd = 0, AllowedHabitat = HabitatTypeEnum.Valley, AllowedUnit = UnitTypeEnum.Providers, TextureId = TextureId.IrrigationSystems, TurnsToBuild = 3, MatCost = 30, RequiredTech = 13 },
            new PlanetImprovement { Name = "Science Research Stations", FoodProd = 0, MatProd = 0, SciProd = 2, EnergyProd = -1, AllowedHabitat = HabitatTypeEnum.Desert, AllowedUnit = UnitTypeEnum.Scientists, TextureId = TextureId.ScienceStation, TurnsToBuild = 3, MatCost = 30, RequiredTech = 2 },
            new PlanetImprovement { Name = "Historical Research", FoodProd = 0, MatProd = 0, SciProd = 3, EnergyProd = -1, AllowedHabitat = HabitatTypeEnum.Ruins, AllowedUnit = UnitTypeEnum.Scientists, TextureId = TextureId.HistoricalResearch, TurnsToBuild = 3, MatCost = 40, RequiredTech = 2 },
            new PlanetImprovement { Name = "Geothermal Mining", FoodProd = 0, MatProd = 3, SciProd = 0, EnergyProd = -2, AllowedHabitat = HabitatTypeEnum.Volcano, AllowedUnit = UnitTypeEnum.Prospectors, TextureId = TextureId.GeothermalMining, TurnsToBuild = 3, MatCost = 40, RequiredTech = 5 },
            new PlanetImprovement { Name = "Cryo-Science Research Lab", FoodProd = 0, MatProd = 0, SciProd = 3, EnergyProd = -2, AllowedHabitat = HabitatTypeEnum.Arctic, AllowedUnit = UnitTypeEnum.Scientists, TextureId = TextureId.CryoLab, TurnsToBuild = 3, MatCost = 40, RequiredTech = 6 },
            new PlanetImprovement { Name = "Wind Farm", FoodProd = 0, MatProd = 0, SciProd = 0, EnergyProd = 3, AllowedHabitat = HabitatTypeEnum.Mountains, AllowedUnit = UnitTypeEnum.Engineers, TextureId = TextureId.WindFarm, TurnsToBuild = 4, MatCost = 40, RequiredTech = 4 },
            new PlanetImprovement { Name = "Hydroelectric Dam", FoodProd = 1, MatProd = 0, SciProd = 0, EnergyProd = 2, AllowedHabitat = HabitatTypeEnum.Valley, AllowedUnit = UnitTypeEnum.Engineers, TextureId = TextureId.HydroelectricDam, TurnsToBuild = 4, MatCost = 40, RequiredTech = 4 },
            new PlanetImprovement { Name = "Solar Power Plant", FoodProd = 0, MatProd = 0, SciProd = 0, EnergyProd = 4, AllowedHabitat = HabitatTypeEnum.Desert, AllowedUnit = UnitTypeEnum.Engineers, TextureId = TextureId.SolarPlant, TurnsToBuild = 4, MatCost = 50, RequiredTech = 4 },
            new PlanetImprovement { Name = "Geothermal Power Plant", FoodProd = 0, MatProd = 0, SciProd = 0, EnergyProd = 5, AllowedHabitat = HabitatTypeEnum.Volcano, AllowedUnit = UnitTypeEnum.Engineers, TextureId = TextureId.GeothermalPlant, TurnsToBuild = 5, MatCost = 60, RequiredTech = 8 }
        ];

        public static readonly List<ShipType> ShipTypes =
        [
            new ShipType { Name = "Probe", MatCost = 30, MaintCost = 0, Speed = 150, EnergyperTurn = 1, TurnsToBuild = 3, RequiredTech = 0, TextureId = TextureId.Probe, Type = ShipTypeEnum.Probe, Capacity = 0 },
            new ShipType { Name = "Colony Ship", MatCost = 200, MaintCost = 4, Speed = 100, EnergyperTurn = 6, TurnsToBuild = 5, RequiredTech = 9, TextureId = TextureId.ColonyShip, Type = ShipTypeEnum.ColonyShip, Capacity = 0 },
            new ShipType { Name = "Freighter", MatCost = 125, MaintCost = 8, Speed = 125, EnergyperTurn = 3, TurnsToBuild = 4, RequiredTech = 15, TextureId = TextureId.Freighter, Type = ShipTypeEnum.Freighter, Capacity = 50 },
            new ShipType { Name = "Terraformer", MatCost = 250, MaintCost = 6, Speed = 80, EnergyperTurn = 6, TurnsToBuild = 6, RequiredTech = 16, TextureId = TextureId.Terraformer, Type = ShipTypeEnum.Terraformer, Capacity = 0 },
        ];

        public static readonly IReadOnlyDictionary<ShipTypeEnum, ShipType> ShipTypesByType =
            ShipTypes.ToDictionary(shipType => shipType.Type);

        public static readonly List<Tech> Technologies =
        [
            new Tech { ID = 0, Name = "Colonization Basics", Description = "Fundamental settlement knowledge", Cost = 10, MinScience = 0, Prerequisites = [], BonusUnlocks = [], GridPosition = new Vector2(1, 7) },
            new Tech { ID = 1, Name = "Industrial Mining", Description = "Improved resource extraction techniques", Cost = 50, MinScience = 0, Prerequisites = [0], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Mountains, MatProd = 1 }], GridPosition = new Vector2(2, 1) },
            new Tech { ID = 2, Name = "Research Methods", Description = "Foundations of scientific inquiry", Cost = 30, MinScience = 0, Prerequisites = [0], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Desert, SciProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Ruins, SciProd = 1 }], GridPosition = new Vector2(2, 4) },
            new Tech { ID = 3, Name = "Construction Techniques", Description = "Enhanced building practices", Cost = 60, MinScience = 20, Prerequisites = [0], BonusUnlocks = [], GridPosition = new Vector2(2, 8) },
            new Tech { ID = 4, Name = "Renewable Energy", Description = "Sustainable power sources", Cost = 45, MinScience = 10, Prerequisites = [0], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Mountains, EnergyProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Desert, EnergyProd = 1 }], GridPosition = new Vector2(2, 11) },
            new Tech { ID = 5, Name = "Advanced Mining", Description = "Advanced mining operations", Cost = 130, MinScience = 50, Prerequisites = [1], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Volcano, MatProd = 1 }], GridPosition = new Vector2(3, 1) },
            new Tech { ID = 6, Name = "Polar Research", Description = "Studies in extreme environments", Cost = 150, MinScience = 60, Prerequisites = [2], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Arctic, SciProd = 1 }], GridPosition = new Vector2(3, 5) },
            new Tech { ID = 7, Name = "Advanced Genetics", Description = "Genetic manipulation for production", Cost = 450, MinScience = 180, Prerequisites = [17, 14], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Forest, FoodProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Prairie, FoodProd = 1 }], GridPosition = new Vector2(4, 14) },
            new Tech { ID = 8, Name = "Geothermal Energy", Description = "Harnessing planetary heat", Cost = 170, MinScience = 70, Prerequisites = [4], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Volcano, EnergyProd = 2 }], GridPosition = new Vector2(3, 12) },
            new Tech { ID = 9, Name = "Colonization Technology", Description = "Nanoscale building enhancements", Cost = 160, MinScience = 65, Prerequisites = [3], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Valley, MatProd = 1 }], GridPosition = new Vector2(3, 8) },
            new Tech { ID = 10, Name = "Quantum Materials", Description = "Exotic material processing", Cost = 600, MinScience = 240, Prerequisites = [5], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Mountains, MatProd = 2 }], GridPosition = new Vector2(4, 1) },
            new Tech { ID = 11, Name = "Alien Xenology", Description = "Deep study of alien life", Cost = 700, MinScience = 280, Prerequisites = [6, 18], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Ruins, SciProd = 2 }], GridPosition = new Vector2(4, 4) },
            new Tech { ID = 12, Name = "Fusion Power", Description = "Advanced energy fusion", Cost = 1000, MinScience = 400, Prerequisites = [8, 19], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.City, EnergyProd = 2 }], GridPosition = new Vector2(4, 11) },
            new Tech { ID = 13, Name = "Farming Techniques", Description = "New techniques of farming", Cost = 40, MinScience = 0, Prerequisites = [0], BonusUnlocks = [], GridPosition = new Vector2(2, 13) },
            new Tech { ID = 14, Name = "Aquaculture Development", Description = "Deep research about water resources", Cost = 140, MinScience = 55, Prerequisites = [13], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Ocean, FoodProd = 1 }], GridPosition = new Vector2(3, 14) },
            new Tech { ID = 15, Name = "Freight Logistics", Description = "Enables basic freighter ships", Cost = 500, MinScience = 200, Prerequisites = [9], BonusUnlocks = [], GridPosition = new Vector2(4, 7) },
            new Tech { ID = 16, Name = "Terraformation", Description = "Technology to modify temperature", Cost = 1100, MinScience = 440, Prerequisites = [9], BonusUnlocks = [], GridPosition = new Vector2(4, 9) },
            new Tech { ID = 17, Name = "Soil Chemistry", Description = "Improved soil treatment for staple crops", Cost = 130, MinScience = 50, Prerequisites = [13], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Prairie, FoodProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Valley, FoodProd = 1 }], GridPosition = new Vector2(3, 16) },
            new Tech { ID = 18, Name = "Scientific Computing", Description = "Large-scale simulation of natural systems", Cost = 140, MinScience = 55, Prerequisites = [2], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.City, SciProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Ocean, SciProd = 1 }], GridPosition = new Vector2(3, 3) },
            new Tech { ID = 19, Name = "Smart Grid", Description = "Distributed energy storage and routing", Cost = 150, MinScience = 60, Prerequisites = [4], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Ocean, EnergyProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Prairie, EnergyProd = 1 }], GridPosition = new Vector2(3, 10) },
            new Tech { ID = 20, Name = "Automated Foundries", Description = "Self-running industrial production lines", Cost = 1900, MinScience = 760, Prerequisites = [10], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Mountains, MatProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Volcano, MatProd = 1 }], GridPosition = new Vector2(5, 1) },
            new Tech { ID = 21, Name = "Xenobiology Labs", Description = "Biological research on alien ecosystems", Cost = 2100, MinScience = 840, Prerequisites = [11], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Forest, SciProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Ocean, SciProd = 1 }], GridPosition = new Vector2(5, 4) },
            new Tech { ID = 22, Name = "Planetary Logistics", Description = "Planet-wide trade and transport network", Cost = 1500, MinScience = 600, Prerequisites = [15], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.City, MatProd = 2 }], GridPosition = new Vector2(5, 7) },
            new Tech { ID = 23, Name = "Orbital Habitats", Description = "Self-contained orbital living spaces", Cost = 1600, MinScience = 640, Prerequisites = [16], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.City, FoodProd = 2 }], GridPosition = new Vector2(5, 9) },
            new Tech { ID = 24, Name = "Hydroponic Megafarms", Description = "Industrial-scale water and nutrient farming", Cost = 1700, MinScience = 680, Prerequisites = [7], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Ocean, FoodProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Valley, FoodProd = 1 }], GridPosition = new Vector2(5, 14) },
            new Tech { ID = 25, Name = "Matter Compilers", Description = "Atomic-level fabrication of raw materials", Cost = 4200, MinScience = 1680, Prerequisites = [20], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.Mountains, MatProd = 2 }, new HabitatBonus { Habitat = HabitatTypeEnum.Volcano, MatProd = 1 }], GridPosition = new Vector2(6, 1) },
            new Tech { ID = 26, Name = "Quantum Computing", Description = "Exotic computation for research", Cost = 4600, MinScience = 1840, Prerequisites = [21, 28], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.City, SciProd = 2 }, new HabitatBonus { Habitat = HabitatTypeEnum.Ruins, SciProd = 2 }], GridPosition = new Vector2(6, 6) },
            new Tech { ID = 27, Name = "Antimatter Power", Description = "Large-scale matter-antimatter power", Cost = 4400, MinScience = 1760, Prerequisites = [28], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.City, EnergyProd = 3 }], GridPosition = new Vector2(6, 11) },
            new Tech { ID = 28, Name = "Plasma Containment", Description = "Magnetic confinement of high-energy plasma", Cost = 1800, MinScience = 720, Prerequisites = [12], BonusUnlocks = [new HabitatBonus { Habitat = HabitatTypeEnum.City, EnergyProd = 1 }, new HabitatBonus { Habitat = HabitatTypeEnum.Volcano, EnergyProd = 1 }], GridPosition = new Vector2(5, 11) },
        ];


        private static int Percent(int value, double fraction) =>
            Math.Max(1, (int)Math.Round(value * fraction, MidpointRounding.AwayFromZero));

        public static readonly List<GameEvent> GameEvents =
        [
            new GameEvent
            {
                Name = "Meteor Strike",
                Weight = 10,
                GetValidTargets = session => session.World.Planets.Where(p => p.Population > 0).Cast<object>().ToList(),
                Apply = (session, target) =>
                {
                    var planet = (Planet)target;
                    int popBefore = planet.Population;
                    int popLost = Math.Min(popBefore, Percent(popBefore, 0.05));
                    const int salvaged = 15;
                    planet.Population = popBefore - popLost;
                    planet.Mat += salvaged;
                    return $"A meteor has struck {planet.Name}: {popLost} population lost\n(from {popBefore} to {planet.Population}), but {salvaged} materials were salvaged.";
                }
            },
            new GameEvent
            {
                Name = "Solar Flare",
                Weight = 10,
                GetValidTargets = session => session.World.Planets.Where(p => p.Population > 0 && p.Energy > 10).Cast<object>().ToList(),
                Apply = (session, target) =>
                {
                    var planet = (Planet)target;
                    int energyBefore = planet.Energy;
                    int energyLost = Math.Min(energyBefore, Percent(energyBefore, 0.20));
                    planet.Energy = energyBefore - energyLost;
                    return $"A solar flare has hit {planet.Name}: {energyLost} energy lost\n(from {energyBefore} to {planet.Energy}).";
                }
            },
            new GameEvent
            {
                Name = "Good Harvest",
                Weight = 5,
                GetValidTargets = session => session.World.Planets.Where(p => p.Population > 0 && p.Food > 20).Cast<object>().ToList(),
                Apply = (session, target) =>
                {
                    var planet = (Planet)target;
                    int foodGained = Percent(planet.Food, 0.05);
                    planet.Food += foodGained;
                    return $"A good harvest on {planet.Name} has yielded {foodGained} extra food\n(now {planet.Food}).";
                }
            },
            new GameEvent
            {
                Name = "Technological Breakthrough",
                Weight = 5,
                GetValidTargets = session => session.World.Planets.Where(p => p.Population > 0 && p.Mat > 0).Cast<object>().ToList(),
                Apply = (session, target) =>
                {
                    var planet = (Planet)target;
                    int matGained = Percent(planet.Mat, 0.05);
                    planet.Mat += matGained;
                    return $"A technological breakthrough on {planet.Name} has saved {matGained} materials\n(now {planet.Mat}).";
                }
            },
            new GameEvent
            {
                Name = "Baby Boom",
                Weight = 5,
                GetValidTargets = session => session.World.Planets.Where(p => p.Population > 0 && p.Population < Functions.GetMaxPopulation(p)).Cast<object>().ToList(),
                Apply = (session, target) =>
                {
                    var planet = (Planet)target;
                    int popGained = Math.Min(Percent(planet.Population, 0.10), Functions.GetMaxPopulation(planet) - planet.Population);
                    planet.Population += popGained;
                    return $"A baby boom on {planet.Name} has added {popGained} population\n(now {planet.Population}).";
                }
            }
        ];

        public static readonly IReadOnlyList<RegionBonus> RegionBonusTypes =
        [
            // Common bonuses (high probability)
            new RegionBonus { Name = "Mineral Vein", AllowedHabitats = [HabitatTypeEnum.Mountains, HabitatTypeEnum.Valley], BonusType = ResourceType.Materials, BaseBonus = 1, RarityWeight = 80, TextureId = TextureId.MineralVein },
            new RegionBonus { Name = "Fertile Soil", AllowedHabitats = [HabitatTypeEnum.Prairie, HabitatTypeEnum.Valley, HabitatTypeEnum.Forest], BonusType = ResourceType.Food, BaseBonus = 1, RarityWeight = 75, TextureId = TextureId.FertileSoil },
            new RegionBonus { Name = "Crystal Deposits", AllowedHabitats = [HabitatTypeEnum.Mountains, HabitatTypeEnum.Desert], BonusType = ResourceType.Science, BaseBonus = 1, RarityWeight = 70, TextureId = TextureId.CrystalDeposits },

            // Medium rarity
            new RegionBonus { Name = "Iron Ore", AllowedHabitats = [HabitatTypeEnum.Mountains, HabitatTypeEnum.Volcano], BonusType = ResourceType.Materials, BaseBonus = 2, RarityWeight = 50, TextureId = TextureId.IronOre },
            new RegionBonus { Name = "Ancient Settlement", AllowedHabitats = [HabitatTypeEnum.Ruins], BonusType = ResourceType.Science, BaseBonus = 2, RarityWeight = 45, TextureId = TextureId.AncientSettlement },
            new RegionBonus { Name = "High-Class Timber", AllowedHabitats = [HabitatTypeEnum.Forest, HabitatTypeEnum.Valley], BonusType = ResourceType.Materials, BaseBonus = 2, RarityWeight = 60, TextureId = TextureId.HighClassTimber },

            // Rare bonuses (low probability, high bonus)
            new RegionBonus { Name = "Gold Vein", AllowedHabitats = [HabitatTypeEnum.Mountains, HabitatTypeEnum.Desert], BonusType = ResourceType.Materials, BaseBonus = 3, RarityWeight = 20, TextureId = TextureId.GoldVein },
            new RegionBonus { Name = "Exotic Flora", AllowedHabitats = [HabitatTypeEnum.Forest, HabitatTypeEnum.Valley], BonusType = ResourceType.Food, BaseBonus = 2, RarityWeight = 30, TextureId = TextureId.ExoticFlora },
            new RegionBonus { Name = "Quantum Crystals", AllowedHabitats = [HabitatTypeEnum.Arctic, HabitatTypeEnum.Ruins], BonusType = ResourceType.Science, BaseBonus = 3, RarityWeight = 15, TextureId = TextureId.QuantumCrystals },
            new RegionBonus { Name = "Geothermal Vents", AllowedHabitats = [HabitatTypeEnum.Volcano], BonusType = ResourceType.Energy, BaseBonus = 2, RarityWeight = 25, TextureId = TextureId.GeothermalVents },
            new RegionBonus { Name = "Gems", AllowedHabitats = [HabitatTypeEnum.Volcano, HabitatTypeEnum.Ruins], BonusType = ResourceType.Materials, BaseBonus = 3, RarityWeight = 15, TextureId = TextureId.Gems },

            // New entries go at the end: saved games refer to bonuses by their position in this list
            new RegionBonus { Name = "Fish Shoals", AllowedHabitats = [HabitatTypeEnum.Ocean], BonusType = ResourceType.Food, BaseBonus = 2, RarityWeight = 45, TextureId = TextureId.FishShoals },
            new RegionBonus { Name = "Tidal Currents", AllowedHabitats = [HabitatTypeEnum.Ocean], BonusType = ResourceType.Energy, BaseBonus = 1, RarityWeight = 40, TextureId = TextureId.TidalCurrents },
            new RegionBonus { Name = "Wild Herds", AllowedHabitats = [HabitatTypeEnum.Prairie], BonusType = ResourceType.Food, BaseBonus = 2, RarityWeight = 40, TextureId = TextureId.WildHerds },
            new RegionBonus { Name = "Ice Cores", AllowedHabitats = [HabitatTypeEnum.Arctic], BonusType = ResourceType.Science, BaseBonus = 1, RarityWeight = 60, TextureId = TextureId.IceCores }
        ];

        public static void AssignTechPositions()
        {
            int boxDistance = (Constants.SCREEN_HEIGHT - Constants.TOP_BAR_HEIGHT - Constants.TECH_TREE_LEGEND_HEIGHT) / ((int)Technologies.Max(tech => tech.GridPosition.Y) + 2); // Distance between boxes
            int startX = Constants.TECH_TREE_HORIZ_MARGIN;
            int xdistance = Constants.TECH_TREE_XDISTANCE;
            int startY = Constants.TOP_BAR_HEIGHT;
            // Define a list of Vector2 positions for each technology
            for (int i = 0; i < Technologies.Count; i++)
            {
                Technologies[i].UiPosition = new Vector2(startX + (xdistance * (int)Technologies[i].GridPosition.X) - xdistance, startY + (boxDistance * (int)Technologies[i].GridPosition.Y));
            }
        }
    }
}
