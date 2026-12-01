using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Kerosene hurricane lamp: E lights it with a match, E again puts it out.
    /// The fuel burns down; an empty lamp cannot be lit until it is refilled
    /// from the canister.
    /// </summary>
    public class KeroseneLamp : MonoBehaviour, IInteractable
    {
        [Header("References")]
        public Light flameLight;
        public Transform flame;
        public Renderer body;

        [Header("Fuel")]
        [Range(0f, 1f)] public float fuel = 1f;
        [Tooltip("Seconds a full tank burns.")]
        public float burnSeconds = 300f;
        public bool lit;

        [Header("Light")]
        public float baseIntensity = 1.35f;
        public float flickerAmount = 0.14f;
        public Color litColor = new Color(1f, 0.76f, 0.48f);

        private Material glassMaterial;
        private float seed;
        private Vector3 flameBase = Vector3.one;
        private AudioSource audioSource;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Start()
        {
            seed = Random.value * 10f;
            if (flame != null)
                flameBase = flame.localScale;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.4f;
            audioSource.maxDistance = 6f;

            ApplyState();
        }

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(InteractionSystem source)
        {
            if (lit)
            {
                Extinguish();
                return;
            }

            if (fuel <= 0.01f)
            {
                Debug.Log("Лампа: бак пуст, нужна заправка.");
                return;
            }

            var ignition = source != null ? source.GetComponent<PlayerIgnition>() : null;
            if (ignition == null || !ignition.ConsumeMatch())
            {
                Debug.Log("Лампа: нет спичек.");
                return;
            }

            lit = true;
            ApplyState();
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.LampPop, 0.45f);
            Debug.Log("Лампа: зажжена, топливо " + Mathf.RoundToInt(fuel * 100f) + "%.");
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        public void Refuel(float amount)
        {
            fuel = Mathf.Clamp01(fuel + amount);
            ApplyState();
            Debug.Log("Лампа: заправлена, топливо " + Mathf.RoundToInt(fuel * 100f) + "%.");
        }

        private void Extinguish()
        {
            lit = false;
            ApplyState();
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.Latch, 0.30f);
            Debug.Log("Лампа: погашена.");
        }

        private void Update()
        {
            if (!lit)
                return;

            Simulate(Time.deltaTime);
            if (!lit)
                return;

            if (flameLight != null)
            {
                float noise = Mathf.PerlinNoise(Time.time * 8f, seed);
                flameLight.intensity = baseIntensity *
                                       (1f - flickerAmount + flickerAmount * noise);
            }

            if (flame != null)
            {
                float pulse = 0.9f + 0.2f * Mathf.PerlinNoise(seed, Time.time * 7f);
                flame.localScale = flameBase * pulse;
            }
        }

        /// <summary>Fuel step, shared by Update and the sleep simulation.</summary>
        public void Simulate(float seconds)
        {
            if (!lit || seconds <= 0f)
                return;

            fuel -= seconds / Mathf.Max(1f, burnSeconds);
            if (fuel <= 0f)
            {
                fuel = 0f;
                lit = false;
                ApplyState();
                Debug.Log("Лампа: топливо кончилось.");
            }
        }

        /// <summary>Put the saved lamp back: burning state and fuel level.</summary>
        public void Restore(bool burning, float amount)
        {
            fuel = Mathf.Clamp01(amount);
            lit = burning && fuel > 0.01f;
            ApplyState();
        }

        private void ApplyState()
        {
            if (flameLight != null)
            {
                flameLight.enabled = lit;
                flameLight.intensity = lit ? baseIntensity : 0f;
                flameLight.color = litColor;
            }

            if (flame != null)
                flame.gameObject.SetActive(lit);
        }

        /// <summary>Short line for the debug HUD.</summary>
        public string Describe()
        {
            string state = lit ? "горит" : "погашена";
            if (fuel <= 0.01f)
                return "лампа: пусто";
            return "лампа: " + state + " · " + Mathf.RoundToInt(fuel * 100f) + "%";
        }
    }
}
