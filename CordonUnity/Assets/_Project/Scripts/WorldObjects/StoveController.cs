using Cordon.Core;
using Cordon.Player;
using UnityEngine;
namespace Cordon.WorldObjects
{
    /// <summary>
    /// Minimal physical stove for the cabin prototype:
    /// damper + ashpit + up to four logs, smoke when the damper is closed,
    /// room temperature with thermal inertia, and ember light feedback.
    /// </summary>
    public class StoveController : MonoBehaviour
    {
        [Header("Controls")]
        [Range(0f, 1f)] public float damperOpen;
        [Range(0f, 1f)] public float ashpitOpen = 0.2f;
        [Range(0, 4)] public int fuelLogs;
        public bool isLit;
        public bool doorOpen;

        [Header("Burn state")]
        public int maxLogs = 4;
        public float logBurnSeconds = 90f;
        [Range(0f, 1f)] public float burnProgress;
        [Range(0f, 1f)] public float heatOutput;
        [Range(0f, 1f)] public float smokeLevel;
        public float roomTemperature = -12f;

        [Tooltip("1 = dry wood, 0.5 = wet wood. Wet fuel gives less heat and more smoke.")]
        [Range(0f, 1f)] public float fuelQuality = 1f;

        [Tooltip("Ash in the ashpit. Full ash chokes the airflow: less heat, more smoke.")]
        [Range(0f, 1f)] public float ashLevel;

        [Header("Tuning")]
        public float warmRate = 0.45f;
        public float coolRate = 0.08f;
        public float comfortTarget = 22f;

        [Header("References")]
        public Light emberLight;
        public Transform fireDoor;
        public Transform ashpitDrawer;
        public Transform damperValve;

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip matchStrike;
        public AudioClip fireWhoosh;

        [Header("Visuals")]
        public float doorOpenAngle = -70f;
        public float doorSwingSeconds = 0.55f;
        public float drawerOpenOffset = 0.12f;
        public float damperSlideOffset = 0.16f;

        private TimeAndWeatherSystem weather;
        private Quaternion fireDoorClosedRotation;
        private Vector3 drawerClosedPosition;
        private Vector3 damperClosedPosition;
        private float doorProgress;
        private AudioSource fireSource;

        /// <summary>0 = shut, 1 = fully open. The door swings smoothly.</summary>
        public float DoorOpenAmount => doorProgress;

        public float RoomTemperature => roomTemperature;
        public float SmokeLevel => smokeLevel;
        public float HeatOutput => heatOutput;
        public bool IsLit => isLit;
        public int FuelLogs => fuelLogs;

        /// <summary>Approximate time until the last loaded log burns out.</summary>
        public float RemainingBurnSeconds
        {
            get
            {
                if (!isLit || fuelLogs <= 0)
                    return 0f;

                float airflow = Mathf.Lerp(0.35f, 1f, ashpitOpen) *
                                Mathf.Lerp(0.45f, 1f, damperOpen) *
                                Mathf.Lerp(1f, 0.3f, ashLevel);
                float rate = airflow / Mathf.Max(10f, logBurnSeconds);
                return ((fuelLogs - 1) + (1f - burnProgress)) / Mathf.Max(rate, 1e-4f);
            }
        }

        private void Awake()
        {
            if (audioSource == null)
                audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.5f;
            audioSource.maxDistance = 8f;

            if (matchStrike == null)
                matchStrike = CreateNoiseClip("MatchStrike", 0.18f, 0.06f, 0.35f);
            if (fireWhoosh == null)
                fireWhoosh = CreateNoiseClip("FireWhoosh", 0.85f, 0.45f, 0.22f);

            // Separate source for the burning loop: PlayOneShot volumes are
            // multiplied by the source volume, so the crackle must not share it.
            fireSource = gameObject.AddComponent<AudioSource>();
            fireSource.playOnAwake = false;
            fireSource.loop = true;
            fireSource.spatialBlend = 1f;
            fireSource.minDistance = 0.6f;
            fireSource.maxDistance = 9f;
            fireSource.clip = SoundBank.FireCrackle;
            fireSource.volume = 0f;
            fireSource.Play();
        }

