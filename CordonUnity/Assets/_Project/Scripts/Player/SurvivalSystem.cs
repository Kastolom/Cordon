using System;
using Cordon.Core;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Satiety and thirst. No bars: low values make the body colder and slower
    /// and are cued by a growling stomach and a dry cough. Zero values knock the
    /// ranger out and drop him by the stove, like severe hypothermia.
    /// </summary>
    public class SurvivalSystem : MonoBehaviour
    {
        [Header("State")]
        [Range(0f, 1f)] public float satiety = 1f;
        [Range(0f, 1f)] public float thirst = 1f;

        [Header("Tuning")]
        [Tooltip("Seconds from a full stomach to an empty one.")]
        public float satietySeconds = 1400f;
        [Tooltip("Seconds from quenched to parched.")]
        public float thirstSeconds = 1000f;
        [Range(0f, 1f)] public float lowThreshold = 0.35f;
        public float hungerCold = 3.5f;
        public float thirstCold = 4.5f;
        public float movementPenaltyMax = 0.15f;

        [Header("Collapse")]
        public Vector3 respawnPosition = new Vector3(1.0f, 0.05f, -0.6f);
        public float respawnSatiety = 0.35f;
        public float respawnThirst = 0.35f;
        public float collapseTimeSkipHours = 1f;

        [Header("Cues")]
        public float growlMinSeconds = 45f;
        public float growlMaxSeconds = 90f;
        public float coughMinSeconds = 50f;
        public float coughMaxSeconds = 100f;

        public event Action Changed;

        private ThermoregulationSystem thermo;
        private TimeAndWeatherSystem clock;
        private AudioSource voice;
        private float nextGrowl = 40f;
        private float nextCough = 55f;

        /// <summary>0 = full, 1 = starving.</summary>
        public float Hunger01 =>
            Mathf.Clamp01((lowThreshold - satiety) / Mathf.Max(0.01f, lowThreshold));

        /// <summary>0 = quenched, 1 = parched.</summary>
        public float Thirst01 =>
            Mathf.Clamp01((lowThreshold - thirst) / Mathf.Max(0.01f, lowThreshold));

        /// <summary>Extra degrees the body feels colder.</summary>
        public float ColdPenalty => Hunger01 * hungerCold + Thirst01 * thirstCold;

        /// <summary>Fraction taken off the movement speed.</summary>
        public float MovementPenalty =>
            Mathf.Max(Hunger01, Thirst01) * movementPenaltyMax;

        public bool IsStarving => satiety <= 0.001f || thirst <= 0.001f;

        private void Awake()
        {
            thermo = GetComponent<ThermoregulationSystem>();

            voice = GetComponent<AudioSource>();
            if (voice == null)
                voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
        }

        private void Start()
        {
            clock = TimeAndWeatherSystem.Instance;
        }

        private void Update()
        {
            Simulate(Time.deltaTime);
            Cues(Time.deltaTime);
        }

        /// <summary>One step of hunger and thirst, shared by Update and sleeping.</summary>
        public void Simulate(float seconds)
        {
            if (seconds <= 0f)
                return;

            satiety = Mathf.Clamp01(
                satiety - seconds / Mathf.Max(1f, satietySeconds));
            thirst = Mathf.Clamp01(
                thirst - seconds / Mathf.Max(1f, thirstSeconds));

            if (satiety <= 0f || thirst <= 0f)
                Collapse();
        }

        public void Drink(float amount)
        {
            if (amount <= 0f)
                return;

            thirst = Mathf.Clamp01(thirst + amount);
            Changed?.Invoke();
        }

        public void Eat(float food, float water)
        {
            if (food <= 0f && water <= 0f)
                return;

            satiety = Mathf.Clamp01(satiety + food);
            thirst = Mathf.Clamp01(thirst + water);
            Changed?.Invoke();
        }

        /// <summary>Put a saved state back.</summary>
        public void Restore(float storedSatiety, float storedThirst)
        {
            satiety = Mathf.Clamp01(storedSatiety);
            thirst = Mathf.Clamp01(storedThirst);
            Changed?.Invoke();
        }

        private void Cues(float seconds)
        {
            if (voice == null)
                return;

            if (satiety < lowThreshold)
            {
                nextGrowl -= seconds;
                if (nextGrowl <= 0f)
                {
                    voice.PlayOneShot(SoundBank.StomachGrowl, 0.35f);
                    nextGrowl = UnityEngine.Random.Range(growlMinSeconds, growlMaxSeconds);
                }
            }

            if (thirst < lowThreshold)
            {
                nextCough -= seconds;
                if (nextCough <= 0f)
                {
                    voice.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
                    voice.PlayOneShot(SoundBank.DryCough, 0.30f);
                    nextCough = UnityEngine.Random.Range(coughMinSeconds, coughMaxSeconds);
                }
            }
        }

        private void Collapse()
        {
            var controller = GetComponent<CharacterController>();
            if (controller != null)
                controller.enabled = false;
            transform.position = respawnPosition;
            if (controller != null)
                controller.enabled = true;

            if (thermo != null)
                thermo.bodyTemperature = Mathf.Max(thermo.bodyTemperature, 35.5f);

            satiety = Mathf.Max(satiety, respawnSatiety);
            thirst = Mathf.Max(thirst, respawnThirst);

            if (clock != null)
                clock.AdvanceHours(collapseTimeSkipHours);

            Debug.Log(satiety > thirst
                ? "Истощение: темнота в глазах, очнулся у печи."
                : "Обезвоживание: темнота в глазах, очнулся у печи.");

            var hud = FindAnyObjectByType<WoodHud>();
            if (hud != null)
                hud.ShowSubtitle("Темнота. Очнулся у печи — истощение", 6f);
        }
    }
}
