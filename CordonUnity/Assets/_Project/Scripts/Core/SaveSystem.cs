using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Cordon.Player;
using Cordon.WorldObjects;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.Core
{
    /// <summary>
    /// Prototype save slot: JSON in <c>persistentDataPath/saves</c>, atomically
    /// written through a temp file with a <c>.bak</c> copy of the previous slot.
    /// On start it asks Continue / New game instead of loading silently, saves on
    /// sleep and (in a build only) on quit. F5 / F9 are debug shortcuts.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class SaveSystem : MonoBehaviour
    {
        public static SaveSystem Instance { get; private set; }

        [Tooltip("Show Continue / New game on start when a slot exists.")]
        public bool loadOnStart = true;

        [Tooltip("F5 saves, F9 loads.")]
        public bool allowDebugKeys = true;

        /// <summary>True while the startup menu is open: the quit-save is blocked.</summary>
        public bool SuppressAutoSave { get; set; }

        private const string SlotFile = "slot1.json";
        private const string ChunkName = "WoodChunk";

        public string SavePath =>
            Path.Combine(Application.persistentDataPath, "saves", SlotFile);

        public bool HasSave => File.Exists(SavePath);

        /// <summary>Local date of the slot, for the startup menu.</summary>
        public string SaveDate => HasSave
            ? File.GetLastWriteTime(SavePath).ToString(
                "dd.MM.yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture)
            : "";

        public string LastMessage { get; private set; } = "";

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (!loadOnStart || !HasSave)
                return;

            // Never load silently: switch this component off so F5/F9 and the
            // quit-save cannot touch the slot while the player is deciding.
            enabled = false;
            SuppressAutoSave = true;

            var go = new GameObject("StartupMenu");
            go.transform.SetParent(transform, false);
            var menu = go.AddComponent<StartupMenu>();
            menu.Init(this);
        }

        private void Update()
        {
            if (!allowDebugKeys)
                return;

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;
            if (keyboard.f5Key.wasPressedThisFrame)
                Save();
            else if (keyboard.f9Key.wasPressedThisFrame)
                Load();
        }

        private void OnApplicationQuit()
        {
#if !UNITY_EDITOR
            if (!SuppressAutoSave)
                Save();
#endif
        }

        public bool Save()
        {
            try
            {
                var data = Capture();
                var directory = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(directory))
                    Directory.CreateDirectory(directory);

                string json = JsonUtility.ToJson(data, true);
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, json, Encoding.UTF8);

                if (File.Exists(SavePath))
                    File.Copy(SavePath, SavePath + ".bak", true);
                File.Copy(temp, SavePath, true);
                File.Delete(temp);

                Toast("Игра сохранена");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("Сейв: не удалось записать слот — " + e.Message);
                Toast("Не удалось сохранить");
                return false;
            }
        }

        public bool Load()
        {
            if (!File.Exists(SavePath))
            {
                Toast("Сохранений нет");
                return false;
            }

            if (TryApplyFile(SavePath))
            {
                Toast("Игра загружена");
                return true;
            }

            string backup = SavePath + ".bak";
            if (File.Exists(backup) && TryApplyFile(backup))
            {
                // Heal the slot so the next save does not turn the good copy
                // into the backup of a broken file.
                try
                {
                    File.Copy(backup, SavePath, true);
                    Toast("Слот был повреждён — загружена резервная копия");
                }
                catch (Exception e)
                {
                    Debug.LogError("Сейв: резервная копия загружена, но слот не восстановлен — " + e.Message);
                    Toast("Слот был повреждён — загружена резервная копия");
                }
                return true;
            }

            Toast("Слот повреждён");
            return false;
        }

        private bool TryApplyFile(string path)
        {
            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                var data = JsonUtility.FromJson<SaveData>(json);
                if (data == null || data.version != SaveData.CurrentVersion)
                {
                    Debug.LogWarning("Сейв: несовпадение версии или пустой файл " + path);
                    return false;
                }

                Apply(data);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("Сейв: не удалось прочитать " + path + " — " + e.Message);
                return false;
            }
        }

        private SaveData Capture()
        {
            var data = new SaveData();

            var clock = TimeAndWeatherSystem.Instance;
            if (clock != null)
            {
                data.world.hour = clock.CurrentHour;
                data.world.weather = (int)clock.weather;
                data.world.weatherSecondsLeft = clock.WeatherSecondsLeft;
            }

            var player = GameObject.Find("Player");
            if (player != null)
            {
                data.player.position = player.transform.position;
                data.player.yaw = player.transform.eulerAngles.y;

                var hands = player.GetComponent<PlayerHands>();
                if (hands != null)
                {
                    data.player.hasAxe = hands.hasAxe;
                    data.player.hasSaw = hands.hasSaw;
                    data.player.hasKnife = hands.hasKnife;
                    data.player.hasShotgun = hands.hasShotgun;
                    data.player.shotgunLoaded = hands.shotgunLoaded;
                    data.player.shells = hands.shells;
                    data.player.held = (int)hands.held;
                    data.player.count = hands.count;
                    data.player.grain = hands.grain;
                    data.player.meat = hands.meat;
                    data.player.ammoBoxTaken = GameObject.Find("SM_AmmoBox_01") == null;
                }

                var meteo = player.GetComponent<MeteoParts>();
                if (meteo != null)
                {
                    data.meteo.driveBelt = meteo.driveBelt;
                    data.meteo.glowPlug = meteo.glowPlug;
                    data.meteo.fuel = meteo.fuel;
                    data.meteo.fuses = meteo.fuses;
                }

                var generator = FindAnyObjectByType<GeneratorController>();
                if (generator != null)
                {
                    data.generator.running = generator.IsRunning;
                    data.generator.fuelSeconds = generator.FuelSeconds;
                }

                var transmitter = FindAnyObjectByType<TransmitterController>();
                if (transmitter != null)
                {
                    data.transmitter.tuning = transmitter.tuning;
                    data.transmitter.antennaConnected = transmitter.antennaConnected;
                    data.transmitter.signalSent = transmitter.signalSent;
                }

                var burzhuyka = NearestBurzhuyka(player.transform.position);
                if (burzhuyka != null)
                {
                    data.burzhuyka.lit = burzhuyka.IsLit;
                    data.burzhuyka.fuelSeconds = burzhuyka.fuelSeconds;
                    data.burzhuyka.roomTemperature = burzhuyka.RoomTemperature;
                }

                var ignition = player.GetComponent<PlayerIgnition>();
                if (ignition != null)
                    data.player.matches = ignition.matches;

                var thermo = player.GetComponent<ThermoregulationSystem>();
                if (thermo != null)
                    data.player.bodyTemperature = thermo.bodyTemperature;

                var survival = player.GetComponent<SurvivalSystem>();
                if (survival != null)
                {
                    data.player.satiety = survival.satiety;
                    data.player.thirst = survival.thirst;
                }

                var wear = player.GetComponent<ToolWear>();
                if (wear != null)
                {
                    data.player.axeSharpness = wear.axeSharpness;
                    data.player.sawSharpness = wear.sawSharpness;
                }
            }

            var stove = FindAnyObjectByType<StoveController>();
            if (stove != null)
            {
                data.stove.isLit = stove.isLit;
                data.stove.fuelLogs = stove.fuelLogs;
                data.stove.burnProgress = stove.burnProgress;
                data.stove.fuelQuality = stove.fuelQuality;
                data.stove.ashLevel = stove.ashLevel;
                data.stove.damperOpen = stove.damperOpen;
                data.stove.ashpitOpen = stove.ashpitOpen;
                data.stove.roomTemperature = stove.roomTemperature;
            }

            var rack = FindAnyObjectByType<FirewoodRack>();
            if (rack != null)
            {
                data.rack.stored = rack.stored;
                data.rack.drying = rack.drying;
                data.rack.drySecondsLeft = rack.DryingSecondsLeft;
            }

            var bucket = FindAnyObjectByType<Bucket>();
            if (bucket != null)
            {
                data.bucket.snow = bucket.snow;
                data.bucket.water = bucket.water;
                data.bucket.waterTemp = bucket.waterTemp;
                data.bucket.onPlate = bucket.onPlate;
            }

            var lamp = FindAnyObjectByType<KeroseneLamp>();
            if (lamp != null)
            {
                data.lamp.lit = lamp.lit;
                data.lamp.fuel = lamp.fuel;
            }

            var radio = FindAnyObjectByType<FieldRadio>();
            if (radio != null)
            {
                data.radio.on = radio.on;
                data.radio.hasBattery = radio.hasBattery;
                data.radio.storedBattery = radio.storedBattery;
                data.radio.battery = radio.battery;
                data.radio.tuning = radio.tuning;
                data.radio.volume = radio.volume;
            }

            foreach (var door in FindObjectsByType<CabinDoor>(FindObjectsInactive.Exclude))
            {
                if (door.gameObject.name.IndexOf("Gate", StringComparison.Ordinal) >= 0)
                    data.doors.gate = door.open;
                else
                    data.doors.cabin = door.open;
            }

            var chunks = new List<SaveData.GroundChunk>();
            foreach (var pickup in FindObjectsByType<WoodChunkPickup>(FindObjectsInactive.Exclude))
            {
                if (!pickup.gameObject.activeSelf || pickup.gameObject.name != ChunkName)
                    continue;

                var position = pickup.transform.position;
                chunks.Add(new SaveData.GroundChunk
                {
                    position = new Vector3(position.x, 0f, position.z),
                    yaw = pickup.transform.eulerAngles.y,
                });
            }
            data.chunks = chunks.ToArray();

            var deadfall = FindAnyObjectByType<DeadfallStation>();
            if (deadfall != null)
                data.deadfall.chunksLeft = deadfall.chunksLeft;

            var pot = FindAnyObjectByType<Pot>();
            if (pot != null)
            {
                data.pot.water = pot.water;
                data.pot.grain = pot.grain;
                data.pot.porridge = pot.porridge;
                data.pot.progress = pot.cookProgress;
                data.pot.meat = pot.meat;
                data.pot.meatCooked = pot.meatCooked;
                data.pot.meatProgress = pot.meatProgress;
            }

            var snares = FindObjectsByType<SnareTrap>(FindObjectsInactive.Exclude);
            System.Array.Sort(snares, (a, b) =>
                string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
            var snareStates = new System.Collections.Generic.List<SaveData.SnareState>();
            foreach (var snare in snares)
            {
                snareStates.Add(new SaveData.SnareState
                {
                    armed = snare.armed,
                    secondsLeft = snare.SecondsLeft,
                    caught = snare.HasCatch,
                });
            }
            data.snares = snareStates.ToArray();

            return data;
        }

        private void Apply(SaveData data)
        {
            var clock = TimeAndWeatherSystem.Instance;
            if (clock != null)
                clock.Restore(
                    data.world.hour,
                    (WeatherState)data.world.weather,
                    data.world.weatherSecondsLeft);

            var stove = FindAnyObjectByType<StoveController>();
            if (stove != null)
            {
                stove.Restore(
                    data.stove.isLit,
                    data.stove.fuelLogs,
                    data.stove.burnProgress,
                    data.stove.fuelQuality,
                    data.stove.ashLevel,
                    data.stove.damperOpen,
                    data.stove.ashpitOpen,
                    data.stove.roomTemperature);
            }

            var rack = FindAnyObjectByType<FirewoodRack>();
            if (rack != null)
            {
                rack.Restore(
                    data.rack.stored,
                    data.rack.drying,
                    data.rack.drySecondsLeft);
            }

            var bucket = FindAnyObjectByType<Bucket>();
            if (bucket != null)
            {
                bucket.Restore(
                    data.bucket.snow,
                    data.bucket.water,
                    data.bucket.waterTemp,
                    data.bucket.onPlate);
            }

            var lamp = FindAnyObjectByType<KeroseneLamp>();
            if (lamp != null)
                lamp.Restore(data.lamp.lit, data.lamp.fuel);

            var radio = FindAnyObjectByType<FieldRadio>();
            if (radio != null)
            {
                radio.Restore(
                    data.radio.on,
                    data.radio.hasBattery,
                    data.radio.storedBattery,
                    data.radio.battery,
                    data.radio.tuning,
                    data.radio.volume);
            }

            var deadfall = FindAnyObjectByType<DeadfallStation>();
            if (deadfall != null)
                deadfall.Restore(data.deadfall.chunksLeft);

            var pot = FindAnyObjectByType<Pot>();
            if (pot != null)
            {
                pot.Restore(
                    data.pot.water,
                    data.pot.grain,
                    data.pot.porridge,
                    data.pot.progress,
                    data.pot.meat,
                    data.pot.meatCooked,
                    data.pot.meatProgress);
            }

            if (data.snares != null)
            {
                var snares = FindObjectsByType<SnareTrap>(FindObjectsInactive.Exclude);
                System.Array.Sort(snares, (a, b) =>
                    string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
                for (int i = 0; i < snares.Length && i < data.snares.Length; i++)
                {
                    var state = data.snares[i];
                    snares[i].Restore(state.armed, state.secondsLeft, state.caught);
                }
            }

            foreach (var door in FindObjectsByType<CabinDoor>(FindObjectsInactive.Exclude))
            {
                bool open = door.gameObject.name.IndexOf("Gate", StringComparison.Ordinal) >= 0
                    ? data.doors.gate
                    : data.doors.cabin;
                door.Restore(open);
            }

            RestoreChunks(data, deadfall);
            RestorePlayer(data);
        }

        /// <summary>Recreate the chunks that were lying on the snow.</summary>
        private void RestoreChunks(SaveData data, DeadfallStation deadfall)
        {
            foreach (var pickup in FindObjectsByType<WoodChunkPickup>(FindObjectsInactive.Exclude))
            {
                if (pickup.gameObject.name == ChunkName)
                    Destroy(pickup.gameObject);
            }

            if (deadfall == null || deadfall.chunkTemplate == null || data.chunks == null)
                return;

            foreach (var chunk in data.chunks)
            {
                var spawned = Instantiate(
                    deadfall.chunkTemplate,
                    chunk.position,
                    Quaternion.Euler(0f, chunk.yaw, 0f));
                spawned.name = ChunkName;
                spawned.SetActive(true);
            }
        }

        private void RestorePlayer(SaveData data)
        {
            var player = GameObject.Find("Player");
            if (player == null)
                return;

            var hands = player.GetComponent<PlayerHands>();
            if (hands != null)
                hands.Restore(
                    (WoodKind)data.player.held,
                    data.player.count,
                    data.player.hasAxe,
                    data.player.hasSaw,
                    data.player.grain,
                    data.player.hasKnife,
                    data.player.meat,
                    data.player.hasShotgun,
                    data.player.shotgunLoaded,
                    data.player.shells);

            if (data.player.ammoBoxTaken)
            {
                var ammoBox = GameObject.Find("SM_AmmoBox_01");
                if (ammoBox != null)
                    Destroy(ammoBox);
            }

            var meteo = player.GetComponent<MeteoParts>();
            if (meteo != null)
            {
                meteo.Restore(
                    data.meteo.driveBelt,
                    data.meteo.glowPlug,
                    data.meteo.fuel,
                    data.meteo.fuses);

                foreach (var pickup in FindObjectsByType<MeteoPartPickup>(
                             FindObjectsInactive.Exclude))
                {
                    if (meteo.Has(pickup.part))
                        Destroy(pickup.gameObject);
                }
            }

            var generator = FindAnyObjectByType<GeneratorController>();
            if (generator != null)
                generator.Restore(data.generator.running, data.generator.fuelSeconds);

            var transmitter = FindAnyObjectByType<TransmitterController>();
            if (transmitter != null)
                transmitter.Restore(
                    data.transmitter.tuning,
                    data.transmitter.antennaConnected,
                    data.transmitter.signalSent);

            var burzhuyka = NearestBurzhuyka(data.player.position);
            if (burzhuyka != null)
                burzhuyka.Restore(
                    data.burzhuyka.lit,
                    data.burzhuyka.fuelSeconds,
                    data.burzhuyka.roomTemperature);

            var ignition = player.GetComponent<PlayerIgnition>();
            if (ignition != null)
                ignition.matches = Mathf.Max(0, data.player.matches);

            var thermo = player.GetComponent<ThermoregulationSystem>();
            if (thermo != null)
                thermo.bodyTemperature = Mathf.Clamp(data.player.bodyTemperature, 20f, 42f);

            var survival = player.GetComponent<SurvivalSystem>();
            if (survival != null)
                survival.Restore(data.player.satiety, data.player.thirst);

            var wear = player.GetComponent<ToolWear>();
            if (wear != null)
                wear.Restore(data.player.axeSharpness, data.player.sawSharpness);

            var controller = player.GetComponent<FirstPersonController>();
            if (controller != null)
                controller.Teleport(data.player.position, data.player.yaw);
            else
                player.transform.position = data.player.position;

            // The thermal trigger does not fire on a teleport, so resolve the
            // shelter from the saved position through the zone boxes.
            if (thermo != null)
            {
                foreach (var zone in FindObjectsByType<ThermalZone>(FindObjectsInactive.Exclude))
                {
                    var zoneCollider = zone.GetComponent<Collider>();
                    if (zoneCollider == null ||
                        !zoneCollider.bounds.Contains(data.player.position))
                        continue;

                    if (zone.burzhuyka != null)
                    {
                        thermo.SetIndoor(zone.burzhuyka);
                        break;
                    }

                    if (zone.stove != null)
                    {
                        thermo.SetIndoor(zone.stove);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// The nearest stove to the saved position: the station and the dugout
        /// each have one, and the save stores the shelter the player slept in.
        /// </summary>
        private static BurzhuykaStove NearestBurzhuyka(Vector3 position)
        {
            BurzhuykaStove nearest = null;
            float best = float.PositiveInfinity;
            foreach (var stove in FindObjectsByType<BurzhuykaStove>(FindObjectsInactive.Exclude))
            {
                if (stove == null)
                    continue;

                float distance = (stove.transform.position - position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = stove;
                }
            }

            return nearest;
        }

        private void Toast(string text)
        {
            LastMessage = text;
            Debug.Log("Сейв: " + text);
            var hud = FindAnyObjectByType<WoodHud>();
            if (hud != null)
                hud.ShowSubtitle(text, 3f);
        }
    }
}
