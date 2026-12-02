using System.Collections;
using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// The final signal fire at the meteorological post. Needs the sent radio
    /// signal, a match and clear weather; after 45 seconds the helicopter comes.
    /// </summary>
    public class SignalFire : MonoBehaviour, IInteractable
    {
        [Header("Timing")]
        public float rescueSeconds = 45f;

        public Highlightable highlight;

        private bool lit;
        private TransmitterController transmitter;
        private PlayerIgnition ignition;
        private WoodHud hud;
        private AudioSource fireAudio;
        private ParticleSystem flame;
        private ParticleSystem smoke;
        private Light fireLight;

        public bool IsLit => lit;

        public bool CanInteract => !lit;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Awake()
        {
            fireAudio = gameObject.AddComponent<AudioSource>();
            fireAudio.playOnAwake = false;
            fireAudio.spatialBlend = 1f;
            fireAudio.minDistance = 1f;
            fireAudio.maxDistance = 20f;
            fireAudio.loop = true;
            fireAudio.clip = SoundBank.FireCrackle;
            fireAudio.volume = 0f;

            flame = BuildFlame();
            smoke = BuildSmoke();
            fireLight = BuildLight();
        }

        private void Start()
        {
            if (transmitter == null)
                transmitter = FindAnyObjectByType<TransmitterController>();
            if (hud == null)
                hud = FindAnyObjectByType<WoodHud>();
        }

        private ParticleSystem BuildFlame()
        {
            var go = new GameObject("SignalFlame");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.30f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 0.55f;
            main.startSpeed = 0.45f;
            main.startSize = 0.16f;
            main.startColor = new Color(1f, 0.48f, 0.12f, 0.95f);
            main.maxParticles = 80;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 26f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.12f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = ParticleKit.UnlitMaterial(
                "M_SignalFlame", new Color(1f, 0.45f, 0.10f, 0.9f));
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private ParticleSystem BuildSmoke()
        {
            var go = new GameObject("SignalSmoke");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = 2.4f;
            main.startSpeed = 0.55f;
            main.startSize = 0.30f;
            main.startColor = new Color(0.35f, 0.35f, 0.35f, 0.35f);
            main.maxParticles = 40;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.rateOverTime = 7f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 16f;
            shape.radius = 0.18f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = ParticleKit.UnlitMaterial(
                "M_SignalSmoke", new Color(0.45f, 0.45f, 0.45f, 0.45f));
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        private Light BuildLight()
        {
            var go = new GameObject("SignalFireLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.55f, 0.22f);
            light.range = 7f;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            light.enabled = false;
            return light;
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
            if (lit)
            {
                Fail("Костёр уже горит. Ждите борт.");
                return;
            }

            if (transmitter == null)
                transmitter = FindAnyObjectByType<TransmitterController>();
            ignition = source != null ? source.GetComponent<PlayerIgnition>() : null;
            if (hud == null)
                hud = FindAnyObjectByType<WoodHud>();

            if (transmitter == null || !transmitter.signalSent)
            {
                Fail("Сначала передай сигнал с метеопоста.");
                return;
            }

            if (ignition == null || ignition.matches <= 0)
            {
                Fail("Нужны спички. Коробок лежит у печи в избе.");
                return;
            }

            var clock = TimeAndWeatherSystem.Instance;
            if (clock == null || clock.State != WeatherState.Clear)
            {
                string weather = clock != null ? clock.WeatherLabel : "неизвестно";
                Fail("Нужна ясная погода: сейчас " + weather + ".");
                return;
            }

            ignition.ConsumeMatch();
            Light();
            Debug.Log("Сигнальный костёр: разожжён.");
            hud?.ShowSubtitle("Костёр горит. Ждите борт — в ясную погоду.", 4f);
            StartCoroutine(RescueRoutine());
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        private void Light()
        {
            lit = true;
            highlight?.SetHighlight(false);

            if (flame != null)
                flame.Play();
            if (smoke != null)
                smoke.Play();
            if (fireLight != null)
            {
                fireLight.enabled = true;
                fireLight.intensity = 2.4f;
            }
            if (fireAudio != null)
            {
                fireAudio.volume = 0.45f;
                fireAudio.Play();
            }
        }

        private IEnumerator RescueRoutine()
        {
            yield return new WaitForSeconds(rescueSeconds);

            var voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.spatialBlend = 0f;
            voice.PlayOneShot(SoundBank.Helicopter, 0.8f);
            hud?.ShowSubtitle("Где-то над хребтом гудит вертолёт.", 4f);
            Debug.Log("Эвакуация: слышен вертолёт.");

            yield return new WaitForSeconds(3f);

            var fade = SleepFade.Instance;
            if (fade != null)
                yield return fade.FadeTo(1f, 1.2f);

            var ending = FindAnyObjectByType<EndingScreen>();
            if (ending != null)
            {
                ending.Show(
                    "Эвакуация",
                    "Борт Ми-8 забрал Алексея с Гребня.\n\n" +
                    "Конец прототипа «КОРДОН».");
            }
            else
            {
                Debug.Log("Эвакуация: экран завершения не найден.");
            }
        }

        private void Fail(string message)
        {
            Debug.Log(message);
            hud?.ShowSubtitle(message, 3f);
        }
    }
}
