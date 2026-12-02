using System.Collections;
using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Bunk in the cabin: E sleeps until the morning. The night is not skipped
    /// instantly — every system is stepped forward in real-time seconds, so the
    /// stove burns down, the room cools, wet logs finish drying and the lamp
    /// runs dry. Waking up in a cold cabin is the point of the wood supply.
    /// </summary>
    public class Bunk : MonoBehaviour, IInteractable
    {
        [Tooltip("Hour the player wakes up.")]
        public float wakeHour = 7f;

        [Header("Fade")]
        public float fadeSeconds = 0.7f;
        [Tooltip("Simulation step; smaller steps make the night smoother.")]
        public float stepSeconds = 1f;

        [Header("References")]
        public StoveController stove;
        public BurzhuykaStove burzhuyka;
        public Highlightable highlight;

        private bool sleeping;

        public bool CanInteract => !sleeping;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        public void OnFocusEnter()
        {
            highlight?.SetHighlight(true);
        }

        public void OnFocusExit()
        {
            highlight?.SetHighlight(false);
        }

        public void Interact(InteractionSystem source)
        {
            if (sleeping)
                return;

            StartCoroutine(Sleep());
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        public string Describe()
        {
            return "Топчан: E — спать до " + wakeHour.ToString("00") + ":00";
        }

        private IEnumerator Sleep()
        {
            sleeping = true;

            var fade = SleepFade.Instance;
            if (fade != null)
                yield return fade.FadeTo(1f, fadeSeconds);

            var clock = TimeAndWeatherSystem.Instance;
            float hours = NightLength(clock);
            float totalSeconds = clock != null && clock.dayLengthSeconds > 0f
                ? hours * clock.dayLengthSeconds / 24f
                : hours * 25f;

            var activeStove = stove != null
                ? stove
                : (burzhuyka == null ? FindAnyObjectByType<StoveController>() : null);
            var rack = FindAnyObjectByType<FirewoodRack>();
            var bucket = FindAnyObjectByType<Bucket>();
            var pot = FindAnyObjectByType<Pot>();
            var lamp = FindAnyObjectByType<KeroseneLamp>();
            var radio = FindAnyObjectByType<FieldRadio>();
            var thermo = FindAnyObjectByType<ThermoregulationSystem>();
            var survival = FindAnyObjectByType<SurvivalSystem>();

            burzhuyka?.SetSleeping(true);

            float remaining = Mathf.Max(0f, totalSeconds);
            while (remaining > 0f)
            {
                float step = Mathf.Min(Mathf.Max(0.05f, stepSeconds), remaining);
                clock?.Simulate(step);
                activeStove?.Simulate(step);
                burzhuyka?.Simulate(step);
                rack?.Simulate(step);
                bucket?.Simulate(step);
                pot?.Simulate(step);
                lamp?.Simulate(step);
                radio?.Simulate(step);
                survival?.Simulate(step);
                remaining -= step;
            }

            burzhuyka?.SetSleeping(false);

            if (thermo != null)
            {
                float room = burzhuyka != null
                    ? burzhuyka.RoomTemperature
                    : activeStove != null
                        ? activeStove.RoomTemperature
                        : clock != null ? clock.AmbientTemperature + 3f : -12f;

                if (room >= 15f)
                {
                    // A warm sleep: the body recovers.
                    thermo.bodyTemperature = Mathf.Max(thermo.bodyTemperature, 36.4f);
                }
                else
                {
                    // A cold night drains the body; the stove must outlast it.
                    thermo.bodyTemperature = Mathf.Clamp(
                        thermo.bodyTemperature - (15f - room) * 0.05f, 32f, 37f);
                }
            }

            SaveSystem.Instance?.Save();

            if (fade != null)
            {
                yield return new WaitForSeconds(0.2f);
                yield return fade.FadeTo(0f, fadeSeconds);
            }

            var hud = FindAnyObjectByType<WoodHud>();
            if (hud != null)
            {
                string report = "Проснулись в " + wakeHour.ToString("00") + ":00";
                if (burzhuyka != null)
                    report += " · в станции " + Mathf.RoundToInt(burzhuyka.RoomTemperature) + " °C";
                else if (activeStove != null)
                    report += " · в избе " + Mathf.RoundToInt(activeStove.RoomTemperature) + " °C";
                if (thermo != null)
                    report += " · тело " + Mathf.RoundToInt(thermo.bodyTemperature) + " °C";
                if (survival != null)
                    report += " · сытость " + Mathf.RoundToInt(survival.satiety * 100f) +
                              "% · жажда " + Mathf.RoundToInt(survival.thirst * 100f) + "%";
                hud.ShowSubtitle(report, 7f);
            }

            sleeping = false;
        }

        private float NightLength(TimeAndWeatherSystem clock)
        {
            if (clock == null)
                return 10f;

            float hour = Mathf.Repeat(clock.CurrentHour, 24f);
            return hour < wakeHour ? wakeHour - hour : 24f - hour + wakeHour;
        }
    }
}
