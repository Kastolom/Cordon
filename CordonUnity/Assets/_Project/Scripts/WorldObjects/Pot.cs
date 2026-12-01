using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Cast-iron pot on the right burner. Water is poured from the carried
    /// bucket, grain comes from the sack, and a hot stove turns the two into
    /// porridge in ninety seconds. The lid opens when the food is ready.
    /// </summary>
    public class Pot : MonoBehaviour, IInteractable
    {
        [Header("References")]
        public StoveController stove;
        public Bucket bucket;
        public Transform lid;
        public Highlightable highlight;

        [Header("Contents")]
        [Range(0f, 1f)] public float water;
        [Range(0f, 1f)] public float grain;
        public bool porridge;
        [Range(0f, 1f)] public float cookProgress;

        [Header("Tuning")]
        public float cookSeconds = 90f;
        public float pourAmount = 0.5f;
        public float satietyGain = 0.75f;
        public float thirstGain = 0.15f;
        public float warmth = 0.35f;
        public float lidOpenAngle = 65f;

        private AudioSource audioSource;
        private AudioSource boilSource;
        private float lidAmount;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public bool IsHot =>
            stove != null && stove.IsLit && stove.HeatOutput > 0.15f;

        public bool IsCooking => !porridge && water > 0.01f && grain > 0.01f && IsHot;

        public float SecondsLeft =>
            Mathf.Max(0f, (1f - cookProgress) * cookSeconds);

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.4f;
            audioSource.maxDistance = 7f;

            boilSource = gameObject.AddComponent<AudioSource>();
            boilSource.playOnAwake = false;
            boilSource.loop = true;
            boilSource.spatialBlend = 1f;
            boilSource.minDistance = 0.4f;
            boilSource.maxDistance = 7f;
            boilSource.clip = SoundBank.Cooking;
            boilSource.volume = 0f;
            boilSource.Play();
        }

        private void Update()
        {
            Simulate(Time.deltaTime);

            float target = IsCooking ? 0.30f : 0f;
            if (boilSource != null)
                boilSource.volume = Mathf.MoveTowards(
                    boilSource.volume, target, Time.deltaTime * 0.6f);

            float lidTarget = porridge ? 1f : 0f;
            lidAmount = Mathf.MoveTowards(lidAmount, lidTarget, Time.deltaTime * 2.5f);
            ApplyLid();
        }

        /// <summary>Cooking step, shared by Update and the sleep simulation.</summary>
        public void Simulate(float seconds)
        {
            if (seconds <= 0f || porridge)
                return;

            if (!IsCooking)
                return;

            cookProgress = Mathf.Clamp01(cookProgress + seconds / Mathf.Max(1f, cookSeconds));
            if (cookProgress >= 1f)
            {
                cookProgress = 1f;
                porridge = true;
                Debug.Log("Котелок: каша готова.");
            }
        }

        public void OnFocusEnter()
        {
            highlight?.SetHighlight(true);
        }

        public void OnFocusExit()
        {
            highlight?.SetHighlight(false);
        }

        public void Interact(InteractionSystem source)
        {
            if (source == null)
                return;

            if (porridge)
            {
                Eat(source);
                return;
            }

            if (water <= 0.01f)
            {
                PourWater();
                return;
            }

            if (grain <= 0.01f)
            {
                AddGrain(source);
                return;
            }

            if (!IsHot)
            {
                Debug.Log(stove != null && stove.IsLit
                    ? "Котелок: печь ещё не прогрелась."
                    : "Котелок: печь не растоплена — каша не сварится.");
                return;
            }

            Debug.Log("Котелок: каша варится, ещё " +
                      Mathf.CeilToInt(SecondsLeft) + " с.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        public string Describe()
        {
            if (porridge)
                return "Котелок: каша готова — E съесть";

            if (water <= 0.01f)
                return "Котелок: пуст — нужна вода из ведра";

            if (grain <= 0.01f)
                return "Котелок: вода — нужна горсть крупы";

            if (IsHot)
                return "Котелок: каша варится, ещё " +
                       Mathf.CeilToInt(SecondsLeft) + " с";

            return "Котелок: вода и крупа — растопите печь";
        }

        /// <summary>Put the saved pot back.</summary>
        public void Restore(float storedWater, float storedGrain, bool ready, float progress)
        {
            water = Mathf.Clamp01(storedWater);
            grain = Mathf.Clamp01(storedGrain);
            porridge = ready;
            cookProgress = Mathf.Clamp01(progress);
            lidAmount = porridge ? 1f : 0f;
            ApplyLid();
        }

        private void PourWater()
        {
            if (bucket == null || !bucket.held || bucket.water < 0.2f)
            {
                Debug.Log("Котелок: нужна вода — наберите в ведро и возьмите его в руки.");
                return;
            }

            float poured = Mathf.Min(pourAmount, bucket.water);
            bucket.water -= poured;
            water = Mathf.Clamp01(water + poured);

            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.WaterPour, 0.70f);

            Debug.Log("Котелок: налил воды.");
        }

        private void AddGrain(InteractionSystem source)
        {
            var hands = source.GetComponent<PlayerHands>();
            if (hands == null || !hands.TakeGrain(1))
            {
                Debug.Log("Котелок: нужна крупа — возьмите горсть из мешка.");
                return;
            }

            grain = 1f;
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.GrainRustle, 0.55f);

            Debug.Log("Котелок: засыпал горсть крупы.");
        }

        private void Eat(InteractionSystem source)
        {
            var survival = source.GetComponent<SurvivalSystem>();
            survival?.Eat(satietyGain, thirstGain);

            var thermo = source.GetComponent<ThermoregulationSystem>();
            if (thermo != null)
                thermo.bodyTemperature = Mathf.Clamp(
                    thermo.bodyTemperature + warmth, 0f, 42f);

            if (audioSource != null)
            {
                audioSource.PlayOneShot(SoundBank.WaterDrink, 0.45f);
                audioSource.PlayOneShot(SoundBank.Eat, 0.55f);
            }

            Debug.Log("Котелок: съел кашу, сытость +" +
                      Mathf.RoundToInt(satietyGain * 100f) + "%.");

            porridge = false;
            water = 0f;
            grain = 0f;
            cookProgress = 0f;
        }

        private void ApplyLid()
        {
            if (lid == null)
                return;

            lid.localRotation = Quaternion.Euler(lidOpenAngle * lidAmount, 0f, 0f);
        }
    }
}
