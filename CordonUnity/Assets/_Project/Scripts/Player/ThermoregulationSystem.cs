using System.Linq;
using Cordon.Core;
using Cordon.WorldObjects;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cordon.Player
{
    /// <summary>
    /// Minimal thermoregulation for the cabin prototype.
    /// Body temperature, sweat, hand numbness and frost/smoke post-processing.
    /// All feedback is diegetic: no bars, no numbers on screen.
    /// </summary>
    public class ThermoregulationSystem : MonoBehaviour
    {
        [Header("State")]
        public float bodyTemperature = 36.6f;
        [Range(0f, 1f)] public float handNumbness;
        [Range(0f, 1f)] public float sweatLevel;
        [Range(0f, 1f)] public float frostIntensity;
        [Range(0f, 1f)] public float smokeIrritation;

        [Header("References")]
        public TimeAndWeatherSystem weather;
        public FirstPersonController movement;
        public StoveController indoorStove;
        public BurzhuykaStove indoorBurzhuyka;
        public SurvivalSystem survival;
        public Volume postProcessVolume;

        [Header("Tuning")]
        public float baseCoreTemperature = 36.6f;
        public float comfortAirTemperature = 20f;
        public float coolingPerDegree = 0.06f;
        public float windCooling = 0.06f;
        public float bodyTempRate = 0.06f;
        [Tooltip("Below this core temperature the body loses heat faster (hypothermia spiral).")]
        public float spiralTemperature = 35f;
        public float spiralGain = 0.6f;
        public float sweatGain = 0.08f;
        public float sweatLoss = 0.04f;
        public float numbnessRate = 0.12f;
        public float numbnessRecovery = 0.25f;

        [Header("Cold failure")]
        [Tooltip("Below this body temperature movement slows down and the camera shivers.")]
        public float slowTemperature = 34.5f;
        [Tooltip("Below this the ranger blacks out and wakes up by the stove.")]
        public float collapseTemperature = 33f;
        public float respawnTemperature = 35.5f;
        public Vector3 respawnPosition = new Vector3(1.0f, 0.05f, -0.6f);
        public float collapseTimeSkipHours = 1f;

        [Header("Wounds")]
        [Tooltip("A wolf bite drops the core temperature and makes the hands shake.")]
        public float biteTemperatureDrop = 1.2f;
        [Tooltip("Seconds without a new bite before the wound count resets.")]
        public float biteRecoverySeconds = 120f;
        [Range(0f, 1f)] public float shock;
        public int wounds;

        private bool recovering;
        private float lastBiteTime = -999f;

        public float HandNumbness => handNumbness;
        public float BodyTemperature => bodyTemperature;
        public float FrostIntensity => frostIntensity;
        public float SmokeIrritation => smokeIrritation;
        public int Wounds => wounds;

        private Vignette vignette;
        private ColorAdjustments colorAdjustments;
        private float nextCough;
        private float nextColdWarning;

        private void Awake()
        {
            if (movement == null)
                movement = GetComponent<FirstPersonController>();
            if (postProcessVolume != null && postProcessVolume.sharedProfile != null)
            {
                vignette = postProcessVolume.sharedProfile.components
                    .OfType<Vignette>().FirstOrDefault();
                colorAdjustments = postProcessVolume.sharedProfile.components
                    .OfType<ColorAdjustments>().FirstOrDefault();
            }
        }

        private void Start()
        {
            if (weather == null)
                weather = TimeAndWeatherSystem.Instance;
            if (weather == null)
                weather = FindAnyObjectByType<TimeAndWeatherSystem>();
        }

        public void SetIndoor(StoveController stove)
        {
            indoorStove = stove;
            indoorBurzhuyka = null;
            Debug.Log(stove != null
                ? "Терморегуляция: игрок в избе."
                : "Терморегуляция: игрок на улице.");
        }

        public void SetIndoor(BurzhuykaStove stove)
        {
            indoorStove = null;
            indoorBurzhuyka = stove;
            Debug.Log(stove != null
                ? "Терморегуляция: игрок в станции."
                : "Терморегуляция: игрок на улице.");
        }

        private void Update()
        {
            float ambient = indoorBurzhuyka != null
                ? indoorBurzhuyka.RoomTemperature
                : indoorStove != null
                    ? indoorStove.RoomTemperature
                    : weather != null ? weather.ambientTemperature : -15f;
            float wind = indoorBurzhuyka != null || indoorStove != null
                ? 0f
                : weather != null ? weather.windSpeed : 0f;

            float target = baseCoreTemperature +
                           (ambient - comfortAirTemperature) * coolingPerDegree -
                           wind * windCooling -
                           sweatLevel * 1.5f;

            // Hunger and thirst make the same air feel colder.
            if (survival != null)
                target -= survival.ColdPenalty;

            // Once the core is low the body cannot hold heat: the spiral makes
            // a cold night without a fire genuinely dangerous.
            if (bodyTemperature < spiralTemperature)
                target -= (spiralTemperature - bodyTemperature) * spiralGain;

            bodyTemperature = Mathf.MoveTowards(
                bodyTemperature, target, bodyTempRate * Time.deltaTime);

            if (movement != null && movement.IsRunning && ambient > 10f)
                sweatLevel += sweatGain * Time.deltaTime;
            else
                sweatLevel -= sweatLoss * Time.deltaTime;
            sweatLevel = Mathf.Clamp01(sweatLevel);

            float cold = Mathf.InverseLerp(5f, -20f, ambient);
            if ((indoorStove != null && indoorStove.HeatOutput > 0.2f) ||
                (indoorBurzhuyka != null && indoorBurzhuyka.HeatOutput > 0.2f))
                cold *= 0.25f;

            handNumbness = Mathf.MoveTowards(
                handNumbness, cold,
                (cold > handNumbness ? numbnessRate : numbnessRecovery) * Time.deltaTime);

            shock = Mathf.MoveTowards(shock, 0f, Time.deltaTime * 0.35f);
            if (wounds > 0 && Time.time - lastBiteTime > biteRecoverySeconds)
                wounds = 0;

            frostIntensity = Mathf.Clamp01(
                Mathf.InverseLerp(baseCoreTemperature, 34.8f, bodyTemperature) +
                wind * 0.01f);

            smokeIrritation = indoorStove != null ? indoorStove.SmokeLevel : 0f;

            ApplyColdFailure();
            UpdatePostProcessing();
            ReportState();
        }

        private void ApplyColdFailure()
        {
            float coldness = Mathf.InverseLerp(
                slowTemperature, collapseTemperature, bodyTemperature);

            if (movement != null)
            {
                float penalty = survival != null ? survival.MovementPenalty : 0f;
                movement.speedMultiplier = Mathf.Lerp(1f, 0.55f, coldness) * (1f - penalty);
                movement.shiver = Mathf.Max(coldness, shock);
            }

            if (!recovering && bodyTemperature <= collapseTemperature)
                Collapse();
        }

        /// <summary>Wolf bite: shock, a chunk of core heat and a step towards collapse.</summary>
        public void BiteWound()
        {
            lastBiteTime = Time.time;
            wounds++;
            bodyTemperature = Mathf.Max(
                collapseTemperature + 0.1f, bodyTemperature - biteTemperatureDrop);
            handNumbness = Mathf.Min(1f, handNumbness + 0.15f);
            shock = 1f;

            if (wounds >= 3)
            {
                wounds = 0;
                Collapse();
                Debug.Log("Волк: егерь потерял сознание от укусов.");
            }
            else
            {
                Debug.Log("Волк: укус, тело теряет тепло.");
            }
        }

        private void Collapse()
        {
            recovering = true;
            wounds = 0;
            shock = 0f;

            var controller = GetComponent<CharacterController>();
            if (controller != null)
                controller.enabled = false;
            transform.position = respawnPosition;
            if (controller != null)
                controller.enabled = true;

            bodyTemperature = respawnTemperature;
            handNumbness = Mathf.Min(handNumbness, 0.35f);
            sweatLevel = 0f;
            if (weather != null)
                weather.AdvanceHours(collapseTimeSkipHours);

            Debug.Log("Переохлаждение: егерь очнулся у печи, прошёл час.");
            recovering = false;
        }

        private void UpdatePostProcessing()
        {
            if (vignette != null)
            {
                vignette.intensity.value = Mathf.Clamp01(
                    frostIntensity * 0.55f + smokeIrritation * 0.30f);
                vignette.color.value = Color.Lerp(
                    new Color(0.55f, 0.75f, 1f),
                    new Color(0.25f, 0.22f, 0.20f),
                    smokeIrritation);
            }

            if (colorAdjustments != null)
            {
                colorAdjustments.saturation.value =
                    -frostIntensity * 35f - smokeIrritation * 25f;
                colorAdjustments.postExposure.value = -smokeIrritation * 1.5f;
            }
        }

        private void ReportState()
        {
            if (smokeIrritation > 0.55f && Time.time >= nextCough)
            {
                Debug.Log("Кашель: в избе накапливается угарный дым.");
                nextCough = Time.time + 5f;
            }

            if (bodyTemperature < 35f && Time.time >= nextColdWarning)
            {
                Debug.Log("Сильное переохлаждение: руки немеют, движения замедляются.");
                nextColdWarning = Time.time + 10f;
            }
        }
    }
}
