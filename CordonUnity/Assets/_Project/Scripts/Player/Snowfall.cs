using Cordon.Core;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Snowfall around the player, driven by the weather system. The particles
    /// live in world space inside a box that follows the player, so walking does
    /// not drag the flakes along. Indoors the emission stops.
    /// </summary>
    public class Snowfall : MonoBehaviour
    {
        public TimeAndWeatherSystem weather;
        public float baseRate = 30f;
        public float stormRate = 900f;
        [Tooltip("Height the emitter box keeps above the player.")]
        public float boxHeight = 7f;
        public Vector3 boxSize = new Vector3(24f, 12f, 24f);

        private ParticleSystem particles;
        private ParticleSystem.EmissionModule emission;
        private ParticleSystem.VelocityOverLifetimeModule velocity;
        private ThermoregulationSystem thermo;

        private void Awake()
        {
            thermo = GetComponent<ThermoregulationSystem>();

            var go = new GameObject("SnowfallParticles");
            go.transform.SetParent(transform, false);

            particles = go.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4000;
            main.startSpeed = 0f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.038f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = 0.02f;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxSize;

            emission = particles.emission;
            emission.rateOverTime = 0f;

            velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.6f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.1f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.minParticleSize = 0.005f;
            renderer.maxParticleSize = 0.12f;
            renderer.material = ParticleKit.UnlitMaterial("Mat_Snowfall", new Color(0.94f, 0.96f, 1f, 0.85f));

            particles.Play();
        }

        private void Update()
        {
            if (particles == null)
                return;

            particles.transform.position = transform.position + Vector3.up * boxHeight;

            bool inside = thermo != null && thermo.indoorStove != null;
            float intensity = weather != null ? weather.SnowfallIntensity : 0f;
            float rate = inside ? 0f : Mathf.Lerp(baseRate, stormRate, intensity);
            emission.rateOverTime = rate;

            float wind = weather != null ? weather.windSpeed : 0f;
            float direction = weather != null ? weather.WindDirection : 0f;
            float drift = wind * 0.32f;
            float radians = direction * Mathf.Deg2Rad;
            // All three axes must share one curve mode, otherwise Unity spams
            // "Particle Velocity curves must all be in the same mode".
            velocity.x = new ParticleSystem.MinMaxCurve(Mathf.Cos(radians) * drift);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.10f);
            velocity.z = new ParticleSystem.MinMaxCurve(Mathf.Sin(radians) * drift);
        }
    }
}
