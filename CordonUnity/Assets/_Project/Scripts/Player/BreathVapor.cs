using Cordon.Core;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Short vapour puffs from the mouth on cold air, faster and denser in a
    /// storm. Nothing indoors.
    /// </summary>
    public class BreathVapor : MonoBehaviour
    {
        public TimeAndWeatherSystem weather;
        public float minInterval = 3.0f;
        public float maxInterval = 5.0f;
        public float coldThreshold = -2f;

        private ParticleSystem puff;
        private ThermoregulationSystem thermo;
        private float timer = 2f;

        private void Start()
        {
            thermo = GetComponent<ThermoregulationSystem>();

            var camera = GetComponentInChildren<Camera>();
            BuildEmitter(camera != null ? camera.transform : transform);
        }

        private void Update()
        {
            if (puff == null)
                return;

            bool indoors = thermo != null &&
                            (thermo.indoorStove != null || thermo.indoorBurzhuyka != null);
            float ambient = weather != null ? weather.AmbientTemperature : -12f;
            bool cold = ambient < coldThreshold ||
                        (thermo != null && thermo.bodyTemperature < 36.2f);

            if (indoors || !cold)
            {
                timer = Mathf.Min(timer, 1.5f);
                return;
            }

            timer -= Time.deltaTime;
            if (timer > 0f)
                return;

            float storm = weather != null ? weather.Harshness : 0f;
            timer = Mathf.Lerp(maxInterval, minInterval, storm) * Random.Range(0.9f, 1.1f);
            puff.Emit(6 + Mathf.RoundToInt(6f * storm));
        }

        private void BuildEmitter(Transform head)
        {
            var go = new GameObject("BreathPuff");
            go.transform.SetParent(head, false);
            go.transform.localPosition = new Vector3(0.06f, -0.09f, 0.28f);
            go.transform.localRotation = Quaternion.identity;

            puff = go.AddComponent<ParticleSystem>();
            puff.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = puff.main;
            main.loop = true;
            main.playOnAwake = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            main.startSpeed = 0.10f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.075f);
            main.startColor = new Color(0.88f, 0.92f, 0.97f, 0.30f);
            main.gravityModifier = -0.015f;

            var shape = puff.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.012f;

            var emission = puff.emission;
            emission.rateOverTime = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.minParticleSize = 0.005f;
            renderer.maxParticleSize = 0.15f;
            renderer.material = ParticleKit.UnlitMaterial(
                "Mat_Breath", new Color(0.88f, 0.92f, 0.97f, 0.55f));

            puff.Play();
        }
    }
}