        private void Start()
        {
            weather = TimeAndWeatherSystem.Instance;
            if (weather == null)
                weather = FindAnyObjectByType<TimeAndWeatherSystem>();
            if (weather != null)
                roomTemperature = weather.ambientTemperature + 3f;

            if (fireDoor != null)
                fireDoorClosedRotation = fireDoor.localRotation;
            if (ashpitDrawer != null)
                drawerClosedPosition = ashpitDrawer.localPosition;
            if (damperValve != null)
                damperClosedPosition = damperValve.position;
        }

        private void Update()
        {
            Simulate(Time.deltaTime);
        }

        /// <summary>
        /// One step of the burn. Update feeds it real time; sleeping feeds it
        /// whole seconds at a time so the stove actually burns down overnight.
        /// </summary>
        public void Simulate(float seconds)
        {
            if (seconds <= 0f)
                return;

            if (weather == null)
            {
                weather = TimeAndWeatherSystem.Instance;
                if (weather == null)
                    weather = FindAnyObjectByType<TimeAndWeatherSystem>();
            }

            float ambient = weather != null ? weather.ambientTemperature : -15f;

            if (isLit && fuelLogs > 0)
            {
                float airflow = Mathf.Lerp(0.35f, 1f, ashpitOpen) *
                                Mathf.Lerp(0.45f, 1f, damperOpen) *
                                Mathf.Lerp(1f, 0.3f, ashLevel);
                float burnDelta = seconds / Mathf.Max(10f, logBurnSeconds) * airflow;
                burnProgress += burnDelta;

                // Ash builds up smoothly with the burn, 25% per log, so the
                // ashpit coals appear one by one instead of in chunks.
                ashLevel = Mathf.Clamp01(ashLevel + burnDelta * 0.25f);

                if (burnProgress >= 1f)
                {
                    burnProgress = 0f;
                    fuelLogs--;
                    if (fuelLogs <= 0)
                    {
                        fuelLogs = 0;
                        isLit = false;
                    }
                }
            }

            float fuelFactor = Mathf.Clamp01((fuelLogs + burnProgress) / Mathf.Max(1, maxLogs));
            float targetHeat = isLit && fuelLogs > 0
                ? Mathf.Lerp(0.15f, 1f, fuelFactor) *
                  Mathf.Lerp(0.4f, 1f, damperOpen) *
                  Mathf.Lerp(0.5f, 1f, ashpitOpen) *
                  Mathf.Lerp(0.45f, 1f, fuelQuality) *
                  Mathf.Lerp(1f, 0.5f, ashLevel)
                : 0f;

            heatOutput = Mathf.MoveTowards(heatOutput, targetHeat, seconds * 0.5f);

            float targetRoom = Mathf.Lerp(ambient, comfortTarget, heatOutput);
            float rate = targetRoom > roomTemperature ? warmRate : coolRate;
            roomTemperature = Mathf.MoveTowards(
                roomTemperature, targetRoom, seconds * rate);

            if (isLit && fuelLogs > 0 && damperOpen < 0.3f)
                smokeLevel += (0.3f - damperOpen) * 0.9f * seconds;
            else
                smokeLevel -= 0.25f * seconds;

            if (isLit && fuelLogs > 0)
                smokeLevel += (1f - fuelQuality) * 0.25f * seconds;

            if (isLit && fuelLogs > 0)
                smokeLevel += ashLevel * 0.4f * seconds;

            smokeLevel = Mathf.Clamp01(smokeLevel);

            if (fireSource != null)
            {
                // The crackle follows the heat; it fades out with the last log.
                fireSource.volume = Mathf.MoveTowards(
                    fireSource.volume, Mathf.Lerp(0f, 0.42f, heatOutput), seconds * 0.6f);
                fireSource.pitch = 0.92f + 0.12f * heatOutput;
            }

            UpdateVisuals();
        }

        /// <summary>Put a saved stove back into its state.</summary>
        public void Restore(
            bool lit, int logs, float progress, float quality, float ash,
            float damper, float ashpit, float room)
        {
            isLit = lit;
            fuelLogs = Mathf.Clamp(logs, 0, maxLogs);
            burnProgress = Mathf.Clamp01(progress);
            fuelQuality = Mathf.Clamp(quality, 0.4f, 1f);
            ashLevel = Mathf.Clamp01(ash);
            damperOpen = Mathf.Clamp01(damper);
            ashpitOpen = Mathf.Clamp01(ashpit);
            roomTemperature = room;

            if (fuelLogs <= 0)
                isLit = false;

            UpdateVisuals();
        }

