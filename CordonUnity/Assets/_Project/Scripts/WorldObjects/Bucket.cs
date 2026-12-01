using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Galvanized bucket: scoop snow at the drift, set it on the stove plate,
    /// let the heat melt it, then drink. On a hot plate the water boils away.
    /// The player carries it invisibly (prototype, no rig yet).
    /// </summary>
    public class Bucket : MonoBehaviour, IInteractable, ISecondaryInteractable
    {
        [Header("References")]
        public StoveController stove;
        public Transform plateAnchor;
        public Transform snowMesh;
        public Transform waterMesh;

        [Header("Tuning")]
        [Tooltip("Seconds of full-heat melting from a full bucket of snow.")]
        public float meltSeconds = 120f;
        [Tooltip("Seconds of full-heat boiling until a full bucket is gone.")]
        public float boilSeconds = 720f;
        [Tooltip("Water drunk per sip, 1 = full bucket.")]
        public float drinkPortion = 0.34f;

        [Header("State")]
        [Range(0f, 1f)] public float snow;
        [Range(0f, 1f)] public float water;
        public float waterTemp = 18f;
        public bool held;
        public bool onPlate;

        private Collider[] colliders;
        private Renderer[] renderers;
        private int heightAxis = 1;
        private Vector3 snowBaseLocal;
        private float snowHeight = 0.23f;
        private AudioSource audioSource;

        public bool CanInteract => !held;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        /// <summary>The bucket can be picked up with R when it is not in hand.</summary>
        public bool CanSecondary => !held;

        public bool HasWater => water > 0.001f;
        public bool HasSnow => snow > 0.001f;
        public bool IsHot => waterTemp >= 55f;
        public bool IsBoiling =>
            onPlate && !HasSnow && HasWater && stove != null &&
            stove.IsLit && waterTemp >= 90f;

        private void Start()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.4f;
            audioSource.maxDistance = 7f;

            colliders = GetComponentsInChildren<Collider>(true);
            renderers = GetComponentsInChildren<Renderer>(true);
            heightAxis = FindHeightAxis();
            if (snowMesh != null)
            {
                snowBaseLocal = snowMesh.localPosition;
                snowHeight = MeasureHeight(snowMesh);
            }
            SetVisible(true);
            UpdateContents();
        }

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(InteractionSystem source)
        {
            if (held)
                return;

            if (onPlate && HasWater)
            {
                Drink(source);
                return;
            }

            PickUp();
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        /// <summary>
        /// R takes the bucket even when it stands on the plate with water, so it
        /// can be carried to the pot; E keeps drinking from the plate.
        /// </summary>
        public void SecondaryInteract(InteractionSystem source)
        {
            if (held)
                return;

            PickUp();
        }

        public void PickUp()
        {
            held = true;
            onPlate = false;
            SetVisible(false);
            Debug.Log("Ведро: взял в руки.");
        }

        public void PlaceOnPlate()
        {
            if (plateAnchor == null)
                return;

            held = false;
            onPlate = true;
            transform.position = plateAnchor.position;
            SetVisible(true);
            UpdateContents();
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.MetalClang, 0.45f);
            Debug.Log("Печь: ведро на плите.");
        }

        public void AddSnow(float amount)
        {
            if (HasWater)
                return;

            snow = Mathf.Clamp01(snow + amount);
            UpdateContents();
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.WaterScoop, 0.70f);
        }

        private void Drink(InteractionSystem source)
        {
            float portion = Mathf.Min(drinkPortion, water);
            water = Mathf.Max(0f, water - portion);

            var thermo = source != null
                ? source.GetComponent<ThermoregulationSystem>()
                : null;
            if (thermo != null)
            {
                thermo.bodyTemperature =
                    Mathf.Clamp(thermo.bodyTemperature + 0.35f, 0f, 42f);
                thermo.handNumbness = Mathf.Clamp01(thermo.handNumbness - 0.2f);
            }

            var survival = source != null ? source.GetComponent<SurvivalSystem>() : null;
            survival?.Drink(portion);

            Debug.Log(IsHot
                ? "Ведро: выпил горячей воды, тепло по телу."
                : "Ведро: выпил воды.");
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.WaterDrink, 0.60f);
        }

        private void Update()
        {
            Simulate(Time.deltaTime);
            UpdateContents();
        }

        /// <summary>Melt, boil and cool step, shared by Update and sleeping.</summary>
        public void Simulate(float seconds)
        {
            if (!onPlate || stove == null || seconds <= 0f)
                return;

            float heat = Mathf.Clamp01(stove.HeatOutput);
            if (stove.IsLit && heat > 0.01f)
            {
                if (HasSnow)
                {
                    float melted = Mathf.Min(snow, heat * seconds / meltSeconds);
                    snow -= melted;
                    water = Mathf.Min(1f, water + melted);
                }
                else if (HasWater && waterTemp >= 90f)
                {
                    // Full melt on a hot plate: the water boils away.
                    water = Mathf.Max(0f, water - heat * seconds / boilSeconds);
                }

                if (HasWater)
                {
                    waterTemp = Mathf.MoveTowards(
                        waterTemp, 96f, seconds * 4f * heat);
                }
            }
            else
            {
                waterTemp = Mathf.MoveTowards(waterTemp, 18f, seconds * 0.15f);
            }
        }

        /// <summary>Put the saved bucket back: contents, temperature and place.</summary>
        public void Restore(float snowAmount, float waterAmount, float temperature, bool onPlateNow)
        {
            snow = Mathf.Clamp01(snowAmount);
            water = Mathf.Clamp01(waterAmount);
            waterTemp = temperature;
            held = false;

            if (onPlateNow && plateAnchor != null)
            {
                PlaceOnPlate();
                return;
            }

            onPlate = false;
            SetVisible(true);
            UpdateContents();
        }

        private void UpdateContents()
        {
            if (snowMesh != null)
            {
                // Snow melts from above: it shrinks and rides up on the water.
                var scale = Vector3.one;
                scale[heightAxis] = Mathf.Max(0.001f, snow);
                snowMesh.localScale = scale;
                Vector3 upLocal = transform.InverseTransformDirection(Vector3.up);
                snowMesh.localPosition =
                    snowBaseLocal + upLocal * (Mathf.Clamp01(water) * snowHeight);

                bool show = snow > 0.001f;
                if (snowMesh.gameObject.activeSelf != show)
                    snowMesh.gameObject.SetActive(show);
            }

            if (waterMesh != null)
            {
                var scale = Vector3.one;
                scale[heightAxis] = Mathf.Max(0.001f, water);
                waterMesh.localScale = scale;

                bool show = water > 0.001f;
                if (waterMesh.gameObject.activeSelf != show)
                    waterMesh.gameObject.SetActive(show);
            }
        }

        private static float MeasureHeight(Transform target)
        {
            var found = target.GetComponentsInChildren<Renderer>(true);
            if (found.Length == 0)
                return 0.23f;

            var bounds = found[0].bounds;
            for (int i = 1; i < found.Length; i++)
                bounds.Encapsulate(found[i].bounds);
            return Mathf.Max(0.01f, bounds.size.y);
        }

        private int FindHeightAxis()
        {
            if (snowMesh == null)
                return 1;

            float[] dots =
            {
                Mathf.Abs(Vector3.Dot(snowMesh.TransformDirection(Vector3.right), Vector3.up)),
                Mathf.Abs(Vector3.Dot(snowMesh.TransformDirection(Vector3.up), Vector3.up)),
                Mathf.Abs(Vector3.Dot(snowMesh.TransformDirection(Vector3.forward), Vector3.up)),
            };

            int best = 0;
            for (int i = 1; i < dots.Length; i++)
                if (dots[i] > dots[best])
                    best = i;
            return best;
        }

        private void SetVisible(bool visible)
        {
            if (renderers != null)
                foreach (var r in renderers)
                    if (r != null)
                        r.enabled = visible;

            if (colliders != null)
                foreach (var c in colliders)
                    if (c != null)
                        c.enabled = visible;
        }

        /// <summary>Short line for the debug HUD.</summary>
        public string Describe()
        {
            if (held)
            {
                if (HasWater)
                    return "ведро: в руках, вода " + Mathf.RoundToInt(water * 100f) + "%";
                return HasSnow
                    ? "ведро: в руках, снег " + Mathf.RoundToInt(snow * 100f) + "%"
                    : "ведро: в руках, пустое";
            }

            string place = onPlate ? "на плите" : "у печи";
            if (HasWater)
                return "ведро: " + place + ", вода " + Mathf.RoundToInt(water * 100f) +
                       "%" + (IsBoiling
                           ? ", кипит"
                           : IsHot ? ", горячая" : waterTemp > 30f ? ", тёплая" : ", остыла");
            if (HasSnow)
                return "ведро: " + place + ", снег " + Mathf.RoundToInt(snow * 100f) + "%";
            return "ведро: " + place + ", пустое";
        }
    }
}
