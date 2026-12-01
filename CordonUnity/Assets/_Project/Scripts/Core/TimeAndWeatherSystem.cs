using UnityEngine;

namespace Cordon.Core
{
    public enum WeatherState
    {
        Clear = 0,
        Overcast = 1,
        Snowstorm = 2,
        Snowfall = 3,
        BlowingSnow = 4,
        Fog = 5,
        Thaw = 6,
    }

    /// <summary>
    /// Time and weather driver for the cabin prototype.
    /// The day runs on a short prototype length, the outside temperature follows
    /// a daily curve, and a small weather machine rolls seven sky states:
    /// clear, overcast, snowfall, blowing snow, snowstorm, fog and thaw.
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
        private float targetFogDensity;
        private float targetSunFactor;
        private float targetTrackDecay;
        private float targetWindDirection;

        private float fogDensity = 0.016f;
        private float sunFactor = 1f;
        private float trackDecay = 1f;
        private float windDirection;

        private float stateSecondsLeft;

        public float CurrentHour => currentHour;
        public float AmbientTemperature => ambientTemperature;
        public float WindSpeed => windSpeed;
        public float SnowfallIntensity => snowfallIntensity;
        public float FogDensity => fogDensity;
        public float SunFactor => sunFactor;
        public float TrackDecay => trackDecay;
        public float WindDirection => windDirection;
        public string WeatherLabel => Label(weather);
        public bool IsDay => currentHour >= 9f && currentHour <= 15f;

        /// <summary>Seconds until the weather changes, for debug HUDs.</summary>
        public float WeatherSecondsLeft => Mathf.Max(0f, stateSecondsLeft);

        /// <summary>
        /// Per-state numbers. Wind in m/s, snow 0..1, temperature offset in °C,
        /// fog density for the exponential-squared fog, the fraction of sunlight
        /// that reaches the ground and how much faster the snow erases tracks.
        /// Indexed by <see cref="WeatherState"/>; append new states at the end.
        /// </summary>
        private readonly struct WeatherProfile
        {
            public readonly float wind;
            public readonly float snow;
            public readonly float temperatureOffset;
            public readonly float fogDensity;
            public readonly float sunFactor;
            public readonly float trackDecay;

            public WeatherProfile(
                float wind, float snow, float temperatureOffset,
                float fogDensity, float sunFactor, float trackDecay)
            {
                this.wind = wind;
                this.snow = snow;
                this.temperatureOffset = temperatureOffset;
                this.fogDensity = fogDensity;
                this.sunFactor = sunFactor;
                this.trackDecay = trackDecay;
            }
        }

        private static readonly WeatherProfile[] Profiles =
        {
            new WeatherProfile(1.5f, 0.00f, 1.0f, 0.016f, 1.00f, 0.8f), // Clear
            new WeatherProfile(3.5f, 0.08f, 0.0f, 0.019f, 0.75f, 1.0f), // Overcast
            new WeatherProfile(8.0f, 0.90f, -4.0f, 0.045f, 0.30f, 3.0f), // Snowstorm
            new WeatherProfile(4.0f, 0.55f, -1.5f, 0.023f, 0.55f, 1.6f), // Snowfall
            new WeatherProfile(7.0f, 0.20f, -3.0f, 0.032f, 0.40f, 2.2f), // BlowingSnow
            new WeatherProfile(1.0f, 0.00f, 0.5f, 0.062f, 0.35f, 1.0f), // Fog
            new WeatherProfile(2.5f, 0.15f, 3.0f, 0.020f, 0.60f, 1.4f), // Thaw
        };

        /// <summary>
        /// Chance of each next state, indexed [from, to] in <see cref="WeatherState"/>
        /// order. The diagonal is zero: the weather never repeats itself twice in a row.
        /// </summary>
        private static readonly float[,] TransitionWeights =
        {
            //              Clear  Overcast Storm  Snowfall Blowing Fog   Thaw
            /* Clear */    { 0f,    0.45f,   0.03f, 0.20f,   0.05f,  0.17f, 0.10f },
            /* Overcast */ { 0.35f, 0f,      0.05f, 0.28f,   0.09f,  0.16f, 0.07f },
            /* Snowstorm */{ 0.05f, 0.33f,   0f,    0.30f,   0.30f,  0.02f, 0f },
            /* Snowfall */ { 0.15f, 0.30f,   0.12f, 0f,      0.22f,  0.16f, 0.05f },
            /* Blowing */  { 0.08f, 0.27f,   0.30f, 0.28f,   0f,     0.05f, 0.02f },
            /* Fog */      { 0.30f, 0.38f,   0.01f, 0.15f,   0.02f,  0f,    0.14f },
            /* Thaw */     { 0.30f, 0.38f,   0.01f, 0.12f,   0.02f,  0.17f, 0f },
        };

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
            fogDensity = Mathf.MoveTowards(
                fogDensity, targetFogDensity, 0.004f * seconds);
            sunFactor = Mathf.MoveTowards(
                sunFactor, targetSunFactor, 0.10f * seconds);
            trackDecay = Mathf.MoveTowards(
                trackDecay, targetTrackDecay, 0.20f * seconds);
            windDirection = Mathf.MoveTowardsAngle(
                windDirection, targetWindDirection, 15f * seconds);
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
            // A hand-edited or future save may carry a state this build does not know.
            if ((int)next < 0 || (int)next >= Profiles.Length)
                next = WeatherState.Overcast;

            weather = next;
            var profile = Profiles[(int)next];
            targetWind = profile.wind;
            targetSnow = profile.snow;
            targetOffset = profile.temperatureOffset;
            targetFogDensity = profile.fogDensity;
            targetSunFactor = profile.sunFactor;
            targetTrackDecay = profile.trackDecay;

            // A fresh direction every state: the snow and spray drift with it.
            targetWindDirection = Random.value * 360f;

            if (instant)
            {
                windSpeed = targetWind;
                snowfallIntensity = targetSnow;
                weatherOffset = targetOffset;
                fogDensity = targetFogDensity;
                sunFactor = targetSunFactor;
                trackDecay = targetTrackDecay;
                windDirection = targetWindDirection;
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
            int row = (int)current;
            float total = 0f;
            for (int i = 0; i < TransitionWeights.GetLength(1); i++)
                total += TransitionWeights[row, i];

            float roll = Random.value * total;
            for (int i = 0; i < TransitionWeights.GetLength(1); i++)
            {
                roll -= TransitionWeights[row, i];
                if (roll <= 0f)
                    return (WeatherState)i;
            }

            // Floating point fallback: pick the first allowed state.
            for (int i = 0; i < TransitionWeights.GetLength(1); i++)
            {
                if (TransitionWeights[row, i] > 0f)
                    return (WeatherState)i;
            }

            return WeatherState.Overcast;
        }

        public static string Label(WeatherState state)
        {
            switch (state)
            {
                case WeatherState.Overcast: return "облачно";
                case WeatherState.Snowstorm: return "метель";
                case WeatherState.Snowfall: return "снегопад";
                case WeatherState.BlowingSnow: return "позёмка";
                case WeatherState.Fog: return "туман";
                case WeatherState.Thaw: return "оттепель";
                default: return "ясно";
            }
        }
    }
}
