using Cordon.Core;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Layered snowfall around the player, driven by the weather system.
    /// Four particle layers make the states read differently: slow thick flakes,
    /// a close camera veil, low fast spindrift and sleet. The particles live in
    /// world space inside boxes that follow the player, so walking does not drag
    /// the flakes along. Indoors every layer stops and clears.
    /// </summary>
    public class Snowfall : MonoBehaviour
    {
        public TimeAndWeatherSystem weather;
        [Tooltip("Height of the eye above the player origin, used by the close veil.")]
        public float eyeHeight = 1.65f;

        private sealed class Layer
        {
            public ParticleSystem system;
            public ParticleSystem.MainModule main;
            public ParticleSystem.EmissionModule emission;
            public ParticleSystem.VelocityOverLifetimeModule velocity;
            public ParticleSystem.ShapeModule shape;
            public ParticleSystemRenderer renderer;
            public Transform transform;
        }

        private struct StateLook
        {
            public float skyRate;
            public float skySizeMin;
            public float skySizeMax;
            public float skyLifeMin;
            public float skyLifeMax;
            public float fall;
            public float drift;
            public Vector3 box;
            public float veilRate;
            public float spindriftRate;
            public float sleetRate;
            public float fogRate;
        }

        private Layer sky;
        private Layer veil;
        private Layer spindrift;
        private Layer sleet;
        private Layer fogBanks;
        private ThermoregulationSystem thermo;
        private WeatherState lastState = (WeatherState)(-1);
        private bool lastInside;
        private StateLook look;

        private void Awake()
        {
            thermo = GetComponent<ThermoregulationSystem>();

            sky = CreateLayer(
                "SnowSky", new Vector3(18f, 12f, 18f), 7000,
                ParticleSystemRenderMode.Billboard,
                new Color(0.95f, 0.97f, 1f, 0.90f), 0.50f,
                0.02f, 0.05f, 8f, 12f, 1f);

            veil = CreateLayer(
                "SnowVeil", new Vector3(6f, 6f, 6f), 1200,
                ParticleSystemRenderMode.Billboard,
                new Color(0.95f, 0.97f, 1f, 0.55f), 0.50f,
                0.06f, 0.16f, 1.8f, 3f, 1f);

            spindrift = CreateLayer(
                "SnowSpindrift", new Vector3(22f, 1.6f, 22f), 4000,
                ParticleSystemRenderMode.Stretch,
                new Color(0.86f, 0.90f, 0.96f, 0.55f), 0.35f,
                0.04f, 0.09f, 2.5f, 4f, 4f);

            sleet = CreateLayer(
                "SnowSleet", new Vector3(18f, 12f, 18f), 1200,
                ParticleSystemRenderMode.Stretch,
                new Color(0.80f, 0.86f, 0.94f, 0.40f), 0.18f,
                0.012f, 0.024f, 1f, 1.8f, 4f);

            fogBanks = CreateLayer(
                "SnowFogBanks", new Vector3(20f, 3f, 20f), 14,
                ParticleSystemRenderMode.Billboard,
                new Color(0.74f, 0.78f, 0.84f, 0.045f), 14f,
                5f, 10f, 30f, 50f, 1f);
        }

        private void Start()
        {
            if (weather == null)
                weather = TimeAndWeatherSystem.Instance;
        }

        private void Update()
        {
            if (weather == null)
                weather = TimeAndWeatherSystem.Instance;
            if (weather == null || sky == null)
                return;

            if (weather.State != lastState)
            {
                lastState = weather.State;
                look = Look(lastState);
                ApplySkyLook();

                // Fog banks live long; do not let them follow a clear sky.
                if (lastState != WeatherState.Fog)
                    fogBanks.system.Clear();
            }

            bool inside = thermo != null &&
                          (thermo.indoorStove != null || thermo.indoorBurzhuyka != null);
            if (inside != lastInside)
            {
                lastInside = inside;
                if (inside)
                    ClearAll();
            }

            float gust = weather.WindGust;
            float gustScale = 0.7f + 0.6f * gust;
            float emissionScale = inside ? 0f : 1f;

            Vector3 origin = transform.position;
            sky.transform.position = origin + Vector3.up * 7f;
            veil.transform.position = origin + Vector3.up * eyeHeight;
            spindrift.transform.position = origin + Vector3.up * 0.8f;
            sleet.transform.position = origin + Vector3.up * 7f;
            fogBanks.transform.position = origin + Vector3.up * 2.5f;

            SetRate(sky, look.skyRate * gustScale * emissionScale);
            SetRate(veil, look.veilRate * gustScale * emissionScale);
            SetRate(spindrift, look.spindriftRate * gustScale * emissionScale);
            SetRate(sleet, look.sleetRate * emissionScale);
            SetRate(fogBanks, look.fogRate * (0.8f + 0.4f * gust) * emissionScale);

            float radians = weather.WindDirection * Mathf.Deg2Rad;
            var horizontal = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));
            float wind = weather.WindSpeed;

            SetVelocity(
                sky,
                horizontal * (wind * look.drift * gustScale),
                -look.fall);
            SetVelocity(
                veil,
                horizontal * (wind * 1.35f * gustScale),
                -0.85f);
            SetVelocity(
                spindrift,
                horizontal * (wind * 1.05f * gustScale),
                -0.18f);
            SetVelocity(
                sleet,
                horizontal * (wind * 0.18f),
                -6.0f);
            SetVelocity(fogBanks, horizontal * 0.15f, 0f);
        }

        private static StateLook Look(WeatherState state)
        {
            switch (state)
            {
                case WeatherState.Overcast:
                    return new StateLook
                    {
                        skyRate = 120f,
                        skySizeMin = 0.020f,
                        skySizeMax = 0.045f,
                        skyLifeMin = 8f,
                        skyLifeMax = 12f,
                        fall = 0.9f,
                        drift = 0.30f,
                        box = new Vector3(20f, 12f, 20f),
                    };
                case WeatherState.Snowfall:
                    return new StateLook
                    {
                        skyRate = 850f,
                        skySizeMin = 0.030f,
                        skySizeMax = 0.100f,
                        skyLifeMin = 11f,
                        skyLifeMax = 15f,
                        fall = 0.8f,
                        drift = 0.25f,
                        box = new Vector3(18f, 12f, 18f),
                        veilRate = 180f,
                        spindriftRate = 120f,
                    };
                case WeatherState.BlowingSnow:
                    return new StateLook
                    {
                        skyRate = 300f,
                        skySizeMin = 0.020f,
                        skySizeMax = 0.045f,
                        skyLifeMin = 6f,
                        skyLifeMax = 9f,
                        fall = 1.1f,
                        drift = 0.45f,
                        box = new Vector3(16f, 10f, 16f),
                        veilRate = 350f,
                        spindriftRate = 1200f,
                    };
                case WeatherState.Snowstorm:
                    return new StateLook
                    {
                        skyRate = 1000f,
                        skySizeMin = 0.025f,
                        skySizeMax = 0.080f,
                        skyLifeMin = 5f,
                        skyLifeMax = 8f,
                        fall = 1.6f,
                        drift = 0.60f,
                        box = new Vector3(11f, 9f, 11f),
                        veilRate = 500f,
                        spindriftRate = 1100f,
                    };
                case WeatherState.Fog:
                    return new StateLook
                    {
                        box = new Vector3(18f, 12f, 18f),
                        fogRate = 0.35f,
                    };
                case WeatherState.Thaw:
                    return new StateLook
                    {
                        skyRate = 260f,
                        skySizeMin = 0.015f,
                        skySizeMax = 0.040f,
                        skyLifeMin = 4f,
                        skyLifeMax = 6f,
                        fall = 2.5f,
                        drift = 0.15f,
                        box = new Vector3(18f, 12f, 18f),
                        spindriftRate = 150f,
                        sleetRate = 420f,
                    };
                default:
                    return new StateLook
                    {
                        box = new Vector3(18f, 12f, 18f),
                    };
            }
        }

        private void ApplySkyLook()
        {
            sky.shape.scale = look.box;
            sky.main.startSize = new ParticleSystem.MinMaxCurve(
                look.skySizeMin, look.skySizeMax);
            sky.main.startLifetime = new ParticleSystem.MinMaxCurve(
                look.skyLifeMin, look.skyLifeMax);
        }

        private static void SetRate(Layer layer, float rate)
        {
            layer.emission.rateOverTime = rate;
        }

        private static void SetVelocity(Layer layer, Vector3 horizontal, float fall)
        {
            // All three axes must share one curve mode, otherwise Unity spams
            // "Particle Velocity curves must all be in the same mode".
            var velocity = layer.velocity;
            velocity.x = new ParticleSystem.MinMaxCurve(horizontal.x);
            velocity.y = new ParticleSystem.MinMaxCurve(fall);
            velocity.z = new ParticleSystem.MinMaxCurve(horizontal.z);
        }

        private void ClearAll()
        {
            sky.system.Clear();
            veil.system.Clear();
            spindrift.system.Clear();
            sleet.system.Clear();
            fogBanks.system.Clear();
        }

        private Layer CreateLayer(
            string name,
            Vector3 box,
            int maxParticles,
            ParticleSystemRenderMode mode,
            Color color,
            float maxParticleSize,
            float sizeMin,
            float sizeMax,
            float lifeMin,
            float lifeMax,
            float lengthScale)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);

            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifeMin, lifeMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0f;

            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = box;

            var emission = system.emission;
            emission.rateOverTime = 0f;

            var velocity = system.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = mode;
            renderer.minParticleSize = 0.004f;
            renderer.maxParticleSize = maxParticleSize;
            renderer.material = ParticleKit.UnlitMaterial("Mat_" + name, color);
            if (mode == ParticleSystemRenderMode.Stretch)
            {
                renderer.lengthScale = lengthScale;
                renderer.velocityScale = 0.06f;
                renderer.cameraVelocityScale = 0.02f;
            }

            system.Play();

            return new Layer
            {
                system = system,
                main = main,
                emission = emission,
                velocity = velocity,
                shape = shape,
                renderer = renderer,
                transform = go.transform,
            };
        }
    }
}
