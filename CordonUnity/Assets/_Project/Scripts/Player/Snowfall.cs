using Cordon.Core;
using UnityEngine;
using UnityEngine.Rendering;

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
        private Material material;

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
            renderer.material = CreateMaterial();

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
            // All three axes must share one curve mode, otherwise Unity spams
            // "Particle Velocity curves must all be in the same mode".
            velocity.x = new ParticleSystem.MinMaxCurve(wind * 0.30f);
            velocity.y = new ParticleSystem.MinMaxCurve(-1.10f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f);
        }

        private Material CreateMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            material = new Material(shader);
            material.name = "Mat_Snowfall";
            material.SetTexture("_BaseMap", CreateFlakeTexture());
            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", new Color(0.94f, 0.96f, 1f, 0.85f));

            // URP shaders default to opaque; flakes need alpha blending.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        /// <summary>Soft white dot, generated once so the prototype needs no texture asset.</summary>
        private static Texture2D CreateFlakeTexture()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "T_Snowflake";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            var pixels = new Color[size * size];
            var center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha *= alpha;
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }

        private void OnDestroy()
        {
            if (material != null)
                Destroy(material);
        }
    }
}
