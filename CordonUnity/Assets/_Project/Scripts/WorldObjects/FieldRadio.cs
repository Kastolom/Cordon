using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Field radio "Karat-2N": needs a battery, toggles with E, and is tuned by
    /// dragging the knob zone (E + mouse like the stove dampers). On the station
    /// it plays a carrier with a speech-like voice and shows a subtitle.
    /// </summary>
    public class FieldRadio : MonoBehaviour, IInteractable
    {
        [Header("State")]
        public bool hasBattery;
        public bool storedBattery;
        public bool on;
        [Range(0f, 1f)] public float battery;
        [Range(0f, 1f)] public float tuning = 0.25f;
        [Range(0f, 1f)] public float volume = 0.55f;

        [Header("Band")]
        public float bandMin = 3.0f;
        public float bandMax = 6.0f;
        public float stationFrequency = 4.8f;
        public float bandTolerance = 0.12f;
        public float batterySeconds = 600f;

        [Header("Audio")]
        public AudioSource hissSource;
        public AudioSource signalSource;
        public float baseVolume = 0.28f;

        [Header("Message")]
        [TextArea] public string transmission =
            "…Карат-2Н, приём… Метеопост на гребне молчит. " +
            "Частота усадьбы — четыре и восемь. Ремень и свеча — " +
            "в закладке у квартального столба. Солярка и предохранители — дальше.";
        [Tooltip("Seconds on the station before the message appears.")]
        public float messageDelay = 1.5f;
        public float messageSeconds = 8f;

        private float tunedTime;
        private bool messageShown;
        private WoodHud hud;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public float Frequency => Mathf.Lerp(bandMin, bandMax, tuning);
        public bool IsTuned =>
            Mathf.Abs(Frequency - stationFrequency) <= bandTolerance;
        public bool IsPowered => on && hasBattery && battery > 0.001f;

        private void Awake()
        {
            if (hissSource == null)
                hissSource = gameObject.AddComponent<AudioSource>();
            if (signalSource == null)
                signalSource = gameObject.AddComponent<AudioSource>();

            foreach (var source in new[] { hissSource, signalSource })
            {
                source.playOnAwake = false;
                source.loop = true;
                source.spatialBlend = 1f;
                source.minDistance = 0.6f;
                source.maxDistance = 9f;
                source.volume = 0f;
            }

            hissSource.clip = MakeHiss();
            signalSource.clip = MakeSignal();
            hissSource.Play();
            signalSource.Play();
        }

        private void Start()
        {
            hud = FindAnyObjectByType<WoodHud>();
            ApplyVolume();
        }

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(InteractionSystem source)
        {
            if (storedBattery && (!hasBattery || battery <= 0.001f))
            {
                storedBattery = false;
                hasBattery = true;
                battery = 1f;
                on = true;
                Debug.Log("Рация: батарея заменена, питание есть.");
                return;
            }

            if (!hasBattery)
            {
                Debug.Log("Рация: нет питания, нужна батарея.");
                return;
            }

            if (battery <= 0.001f)
            {
                Debug.Log("Рация: батарея села.");
                return;
            }

            on = !on;
            Debug.Log(on ? "Рация: включена." : "Рация: выключена.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        public void StoreBattery()
        {
            if (storedBattery || (hasBattery && battery > 0.05f))
            {
                Debug.Log("Рация: батарея уже есть.");
                return;
            }

            storedBattery = true;
            Debug.Log("Батарея: взята, подойдёт к рации.");
        }

        private void Update()
        {
            Simulate(Time.deltaTime);
            ApplyVolume();
            UpdateMessage();
        }

        /// <summary>Battery drain step, shared by Update and the sleep simulation.</summary>
        public void Simulate(float seconds)
        {
            if (!on || !hasBattery || seconds <= 0f)
                return;

            battery -= seconds / Mathf.Max(1f, batterySeconds);
            if (battery <= 0f)
            {
                battery = 0f;
                on = false;
                Debug.Log("Рация: батарея разрядилась.");
            }
        }

        /// <summary>Put the saved radio back: power, battery and tuning.</summary>
        public void Restore(
            bool powered, bool batteryIn, bool batteryStored,
            float charge, float knob, float level)
        {
            on = powered;
            hasBattery = batteryIn;
            storedBattery = batteryStored;
            battery = Mathf.Clamp01(charge);
            tuning = Mathf.Clamp01(knob);
            volume = Mathf.Clamp01(level);

            if (!hasBattery || battery <= 0.001f)
                on = false;

            ApplyVolume();
        }

        private void ApplyVolume()
        {
            if (hissSource == null || signalSource == null)
                return;

            if (!IsPowered)
            {
                hissSource.volume = 0f;
                signalSource.volume = 0f;
                return;
            }

            float signal = IsTuned
                ? 1f - Mathf.Clamp01(Mathf.Abs(Frequency - stationFrequency) / bandTolerance)
                : 0f;

            float gain = baseVolume * Mathf.Clamp01(volume);
            hissSource.volume = gain * (1f - 0.75f * signal);
            signalSource.volume = gain * signal;
            signalSource.pitch = 1f;
        }

        private void UpdateMessage()
        {
            if (!IsPowered || !IsTuned)
            {
                tunedTime = 0f;
                messageShown = false;
                return;
            }

            tunedTime += Time.deltaTime;
            if (tunedTime < messageDelay || messageShown)
                return;

            messageShown = true;
            Debug.Log("Рация: " + transmission);
            if (hud != null)
                hud.ShowSubtitle(transmission, messageSeconds);
        }

        /// <summary>Short line for the debug HUD.</summary>
        public string Describe()
        {
            if (!hasBattery)
                return storedBattery ? "рация: батарея в руках" : "рация: нет питания";
            if (battery <= 0.001f)
                return "рация: батарея села";
            if (!on)
                return "рация: выключена · " + Mathf.RoundToInt(battery * 100f) + "%";
            return "рация: включена · " + Frequency.ToString("F2") + " МГц · " +
                   Mathf.RoundToInt(battery * 100f) + "%" +
                   (IsTuned ? " · приём" : "");
        }

        // ---------------- procedural audio ----------------

        private static AudioClip MakeHiss()
        {
            const int rate = 22050;
            int count = rate * 2;
            var data = new float[count];
            var rng = new System.Random(11);
            float lowPass = 0f;
            for (int i = 0; i < count; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowPass += (white - lowPass) * 0.35f;
                data[i] = lowPass * 0.55f;
            }

            var clip = AudioClip.Create("RadioHiss", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeSignal()
        {
            const int rate = 22050;
            int count = rate * 2;
            var data = new float[count];
            var rng = new System.Random(29);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float syllable = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 6.2f));
                float envelope = 0.35f + 0.65f * syllable;
                float tone = Mathf.Sin(t * Mathf.PI * 2f * 1000f) * 0.18f;
                float voice = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.25f * envelope;
                data[i] = (tone + voice) * 0.55f;
            }

            var clip = AudioClip.Create("RadioSignal", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
