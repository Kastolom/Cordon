using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Diesel generator of the meteorological post. The ranger needs the drive
    /// belt, the glow plug and fuel; E starts or stops it. The flywheel spins
    /// while it runs, and the state is kept in the save slot.
    /// </summary>
    public class GeneratorController : MonoBehaviour, IInteractable
    {
        [Header("Parts")]
        public float maxFuelSeconds = 1800f;
        public float fuelSeconds = 1800f;

        [Header("Visuals")]
        public Transform flywheel;
        public float flywheelDegreesPerSecond = 520f;

        public Highlightable highlight;

        public bool IsRunning => running;
        public float FuelSeconds => fuelSeconds;

        private bool running;
        private MeteoParts parts;
        private WoodHud hud;
        private AudioSource oneShot;
        private AudioSource hum;
        private Light indicator;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Awake()
        {
            oneShot = gameObject.AddComponent<AudioSource>();
            oneShot.playOnAwake = false;
            oneShot.spatialBlend = 1f;
            oneShot.minDistance = 1f;
            oneShot.maxDistance = 28f;
            oneShot.rolloffMode = AudioRolloffMode.Linear;
            oneShot.volume = 0.8f;

            var humGo = new GameObject("GeneratorHum");
            humGo.transform.SetParent(transform, false);
            hum = humGo.AddComponent<AudioSource>();
            hum.playOnAwake = false;
            hum.spatialBlend = 1f;
            hum.minDistance = 1f;
            hum.maxDistance = 28f;
            hum.rolloffMode = AudioRolloffMode.Linear;
            hum.loop = true;
            hum.volume = 0f;
            hum.clip = SoundBank.GeneratorHum;

            var lightGo = new GameObject("GeneratorLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.30f, 0.55f);
            indicator = lightGo.AddComponent<Light>();
            indicator.type = LightType.Point;
            indicator.color = new Color(1f, 0.62f, 0.24f);
            indicator.range = 2.2f;
            indicator.intensity = 0f;
            indicator.shadows = LightShadows.None;
            indicator.enabled = false;
        }

        private void Start()
        {
            BindPlayer();
            hum.Play();
            if (running)
                SetRunning(true, false);
        }

        private void BindPlayer()
        {
            if (parts == null)
            {
                var player = FindAnyObjectByType<FirstPersonController>();
                if (player != null)
                    parts = player.GetComponent<MeteoParts>();
            }

            if (hud == null)
                hud = FindAnyObjectByType<WoodHud>();
        }

        private void Update()
        {
            if (!running)
                return;

            fuelSeconds = Mathf.Max(0f, fuelSeconds - Time.deltaTime);
            if (fuelSeconds <= 0f)
            {
                SetRunning(false, true);
                Debug.Log("Генератор: топливо кончилось.");
                hud?.ShowSubtitle("Генератор заглох: топливо кончилось.", 3f);
                return;
            }

            if (flywheel != null)
                flywheel.Rotate(Vector3.right, flywheelDegreesPerSecond * Time.deltaTime, Space.Self);

            if (indicator != null)
                indicator.intensity = 0.42f + 0.10f * Mathf.Sin(Time.time * 9f);

            hum.volume = 0.34f;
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
            BindPlayer();
            if (running)
            {
                SetRunning(false, true);
                Debug.Log("Генератор: остановлен.");
                return;
            }

            TryStart();
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        private void TryStart()
        {
            if (parts == null)
            {
                Debug.Log("Генератор: нет доступа к деталям.");
                return;
            }

            string missing = "";
            if (!parts.driveBelt)
                missing += "ремень ";
            if (!parts.glowPlug)
                missing += "свеча ";
            if (!parts.fuel)
                missing += "солярка ";

            if (missing.Length > 0)
            {
                missing = missing.Trim();
                Debug.Log("Генератор: нужно " + missing + ".");
                hud?.ShowSubtitle("Генератор: нужно " + missing + ".", 3f);
                return;
            }

            if (fuelSeconds <= 0f)
            {
                Debug.Log("Генератор: бак пуст.");
                hud?.ShowSubtitle("Генератор: бак пуст.", 3f);
                return;
            }

            SetRunning(true, true);
            Debug.Log("Генератор: запущен.");
            hud?.ShowSubtitle("Генератор работает. Передатчик ещё не подключён.", 4f);
        }

        private void SetRunning(bool value, bool withSound)
        {
            running = value;

            if (hum != null)
                hum.volume = value ? 0.34f : 0f;

            if (indicator != null)
            {
                indicator.enabled = value;
                indicator.intensity = value ? 0.5f : 0f;
            }

            if (!withSound)
                return;

            if (oneShot != null)
                oneShot.PlayOneShot(value ? SoundBank.GeneratorStart : SoundBank.GeneratorStop, 0.8f);
        }

        /// <summary>Restore the saved state after loading.</summary>
        public void Restore(bool wasRunning, float savedFuel)
        {
            BindPlayer();
            fuelSeconds = Mathf.Clamp(savedFuel, 0f, maxFuelSeconds);

            bool canRun = parts != null && parts.driveBelt && parts.glowPlug && parts.fuel;
            SetRunning(wasRunning && canRun && fuelSeconds > 0f, false);

            if (wasRunning && !canRun)
                Debug.Log("Генератор: сохранённый запуск не восстановлен — не хватает деталей.");
        }

        public string Describe()
        {
            if (running)
                return "работает · " + Mathf.CeilToInt(fuelSeconds / 60f) + " мин";

            if (parts != null && (!parts.driveBelt || !parts.glowPlug || !parts.fuel))
                return "стоит · не хватает деталей";

            return "стоит";
        }
    }
}
