using Microsoft.Xna.Framework;
using System.Collections.Generic;

namespace BroadenHorizons
{
    public class Ship
    {
        public int ID { get; set; } // Unique ID
        public string Name { get; set; }
        public ShipTypeEnum TypeIndex { get; set; }
        public int AssignedPlanet { get; set; }
        public ShipStatus Status { get; set; } = ShipStatus.Docked;
        public Vector2 CurrentPosition { get; set; }
        /// <summary>Where the current trip began when it was changed on the way; null when it began at AssignedPlanet.</summary>
        public Vector2? RouteStart { get; set; }
        public int TargetPlanet { get; set; } = -1;
        public int BeginTurnAction { get; set; }
        public int FinalTurnAction { get; set; }
        public List<int> LoadedUnits { get; set; } = new List<int>();
        public int CargoFood { get; set; } = 0;
        public int CargoMat { get; set; } = 0;
    }

    public enum ShipTypeEnum
    {
        Probe = 0,
        ColonyShip = 1,
        Freighter = 2,
        Terraformer = 3
    }

    public class ShipType
    {
        public string Name { get; set; }
        public ShipTypeEnum Type { get; set; }
        public int MatCost { get; set; }
        public int MaintCost { get; set; }
        public int Speed { get; set; }
        public int EnergyperTurn { get; set; }
        public int TurnsToBuild { get; set; }
        public int RequiredTech { get; set; } = -1;
        public TextureId TextureId { get; set; }
        public int Capacity { get; set; } = 0;
    }

    public enum ShipStatus
    {
        UnderConstruction,
        Docked,
        InTransit,
        PerformingAction
    }

    /// <summary>Outcome of a ship order: the screens show the message, rival players ignore it.</summary>
    public readonly record struct LaunchResult(bool Launched, string Message)
    {
        public static LaunchResult Ok(string message) => new(true, message);
        public static LaunchResult Fail(string message) => new(false, message);
    }

    public class LaunchData
    {
        public int Turn { get; set; }
        public int TurnsNeeded { get; set; }
        public int EnergyNeeded { get; set; }
        public int TargetPlanet { get; set; }
    }
}
