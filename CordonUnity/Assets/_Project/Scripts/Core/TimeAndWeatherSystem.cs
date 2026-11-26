using UnityEngine;

namespace Cordon.Core
{
    /// <summary>
    /// Minimal time and weather driver for the cabin prototype.
    /// The full weather state machine is specified in Doc/04 and Doc/06.
    /// </summary>
    public class TimeAndWeatherSystem : MonoBehaviour
    {
        public static TimeAndWeatherSystem Instance { get; private set; }

        [Header("Time")]
        [Range(0f, 24f)] public float currentHour = 9f;
        public float dayLengthSeconds = 600f;
        public bool timeRunning = true;

        [Header("Weather")]
        public float ambientTemperature = -15f;
        public float windSpeed = 2.5f;
        [Range(0f, 1f)] public float snowfallIntensity;

        public float AmbientTemperature => ambientTemperature;
        public float WindSpeed => windSpeed;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
            if (!timeRunning || dayLengthSeconds <= 0f)
                return;

            currentHour += 24f / dayLengthSeconds * Time.deltaTime;
            if (currentHour >= 24f)
                currentHour -= 24f;
        }
    }
}
