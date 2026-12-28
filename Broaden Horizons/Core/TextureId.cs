using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BroadenHorizons
{
    [JsonConverter(typeof(TextureIdJsonConverter))]
    public enum TextureId
    {
        Planet = 2,
        Unexplored = 5,
        Food = 6,
        Materials = 7,
        Science = 8,
        Energy = 9,
        City = 10,
        Forest = 11,
        Ocean = 12,
        Mountains = 13,
        Prairie = 14,
        Valley = 15,
        Desert = 16,
        Ruins = 17,
        Volcano = 18,
        Arctic = 19,
        Explorer = 30,
        Provider = 31,
        Prospector = 32,
        Scientist = 33,
        Builder = 34,
        Engineer = 35,
        MineralVein = 40,
        FertileSoil = 41,
        CrystalDeposits = 42,
        IronOre = 43,
        AncientSettlement = 44,
        HighClassTimber = 45,
        GoldVein = 46,
        ExoticFlora = 47,
        QuantumCrystals = 48,
        GeothermalVents = 49,
        Gems = 50,
        FishShoals = 51,
        TidalCurrents = 52,
        WildHerds = 53,
        IceCores = 54,
        Probe = 61,
        ColonyShip = 62,
        Freighter = 63,
        Terraformer = 64,
        // Planet improvements
        UrbanDevelopment = 70,
        WoodcutterCamp = 71,
        HuntingCamp = 72,
        AquacultureFarm = 73,
        Mines = 74,
        CropIntensification = 75,
        IrrigationSystems = 76,
        ScienceStation = 77,
        HistoricalResearch = 78,
        GeothermalMining = 79,
        CryoLab = 80,
        WindFarm = 81,
        HydroelectricDam = 82,
        SolarPlant = 83,
        GeothermalPlant = 84,
        // Top bar buttons
        UiLog = 90,
        UiShips = 91,
        UiPlanets = 92,
        UiTech = 93,
        UiHelp = 94,
        UiEndTurn = 95,
        UiProjects = 96
    }

    public sealed class TextureIdJsonConverter : JsonConverter<TextureId>
    {
        public override TextureId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Number)
                return (TextureId)reader.GetInt32();

            if (reader.TokenType == JsonTokenType.String && Enum.TryParse(reader.GetString(), out TextureId textureId))
                return textureId;

            throw new JsonException("A texture ID must be an integer or a valid texture name.");
        }

        public override void Write(Utf8JsonWriter writer, TextureId value, JsonSerializerOptions options)
        {
            writer.WriteNumberValue((int)value);
        }
    }
}
