using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Cordon.Core
{
    /// <summary>
    /// Global weather grade: colour filter, contrast and white balance.
    /// It lives in its own volume with a higher priority than the thermal one
    /// and overrides only its own parameters, so the frost vignette, saturation
    /// and exposure from <c>ThermoregulationSystem</c> keep working.
    /// </summary>
    public class WeatherAtmosphere : MonoBehaviour
    {
        public TimeAndWeatherSystem weather;

        private struct Grade
        {
            public readonly Color filter;
            public readonly float contrast;
            public readonly float temperature;

            public Grade(Color filter, float contrast, float temperature)
            {
                this.filter = filter;
                this.contrast = contrast;
                this.temperature = temperature;
            }
        }

        /// <summary>Indexed by <see cref="WeatherState"/>; appended states go last.</summary>
        private static readonly Grade[] Grades =
        {
            new Grade(new Color(1.01f, 1.01f, 1.03f), 5f, -6f),    // Clear
            new Grade(new Color(0.98f, 0.99f, 1.00f), -4f, 0f),    // Overcast
            new Grade(new Color(0.90f, 0.92f, 0.96f), -14f, -12f), // Snowstorm
            new Grade(new Color(0.94f, 0.96f, 1.00f), -8f, -8f),   // Snowfall
            new Grade(new Color(0.92f, 0.94f, 0.98f), -10f, -10f), // BlowingSnow
            new Grade(new Color(0.93f, 0.94f, 0.96f), -6f, -4f),   // Fog
            new Grade(new Color(1.03f, 1.00f, 0.96f), -2f, 12f),   // Thaw
        };

        private Volume volume;
        private ColorAdjustments color;
        private WhiteBalance white;
        private Color currentFilter = Color.white;
        private float currentContrast;
        private float currentTemperature;

        private void Awake()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "WeatherPostProcess";

            color = ScriptableObject.CreateInstance<ColorAdjustments>();
            color.name = "WeatherColor";
            color.colorFilter.Override(Color.white);
            color.contrast.Override(0f);
            profile.components.Add(color);

            white = ScriptableObject.CreateInstance<WhiteBalance>();
            white.name = "WeatherWhiteBalance";
            white.temperature.Override(0f);
            white.tint.Override(0f);
            profile.components.Add(white);

            var go = new GameObject("WeatherPostProcess");
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 2f;
            volume.sharedProfile = profile;
        }

        private void Update()
        {
            if (weather == null)
                weather = TimeAndWeatherSystem.Instance;
            if (weather == null || color == null)
                return;

            var grade = Grades[(int)weather.State];
            float step = Mathf.Clamp01(Time.deltaTime * 1.2f);

            currentFilter = Color.Lerp(currentFilter, grade.filter, step);
            currentContrast = Mathf.Lerp(currentContrast, grade.contrast, step);
            currentTemperature = Mathf.Lerp(
                currentTemperature, grade.temperature, step);

            color.colorFilter.value = currentFilter;
            color.contrast.value = currentContrast;
            white.temperature.value = currentTemperature;
        }

        private void OnDestroy()
        {
            if (volume != null)
                Destroy(volume.gameObject);
        }
    }
}
