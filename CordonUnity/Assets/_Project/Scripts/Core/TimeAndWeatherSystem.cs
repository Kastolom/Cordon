using UnityEngine;

namespace Cordon.Core
{
    public enum WeatherState
    {
        Clear = 0,
        Overcast = 1,
        Snowstorm = 2,
    }

    /// <summary>
    /// Time and weather driver for the cabin prototype.
    /// The day runs on a short prototype length, the outside temperature follows
    /// a daily curve, and a small weather machine rolls clear / overcast / storm.
    /// </summary>
    public class TimeAndWeatherSystem : MonoBehaviour
    {
        public static TimeAndWeatherSystem Instance { get; private set; }

        [Header("Time")]
        [Range(0f, 24f)] public float currentHour = 9f;
        public float dayLengthSeconds = 600f;
        public bool timeRunning = true;

        [Header("Temperature curve")]
        [Tooltip("Warmest point of the day.")]
        public float dayPeakTemperature = -12f;
        [Tooltip("Coldest point, twelve hours after the peak.")]
        public float nightLowTemperature = -22f;
        [Tooltip("Hour of the warmest point.")]
        public float peakHour = 15f;

        [Header("Weather")]
        public WeatherState weather = WeatherState.Clear;
        public float windSpeed = 1.5f;
        [Range(0f, 1f)] public float snowfallIntensity;
        [Tooltip("Shortest time a weather state lasts, in seconds.")]
        public float minWeatherSeconds = 50f;
        [Tooltip("Longest time a weather state lasts, in seconds.")]
        public float maxWeatherSeconds = 110f;
        [Tooltip("Seconds to blend from one weather state to the next.")]
        public float weatherBlendSeconds = 20f;

        [Header("State")]
        public float ambientTemperature = -12f;

        private float weatherOffset;
        private float targetWind;
        private float targetSnow;
        private float targetOffset;
        private float stateSecondsLeft;

        public float CurrentHour => currentHour;
        public float AmbientTemperature => ambientTemperature;
        public float WindSpeed => windSpeed;
        public float SnowfallIntensity => snowfallIntensity;
        public string WeatherLabel => Label(weather);
        public bool IsDay => currentHour >= 9f && currentHour <= 15f;

        /// <summary>Seconds until the weather changes, for debug HUDs.</summary>
        public float WeatherSecondsLeft => Mathf.Max(0f, stateSecondsLeft);

        private void Awake()
        {
            Instance = this;
            ApplyWeather(WeatherState.Clear, instant: true);
            stateSecondsLeft = Random.Range(minWeatherSeconds, maxWeatherSeconds);
            ambientTemperature = TemperatureAt(currentHour) + weatherOffset;
        }

        private void Update()
        {
            if (!timeRunning)
                return;

            Simulate(Time.deltaTime);
        }

        /// <summary>
        /// Advance the clock, the weather timer and the blend by a given amount
        /// of real seconds. Sleeping calls this in steps instead of jumping.
        /// </summary>
        public void Simulate(float seconds)
        {
            if (seconds <= 0f || dayLengthSeconds <= 0f)
                return;

            currentHour += 24f / dayLengthSeconds * seconds;
            while (currentHour >= 24f)
                currentHour -= 24f;

            stateSecondsLeft -= seconds;
            if (stateSecondsLeft <= 0f)
            {
                var next = NextWeather(weather);
                ApplyWeather(next, instant: false);
                stateSecondsLeft = Random.Range(minWeatherSeconds, maxWeatherSeconds);
            }

            BlendWeather(seconds);
            ambientTemperature = TemperatureAt(currentHour) + weatherOffset;
            windSpeed = Mathf.MoveTowards(windSpeed, targetWind, 2f * seconds);
            snowfallIntensity = Mathf.MoveTowards(
                snowfallIntensity, targetSnow, 0.5f * seconds);
        }

        /// <summary>Put the clock and the weather into a saved state.</summary>
        public void Restore(float hour, WeatherState state, float secondsLeft)
        {
            currentHour = Mathf.Repeat(hour, 24f);
            ApplyWeather(state, instant: true);
            stateSecondsLeft = Mathf.Clamp(
                secondsLeft, 0f, Mathf.Max(minWeatherSeconds, maxWeatherSeconds));
            ambientTemperature = TemperatureAt(currentHour) + weatherOffset;
        }

        /// <summary>Temperature of the daily curve, without the weather offset.</summary>
        public float TemperatureAt(float hour)
        {
            float mid = (dayPeakTemperature + nightLowTemperature) * 0.5f;
            float amp = (dayPeakTemperature - nightLowTemperature) * 0.5f;
            return mid + amp * Mathf.Cos((hour - peakHour) * Mathf.PI * 2f / 24f);
        }

        public void AdvanceHours(float hours)
        {
            currentHour += hours;
            while (currentHour >= 24f)
                currentHour -= 24f;
            while (currentHour < 0f)
                currentHour += 24f;
            ambientTemperature = TemperatureAt(currentHour) + weatherOffset;
        }

        private void ApplyWeather(WeatherState next, bool instant)
        {
            weather = next;
            switch (next)
            {
                case WeatherState.Snowstorm:
                    targetWind = 8f;
                    targetSnow = 0.9f;
                    targetOffset = -4f;
                    break;
                case WeatherState.Overcast:
                    targetWind = 3.5f;
                    targetSnow = 0.15f;
                    targetOffset = 0f;
                    break;
                default:
                    targetWind = 1.5f;
                    targetSnow = 0f;
                    targetOffset = 1f;
                    break;
            }

            if (instant)
            {
                windSpeed = targetWind;
                snowfallIntensity = targetSnow;
                weatherOffset = targetOffset;
            }
        }

        private void BlendWeather(float seconds)
        {
            float step = weatherBlendSeconds > 0f
                ? seconds / weatherBlendSeconds
                : 1f;
            weatherOffset = Mathf.Lerp(weatherOffset, targetOffset, Mathf.Clamp01(step));
        }

        private static WeatherState NextWeather(WeatherState current)
        {
            // Never repeat the same state twice in a row, storm is rare.
            switch (current)
            {
                case WeatherState.Clear:
                    return Random.value < 0.75f ? WeatherState.Overcast : WeatherState.Snowstorm;
                case WeatherState.Overcast:
                    return Random.value < 0.6f ? WeatherState.Clear : WeatherState.Snowstorm;
                default:
                    return Random.value < 0.7f ? WeatherState.Overcast : WeatherState.Clear;
            }
        }

        public static string Label(WeatherState state)
        {
            switch (state)
            {
                case WeatherState.Overcast: return "пасмурно";
                case WeatherState.Snowstorm: return "метель";
                default: return "ясно";
            }
        }
    }
}
