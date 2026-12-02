using Cordon.Core;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Wind bed around the player: a looping rumble driven by the weather wind,
    /// muffled indoors, with occasional gusts on top. Two 2D sources live on a
    /// child object so the low-pass filter does not swallow footsteps.
    /// </summary>
    public class AmbientWind : MonoBehaviour
    {
        public TimeAndWeatherSystem weather;
        public float minVolume = 0.05f;
        public float maxVolume = 0.50f;
        public float gustIntervalMin = 4f;
        public float gustIntervalMax = 10f;

        private AudioSource baseSource;
        private AudioSource gustSource;
        private AudioLowPassFilter filter;
        private ThermoregulationSystem thermo;
        private float gustTimer = 3f;

        /// <summary>Debug read-out: current wind bed volume, 0 when silent.</summary>
        public float WindVolume => baseSource != null ? baseSource.volume : 0f;

        private void Awake()
        {
            AudioListener.volume = Mathf.Clamp01(SoundBank.MasterVolume);
            thermo = GetComponent<ThermoregulationSystem>();

            var wind = new GameObject("Wind");
            wind.transform.SetParent(transform, false);

            // AudioLowPassFilter only attaches next to an AudioSource.
            baseSource = wind.AddComponent<AudioSource>();
            baseSource.playOnAwake = false;
            baseSource.loop = true;
            baseSource.spatialBlend = 0f;
            baseSource.volume = 0f;
            baseSource.clip = SoundBank.Wind;
            baseSource.Play();

            gustSource = wind.AddComponent<AudioSource>();
            gustSource.playOnAwake = false;
            gustSource.spatialBlend = 0f;
            gustSource.volume = 1f;
            gustSource.clip = SoundBank.Wind;

            // Added last: a source without a clip makes the filter complain.
            filter = wind.AddComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = 22000f;
            filter.enabled = false;
        }

        private void Update()
        {
            if (weather == null)
                weather = TimeAndWeatherSystem.Instance;

            float wind = weather != null ? weather.windSpeed : 0f;
            float gust = weather != null ? weather.WindGust : 0f;
            float intensity = Mathf.InverseLerp(0.5f, 14f, wind);
            bool inside = thermo != null &&
                          (thermo.indoorStove != null || thermo.indoorBurzhuyka != null);

            // The bed rises with the wind and swells on every gust; the storm
            // is allowed to push well past the old 0.5 ceiling.
            float target = Mathf.Lerp(minVolume, maxVolume * 1.7f, intensity);
            target *= 0.80f + 0.35f * gust;
            target = Mathf.Clamp01(target);
            if (inside)
                target *= 0.35f;

            baseSource.volume = Mathf.MoveTowards(
                baseSource.volume, target, Time.deltaTime * 0.30f);
            baseSource.pitch = Mathf.Lerp(0.80f, 1.35f, intensity) *
                               (0.96f + 0.08f * gust);

            filter.enabled = inside;
            filter.cutoffFrequency = inside ? 480f : 22000f;

            gustTimer -= Time.deltaTime;
            if (gustTimer > 0f)
                return;

            float calmMin = Mathf.Min(gustIntervalMin, gustIntervalMax);
            float calmMax = Mathf.Max(gustIntervalMin, gustIntervalMax);
            gustTimer = Random.Range(
                Mathf.Lerp(calmMin, 1.5f, intensity),
                Mathf.Lerp(calmMax, 4f, intensity));
            if (inside)
                return;

            gustSource.pitch = Random.Range(
                0.82f * (0.95f + 0.10f * gust),
                1.10f);
            gustSource.PlayOneShot(
                SoundBank.Wind,
                Mathf.Lerp(0.08f, 0.42f, intensity) * (0.85f + 0.30f * gust));
        }
    }
}
