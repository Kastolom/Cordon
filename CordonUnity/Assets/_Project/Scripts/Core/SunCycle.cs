using Cordon.Core;
using UnityEngine;

namespace Cordon.World
{
    /// <summary>
    /// Drives the directional sun from the clock: a short winter day, a warm
    /// low sun at noon, dusk colours at the edges and a dim blue night.
    /// </summary>
    public class SunCycle : MonoBehaviour
    {
        public Light sun;
        public float sunriseHour = 9f;
        public float sunsetHour = 15f;
        public float maxIntensity = 1.35f;
        public float nightIntensity = 0.035f;
        public Color dayColor = new Color(1f, 0.96f, 0.90f);
        public Color duskColor = new Color(1f, 0.62f, 0.36f);
        public Color nightColor = new Color(0.55f, 0.65f, 0.85f);

        [Header("Ambient")]
        public Color dayAmbient = new Color(0.40f, 0.44f, 0.50f);
        public Color nightAmbient = new Color(0.055f, 0.065f, 0.095f);

        private void Update()
        {
            var clock = TimeAndWeatherSystem.Instance;
            if (clock == null || sun == null)
                return;

            float hour = clock.CurrentHour;
            float dayLength = Mathf.Max(0.1f, sunsetHour - sunriseHour);
            bool isDay = hour >= sunriseHour && hour <= sunsetHour;
            float t = isDay ? (hour - sunriseHour) / dayLength : 0f;
            float daylight = isDay ? Mathf.Sin(t * Mathf.PI) : 0f;

            // The sun arcs low over the horizon: 4° at the edges, 16° at noon.
            float elevation = isDay ? Mathf.Lerp(4f, 16f, daylight) : -12f;
            float azimuth = isDay ? Mathf.Lerp(-80f, 80f, t) : 0f;
            sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);

            float dim = Mathf.Lerp(1f, 0.35f, clock.SnowfallIntensity);
            sun.intensity = isDay
                ? Mathf.Lerp(0.02f, maxIntensity, daylight) * dim
                : nightIntensity;
            sun.color = isDay
                ? Color.Lerp(duskColor, dayColor, Mathf.Clamp01(daylight * 1.6f))
                : nightColor;

            float night = 1f - Mathf.Clamp01(daylight * 1.4f);
            RenderSettings.ambientLight = Color.Lerp(dayAmbient, nightAmbient, night);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.85f, 0.35f, night);
        }
    }
}
