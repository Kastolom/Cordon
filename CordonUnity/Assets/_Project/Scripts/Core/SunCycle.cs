using Cordon.Core;
using UnityEngine;

namespace Cordon.World
{
    /// <summary>
    /// Drives the sun and the moon from the clock. The sun follows a continuous
    /// arc (it never teleports at sunrise or sunset), twilight is a smooth
    /// blend, and the moon comes up after dusk with soft blue light.
    /// </summary>
    public class SunCycle : MonoBehaviour
    {
        [Header("Sun")]
        public Light sun;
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
        public Color daySkyTint = new Color(0.50f, 0.60f, 0.78f);
        public Color nightSkyTint = new Color(0.05f, 0.07f, 0.14f);
        [Tooltip("Sky is pulled toward this flat grey while the weather blocks the sun.")]
        public Color weatherSkyColor = new Color(0.52f, 0.55f, 0.60f);
        public float dayExposure = 1.2f;
        public float nightExposure = 0.12f;

        [Header("Fog")]
        public Color dayFogColor = new Color(0.24f, 0.29f, 0.36f);
        public Color nightFogColor = new Color(0.03f, 0.04f, 0.06f);
        [Tooltip("Fog is pulled toward this pale grey while the weather blocks the sun.")]
        public Color weatherFogColor = new Color(0.60f, 0.64f, 0.70f);

        private Material runtimeSky;

        private void Start()
        {
            // Work on our own copy of the skybox so the project asset stays clean.
            if (RenderSettings.skybox != null)
            {
                runtimeSky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = runtimeSky;
            }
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
            RenderSettings.ambientIntensity = Mathf.Lerp(0.90f, 0.55f, night);

            // Dense weather fogs the air and washes the colour toward a pale grey;
            // at night the haze stays dark so the forest does not glow.
            RenderSettings.fogDensity = clock.FogDensity;
            float haze = Mathf.Clamp01(1f - clock.SunFactor);
            Color fog = Color.Lerp(dayFogColor, nightFogColor, night);
            fog = Color.Lerp(fog, weatherFogColor,
                haze * 0.55f * Mathf.Lerp(1f, 0.20f, night));
            RenderSettings.fogColor = fog;

            if (runtimeSky != null)
            {
                Color skyTint = Color.Lerp(daySkyTint, nightSkyTint, night);
                skyTint = Color.Lerp(skyTint, weatherSkyColor,
                    haze * 0.50f * Mathf.Lerp(1f, 0.15f, night));

                if (runtimeSky.HasProperty("_SkyTint"))
                    runtimeSky.SetColor("_SkyTint", skyTint);
                if (runtimeSky.HasProperty("_GroundColor"))
                    runtimeSky.SetColor("_GroundColor",
                        Color.Lerp(dayAmbient, nightAmbient * 0.6f, night));
                if (runtimeSky.HasProperty("_Exposure"))
                    runtimeSky.SetFloat("_Exposure",
                        Mathf.Lerp(dayExposure, nightExposure, night) *
                        Mathf.Lerp(1f, 0.75f, haze));
            }
        }
    }
}
