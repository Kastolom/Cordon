using Cordon.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cordon.World
{
    /// <summary>
    /// Drives the sun and the moon from the clock. The sun follows a continuous
    /// arc (it never teleports at sunrise or sunset), twilight is a smooth
    /// blend, and the moon comes up after dusk with soft blue light. Weather
    /// owns the sky tint, fog colour and ambient scale; the sun disc only shows
    /// through clear skies.
    /// </summary>
    public class SunCycle : MonoBehaviour
    {
        [Header("Sun")]
        public Light sun;
        public Transform sunDisc;
        public float sunDistance = 64f;
        public float sunriseHour = 9f;
        public float sunsetHour = 15f;
        public float maxIntensity = 1.35f;
        public Color dayColor = new Color(1f, 0.96f, 0.90f);
        public Color duskColor = new Color(1f, 0.62f, 0.36f);

        [Header("Moon")]
        public Light moon;
        public Transform moonDisc;
        public float moonIntensity = 0.16f;
        public float moonArcHeight = 26f;
        public float moonDistance = 64f;
        public Color moonColor = new Color(0.62f, 0.72f, 0.95f);

        [Header("Ambient")]
        public Color dayAmbient = new Color(0.40f, 0.44f, 0.50f);
        public Color nightAmbient = new Color(0.07f, 0.08f, 0.12f);

        [Header("Sky")]
        public Color nightSkyTint = new Color(0.05f, 0.07f, 0.14f);
        public float dayExposure = 1.2f;
        public float nightExposure = 0.12f;

        [Header("Fog")]
        public Color nightFogColor = new Color(0.03f, 0.04f, 0.06f);

        private Material runtimeSky;

        private void Start()
        {
            // Work on our own copy of the skybox so the project asset stays clean.
            if (RenderSettings.skybox != null)
            {
                runtimeSky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = runtimeSky;
            }

            if (sunDisc == null && sun != null)
                sunDisc = CreateSunDisc();
        }

        private void Update()
        {
            var clock = TimeAndWeatherSystem.Instance;
            if (clock == null)
                return;

            float hour = clock.CurrentHour;
            float dayLength = Mathf.Max(0.1f, sunsetHour - sunriseHour);

            // 0 at sunrise, 1 at noon, 0 again at sunset, flat outside the day.
            float t = Mathf.Clamp01((hour - sunriseHour) / dayLength);
            float daylight = Mathf.Sin(t * Mathf.PI);

            // Continuous arc: the sun sinks below the horizon at the day edges
            // instead of snapping from the night pose to the day pose.
            float elevation = Mathf.Lerp(-8f, 16f, daylight);
            float azimuth = Mathf.Lerp(-80f, 80f, t);

            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);
                sun.intensity = maxIntensity * daylight * clock.SunFactor;
                sun.color = Color.Lerp(duskColor, dayColor, Mathf.Clamp01(daylight * 1.6f));
            }

            UpdateSunDisc(clock, daylight);

            // Night factor: 1 outside the day, 0 during the day, smooth twilight
            // of about an hour of game time on each side.
            float dawn = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(sunriseHour - 0.6f, sunriseHour + 0.6f, hour));
            float dusk = Mathf.SmoothStep(0f, 1f,
                Mathf.InverseLerp(sunsetHour - 0.6f, sunsetHour + 0.6f, hour));
            float night = Mathf.Clamp01(1f - dawn * (1f - dusk));

            // The moon rises at sunset, arcs across the southern sky and sets at
            // sunrise. Its light follows the disc, so nothing pops in or out.
            float nightLength = Mathf.Max(1f, 24f - (sunsetHour - sunriseHour));
            float sinceSunset = hour >= sunsetHour
                ? hour - sunsetHour
                : hour + 24f - sunsetHour;
            float moonPhase = Mathf.Repeat(sinceSunset / nightLength, 1f);
            float moonArc = Mathf.Sin(moonPhase * Mathf.PI);
            float moonAzimuth = Mathf.Lerp(-65f, 65f, moonPhase);

            float moonAmount = Mathf.Clamp01(moonArc * 1.8f) * night;
            if (moon != null)
            {
                var moonDir = new Vector3(
                    Mathf.Sin(moonAzimuth * Mathf.Deg2Rad) * Mathf.Cos(moonArc * moonArcHeight * Mathf.Deg2Rad),
                    Mathf.Sin(moonArc * moonArcHeight * Mathf.Deg2Rad),
                    -Mathf.Cos(moonAzimuth * Mathf.Deg2Rad) * Mathf.Cos(moonArc * moonArcHeight * Mathf.Deg2Rad));
                moon.transform.rotation = Quaternion.LookRotation(-moonDir.normalized, Vector3.up);
                moon.color = moonColor;
                moon.intensity = moonIntensity * moonAmount;
                moon.enabled = moonAmount > 0.01f;
            }

            if (moonDisc != null)
            {
                bool show = moonAmount > 0.01f;
                if (moonDisc.gameObject.activeSelf != show)
                    moonDisc.gameObject.SetActive(show);

                if (show)
                {
                    float el = moonArc * moonArcHeight * Mathf.Deg2Rad;
                    float az = moonAzimuth * Mathf.Deg2Rad;
                    moonDisc.position = new Vector3(
                        Mathf.Sin(az) * Mathf.Cos(el),
                        Mathf.Sin(el),
                        -Mathf.Cos(az) * Mathf.Cos(el)) * moonDistance;
                }
            }

            RenderSettings.ambientLight = Color.Lerp(dayAmbient, nightAmbient, night);
            RenderSettings.ambientIntensity =
                Mathf.Lerp(0.90f, 0.55f, night) * clock.AmbientScale;

            // Weather owns the fog thickness and colour; night darkens it.
            RenderSettings.fogDensity = clock.FogDensity;
            RenderSettings.fogColor = Color.Lerp(clock.FogColor, nightFogColor, night);

            if (runtimeSky != null)
            {
                Color skyTint = Color.Lerp(clock.SkyTint, nightSkyTint, night * 0.85f);

                if (runtimeSky.HasProperty("_SkyTint"))
                    runtimeSky.SetColor("_SkyTint", skyTint);
                if (runtimeSky.HasProperty("_GroundColor"))
                    runtimeSky.SetColor("_GroundColor",
                        Color.Lerp(dayAmbient, nightAmbient * 0.6f, night));
                if (runtimeSky.HasProperty("_Exposure"))
                    runtimeSky.SetFloat("_Exposure",
                        Mathf.Lerp(dayExposure, nightExposure, night) *
                        Mathf.Lerp(0.70f, 1f, clock.SunFactor));
            }
        }

        private void UpdateSunDisc(TimeAndWeatherSystem clock, float daylight)
        {
            if (sunDisc == null || sun == null)
                return;

            // The disc appears only when the sun actually punches through.
            bool show = clock.SunFactor > 0.65f && daylight > 0.08f;
            if (sunDisc.gameObject.activeSelf != show)
                sunDisc.gameObject.SetActive(show);
            if (!show)
                return;

            sunDisc.position = -sun.transform.forward * sunDistance;
            float scale = Mathf.Lerp(2.2f, 2.8f, clock.SunFactor);
            sunDisc.localScale = Vector3.one * scale;
        }

        private static Transform CreateSunDisc()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SunDisc";

            var collider = go.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                    shader = Shader.Find("Sprites/Default");

                var material = new Material(shader);
                material.name = "Mat_SunDisc";
                var glow = new Color(1.6f, 1.5f, 1.25f);
                if (material.HasProperty("_BaseColor"))
                    material.SetColor("_BaseColor", glow);
                material.color = glow;

                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            go.transform.localScale = Vector3.one * 2.6f;
            return go.transform;
        }
    }
}
