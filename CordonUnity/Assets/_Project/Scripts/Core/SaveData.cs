using System;
using UnityEngine;

namespace Cordon.Core
{
    /// <summary>
    /// One save slot. Everything is a plain serializable field so
    /// <see cref="JsonUtility"/> can round-trip it without custom converters.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public PlayerState player = new PlayerState();
        public MeteoState meteo = new MeteoState();
        public GeneratorState generator = new GeneratorState();
        public TransmitterState transmitter = new TransmitterState();
        public BurzhuykaState burzhuyka = new BurzhuykaState();
        public WorldState world = new WorldState();
        public StoveState stove = new StoveState();
        public RackState rack = new RackState();
        public BucketState bucket = new BucketState();
        public LampState lamp = new LampState();
        public RadioState radio = new RadioState();
        public DeadfallState deadfall = new DeadfallState();
        public PotState pot = new PotState();
        public SnareState[] snares = new SnareState[0];
        public DoorState doors = new DoorState();
        public GroundChunk[] chunks = new GroundChunk[0];

        [Serializable]
        public class PlayerState
        {
            public Vector3 position;
            public float yaw;
            public float bodyTemperature = 36.6f;
            public bool hasAxe;
            public bool hasSaw;
            public int held;
            public int count;
            public int matches;
            public float satiety = 1f;
            public float thirst = 1f;
            public int grain;
            public int meat;
            public bool hasKnife;
            public bool hasShotgun;
            public int shotgunLoaded;
            public int shells;
            public bool ammoBoxTaken;
            public float axeSharpness = 1f;
            public float sawSharpness = 1f;
        }

        [Serializable]
        public class MeteoState
        {
            public bool driveBelt;
            public bool glowPlug;
            public bool fuel;
            public bool fuses;
        }

        [Serializable]
        public class GeneratorState
        {
            public bool running;
            public float fuelSeconds = 1800f;
        }

        [Serializable]
        public class TransmitterState
        {
            public float tuning = 0.65f;
            public bool antennaConnected;
            public bool signalSent;
        }

        [Serializable]
        public class BurzhuykaState
        {
            public bool lit;
            public float fuelSeconds;
            public float roomTemperature = -10f;
        }

        [Serializable]
        public class WorldState
        {
            public float hour = 9f;
            public int weather;
            public float weatherSecondsLeft;
        }

        [Serializable]
        public class StoveState
        {
            public bool isLit;
            public int fuelLogs;
            public float burnProgress;
            public float fuelQuality = 1f;
            public float ashLevel;
            public float damperOpen = 1f;
            public float ashpitOpen = 0.2f;
            public float roomTemperature = -12f;
        }

        [Serializable]
        public class RackState
        {
            public int stored;
            public int drying;
            public float drySecondsLeft;
        }

        [Serializable]
        public class BucketState
        {
            public float snow;
            public float water;
            public float waterTemp = 18f;
            public bool onPlate;
        }

        [Serializable]
        public class LampState
        {
            public bool lit;
            public float fuel = 1f;
        }

        [Serializable]
        public class RadioState
        {
            public bool on;
            public bool hasBattery;
            public bool storedBattery;
            public float battery;
            public float tuning = 0.25f;
            public float volume = 0.55f;
        }

        [Serializable]
        public class DoorState
        {
            public bool cabin;
            public bool gate;
        }

        [Serializable]
        public class DeadfallState
        {
            public int chunksLeft = 6;
        }

        [Serializable]
        public class PotState
        {
            public float water;
            public float grain;
            public bool porridge;
            public float progress;
            public float meat;
            public bool meatCooked;
            public float meatProgress;
        }

        [Serializable]
        public class SnareState
        {
            public bool armed;
            public float secondsLeft;
            public bool caught;
        }

        [Serializable]
        public class GroundChunk
        {
            public Vector3 position;
            public float yaw;
        }
    }
}
