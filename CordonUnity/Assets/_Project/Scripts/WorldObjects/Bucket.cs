using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Galvanized bucket: scoop snow at the drift, set it on the stove plate,
    /// let the heat melt it, then drink. The player carries it invisibly
    /// (prototype, no rig yet) and the HUD reports the state.
    /// </summary>
    public class Bucket : MonoBehaviour, IInteractable
    {
        [Header("References")]
        public StoveController stove;
        public Transform plateAnchor;
        public Transform snowMesh;

        [Header("Tuning")]
        [Tooltip("Seconds of full-heat melting from a full bucket of snow.")]
        public float meltSeconds = 120f;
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

        public bool CanInteract => !held;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public bool HasWater => water > 0.001f;
        public bool HasSnow => snow > 0.001f;
        public bool IsHot => waterTemp >= 55f;

        private void Start()
        {
            colliders = GetComponentsInChildren<Collider>(true);
            renderers = GetComponentsInChildren<Renderer>(true);
            heightAxis = FindHeightAxis();
            SetVisible(true);
            UpdateSnowVisual();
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
            UpdateSnowVisual();
            Debug.Log("Печь: ведро на плите.");
        }

        public void AddSnow(float amount)
        {
            if (HasWater)
                return;

            snow = Mathf.Clamp01(snow + amount);
            UpdateSnowVisual();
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

            Debug.Log(IsHot
                ? "Ведро: выпил горячей воды, тепло по телу."
                : "Ведро: выпил воды.");
        }

        private void Update()
        {
            if (onPlate && stove != null)
            {
                float heat = Mathf.Clamp01(stove.HeatOutput);
                if (stove.IsLit && heat > 0.01f)
                {
                    if (HasSnow)
                    {
                        float melted = Mathf.Min(snow, heat * Time.deltaTime / meltSeconds);
                        snow -= melted;
                        water = Mathf.Min(1f, water + melted);
                    }

                    if (HasWater)
                    {
                        waterTemp = Mathf.MoveTowards(
                            waterTemp, 96f, Time.deltaTime * 4f * heat);
                    }
                }
                else
                {
                    waterTemp = Mathf.MoveTowards(waterTemp, 18f, Time.deltaTime * 0.15f);
                }
            }

            UpdateSnowVisual();
        }

        private void UpdateSnowVisual()
        {
            if (snowMesh == null)
                return;

            if (!snowMesh.gameObject.activeSelf && snow > 0.001f)
                snowMesh.gameObject.SetActive(true);

            var scale = Vector3.one;
            scale[heightAxis] = Mathf.Max(0.001f, snow);
            snowMesh.localScale = scale;

            if (snow <= 0.001f && snowMesh.gameObject.activeSelf)
                snowMesh.gameObject.SetActive(false);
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
                       "%" + (IsHot ? ", горячая" : waterTemp > 30f ? ", тёплая" : ", остыла");
            if (HasSnow)
                return "ведро: " + place + ", снег " + Mathf.RoundToInt(snow * 100f) + "%";
            return "ведро: " + place + ", пустое";
        }
    }
}