        public bool AddFuel()
        {
            return AddFuel(true);
        }

        public bool AddFuel(bool dry)
        {
            if (fuelLogs >= maxLogs)
            {
                Debug.Log("Печь: топка заполнена.");
                return false;
            }

            fuelLogs++;
            fuelQuality = dry ? 1f : 0.5f;
            burnProgress = Mathf.Max(burnProgress, 0.05f);
            Debug.Log(dry
                ? $"Печь: заложено сухое полено ({fuelLogs}/{maxLogs})."
                : $"Печь: заложено сырое полено ({fuelLogs}/{maxLogs}), дымит.");
            return true;
        }

        public bool TryIgnite()
        {
            if (isLit)
                return true;

            if (fuelLogs <= 0)
            {
                Debug.Log("Печь: сначала заложите дрова.");
                return false;
            }

            var ignition = FindAnyObjectByType<PlayerIgnition>();
            if (ignition == null || !ignition.ConsumeMatch())
            {
                Debug.Log("Печь: нет спичек.");
                return false;
            }

            isLit = true;
            burnProgress = Mathf.Max(burnProgress, 0.05f);
            if (audioSource != null)
            {
                audioSource.PlayOneShot(matchStrike, 0.8f);
                audioSource.PlayOneShot(fireWhoosh, 0.55f);
            }
            Debug.Log("Печь: растоплена спичкой.");
            return true;
        }

        public void ToggleDamper()
        {
            damperOpen = damperOpen > 0.5f ? 0f : 1f;
            Debug.Log(damperOpen > 0.5f ? "Печь: вьюшка открыта." : "Печь: вьюшка закрыта.");
        }

        public void SetDoor(bool open)
        {
            doorOpen = open;
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.Latch, 0.45f);
        }

        public void CleanAsh()
        {
            ashLevel = 0f;
            Debug.Log("Печь: зольник вычищен.");
        }

        public void ToggleAshpit()
        {
            ashpitOpen = ashpitOpen > 0.5f ? 0.2f : 1f;
            Debug.Log(ashpitOpen > 0.5f ? "Печь: поддувало открыто." : "Печь: поддувало прикрыто.");
        }

        private static AudioClip CreateNoiseClip(
            string name, float duration, float decay, float gain)
        {
            const int rate = 44100;
            int count = Mathf.Max(1, Mathf.CeilToInt(duration * rate));
            var data = new float[count];
            var rng = new System.Random(7919);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float attack = Mathf.Clamp01(t / 0.01f);
                float envelope = attack * Mathf.Exp(-t / Mathf.Max(0.01f, decay));
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                data[i] = noise * envelope * gain;
            }

            var clip = AudioClip.Create(name, count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void UpdateVisuals()
        {
            if (emberLight != null)
            {
                float targetIntensity = isLit ? Mathf.Lerp(0.6f, 3.8f, heatOutput) : 0f;
                emberLight.intensity = Mathf.MoveTowards(
                    emberLight.intensity, targetIntensity, Time.deltaTime * 2f);
                emberLight.range = Mathf.Lerp(1.2f, 2.8f, heatOutput);
            }

            if (fireDoor != null)
            {
                doorProgress = Mathf.MoveTowards(
                    doorProgress,
                    doorOpen ? 1f : 0f,
                    Time.deltaTime / Mathf.Max(0.05f, doorSwingSeconds));
                float eased = Mathf.SmoothStep(0f, 1f, doorProgress);
                fireDoor.localRotation = fireDoorClosedRotation *
                    Quaternion.Euler(0f, 0f, eased * doorOpenAngle);
            }

            if (ashpitDrawer != null)
            {
                ashpitDrawer.localPosition = drawerClosedPosition +
                    Vector3.down * (drawerOpenOffset * Mathf.Clamp01(ashpitOpen));
            }

            if (damperValve != null)
            {
                damperValve.position = damperClosedPosition +
                    Vector3.back * (damperSlideOffset * Mathf.Clamp01(damperOpen));
            }
        }
    }
}
