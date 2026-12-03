using System.Collections;
using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Small welded stove of the weather station. E lights it with a dry log and
    /// a match, or feeds another log. It heats the station and burns through the
    /// night while the ranger sleeps.
    /// </summary>
    public class BurzhuykaStove : MonoBehaviour, IInteractable
    {
        [Header("Heat")]
        public float maxFuelSeconds = 1800f;
        public float fuelSeconds;
        public float roomTemperature = -10f;
        public string heatMessage = "В станции теплеет.";

        public Highlightable highlight;

        public bool IsLit => lit;
        public float RoomTemperature => roomTemperature;
        public float HeatOutput => lit ? 1f : 0f;
        public float SmokeLevel => 0f;

        private bool lit;
        private bool sleeping;
        private PlayerHands hands;
        private PlayerIgnition ignition;
        private WoodHud hud;
        private AudioSource fireAudio;
        private ParticleSystem flame;
        private Light fireLight;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Awake()
        {
            fireAudio = gameObject.AddComponent<AudioSource>();
            fireAudio.playOnAwake = false;
            fireAudio.spatialBlend = 1f;
            fireAudio.minDistance = 0.5f;
            fireAudio.maxDistance = 10f;
            fireAudio.loop = true;
            fireAudio.clip = SoundBank.FireCrackle;
            fireAudio.volume = 0f;

            flame = BuildFlame();
            fireLight = BuildLight();
        }

        private void Start()
        {
            Bind();
            SyncVisuals();
        }

        private void Bind()
        {
            if (hands == null)
            {
                var player = FindAnyObjectByType<FirstPersonController>();
                if (player != null)
                {
                    hands = player.GetComponent<PlayerHands>();
                    ignition = player.GetComponent<PlayerIgnition>();
                }
            }

            if (hud == null)
                hud = FindAnyObjectByType<WoodHud>();
        }

        private void Update()
        {
            if (sleeping)
                return;

            Simulate(Time.deltaTime);
        }

        /// <summary>Run the stove forward while sleeping at the station.</summary>
        public void Simulate(float seconds)
        {
            if (seconds <= 0f)
                return;

            if (lit)
            {
                fuelSeconds = Mathf.Max(0f, fuelSeconds - seconds);
                if (fuelSeconds <= 0f)
                {
                    lit = false;
                    fireAudio.volume = 0f;
                }
            }

            float ambient = TimeAndWeatherSystem.Instance != null
                ? TimeAndWeatherSystem.Instance.AmbientTemperature
                : -15f;
            float target = lit ? 22f : ambient + 2f;
            float rate = lit ? 0.12f : 0.05f;
            roomTemperature = Mathf.MoveTowards(roomTemperature, target, seconds * rate);
            SyncVisuals();
        }

        public void SetSleeping(bool value)
        {
            sleeping = value;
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
            Bind();
            if (hands == null && source != null)
                hands = source.GetComponent<PlayerHands>();

            if (lit)
            {
                if (hands != null && hands.Has(WoodKind.DryLog))
                {
                    hands.Take(WoodKind.DryLog, 1);
                    fuelSeconds = Mathf.Min(maxFuelSeconds, fuelSeconds + 600f);
                    Debug.Log("Буржуйка: подложено сухое полено.");
                }
                else
                {
                    Fail("Буржуйка: нужно сухое полено.");
                }
                return;
            }

            if (hands == null || !hands.Has(WoodKind.DryLog))
            {
                Fail("Буржуйка: нужно сухое полено из поленницы.");
                return;
            }

            if (ignition == null || ignition.matches <= 0)
            {
                Fail("Буржуйка: нужны спички.");
                return;
            }

            hands.Take(WoodKind.DryLog, 1);
            ignition.ConsumeMatch();
            lit = true;
            fuelSeconds = Mathf.Min(maxFuelSeconds, 600f);
            roomTemperature = Mathf.Max(roomTemperature, 15f);
            SyncVisuals();
            Debug.Log("Буржуйка: растоплена.");
            hud?.ShowSubtitle(heatMessage, 3f);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        public void Restore(bool wasLit, float savedFuel, float savedRoom)
        {
            lit = wasLit && savedFuel > 0f;
            fuelSeconds = Mathf.Clamp(savedFuel, 0f, maxFuelSeconds);
            roomTemperature = savedRoom;
            SyncVisuals();
        }

        private void SyncVisuals()
        {
            if (fireAudio != null)
                fireAudio.volume = lit ? 0.32f : 0f;

            if (lit && fireAudio != null && !fireAudio.isPlaying)
                fireAudio.Play();
            if (!lit && fireAudio != null && fireAudio.isPlaying)
                fireAudio.Stop();

            if (flame != null)
            {
                if (lit && !flame.isPlaying)
                    flame.Play();
                if (!lit && flame.isPlaying)
                    flame.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (fireLight != null)
            {
                fireLight.enabled = lit;
                fireLight.intensity = lit ? 1.2f : 0f;
            }
        }

        private ParticleSystem BuildFlame()
        {
            var go = new GameObject("BurzhuykaFlame");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, -0.26f, 0.36f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.35f;
            main.startSpeed = 0.18f;
            main.startSize = 0.055f;
            main.startColor = new Color(1f, 0.48f, 0.12f, 0.9f);
            main.maxParticles = 24;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 12f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 20f;
            shape.radius = 0.03f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = ParticleKit.UnlitMaterial(
                "M_BurzhuykaFlame", new Color(1f, 0.45f, 0.10f, 0.9f));
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private Light BuildLight()
        {
            var go = new GameObject("BurzhuykaLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, -0.22f, 0.40f);

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.22f);
            light.range = 3.5f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
        }

        private void Fail(string message)
        {
            Debug.Log(message);
            hud?.ShowSubtitle(message, 3f);
        }
    }
}
