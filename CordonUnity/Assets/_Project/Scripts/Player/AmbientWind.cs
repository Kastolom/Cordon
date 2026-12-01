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
            float intensity = Mathf.InverseLerp(0.5f, 8f, wind);
            bool inside = thermo != null && thermo.indoorStove != null;

            float target = Mathf.Lerp(minVolume, maxVolume, intensity);
            if (inside)
                target *= 0.35f;

            baseSource.volume = Mathf.MoveTowards(
                baseSource.volume, target, Time.deltaTime * 0.25f);
            baseSource.pitch = Mathf.Lerp(0.85f, 1.20f, intensity);

            filter.enabled = inside;
            filter.cutoffFrequency = inside ? 480f : 22000f;

            gustTimer -= Time.deltaTime;
            if (gustTimer > 0f)
                return;

            gustTimer = Random.Range(gustIntervalMin, gustIntervalMax);
            if (inside)
                return;

            gustSource.pitch = Random.Range(0.88f, 1.06f);
            gustSource.PlayOneShot(SoundBank.Wind, Mathf.Lerp(0.08f, 0.30f, intensity));
        }
    }
}
