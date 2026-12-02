using System.Collections;
using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// "Angara" transmitter. It needs the running generator, the fuse block and
    /// a tuned 4.8 MHz vernier. Without the mast it can only give a test carrier;
    /// with the mast (next step) it sends the distress signal.
    /// </summary>
    public class TransmitterController : MonoBehaviour, IInteractable
    {
        [Header("Band")]
        public float bandMin = 3.5f;
        public float bandMax = 5.5f;
        public float stationFrequency = 4.8f;
        public float tolerance = 0.06f;
        [Range(0f, 1f)] public float tuning = 0.65f;

        [Header("State")]
        public bool antennaConnected;
        public bool signalSent;

        [Header("Visuals")]
        public Transform switchLever;
        public Highlightable highlight;

        public float Frequency => Mathf.Lerp(bandMin, bandMax, tuning);
        public bool IsTuned => Mathf.Abs(Frequency - stationFrequency) <= tolerance;
        public bool IsPowered => generator != null && generator.IsRunning;
        public bool HasFuses => parts != null && parts.fuses;

        private GeneratorController generator;
        private MeteoParts parts;
        private WoodHud hud;
        private AudioSource oneShot;
        private Light indicator;
        private Quaternion switchBase;
        private bool switchKnown;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Awake()
        {
            oneShot = gameObject.AddComponent<AudioSource>();
            oneShot.playOnAwake = false;
            oneShot.spatialBlend = 1f;
            oneShot.minDistance = 1f;
            oneShot.maxDistance = 18f;
            oneShot.rolloffMode = AudioRolloffMode.Linear;
            oneShot.volume = 0.7f;

            var lightGo = new GameObject("TransmitterLamp");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.localPosition = new Vector3(0.155f, -0.198f, 0.355f);
            indicator = lightGo.AddComponent<Light>();
            indicator.type = LightType.Point;
            indicator.color = new Color(1f, 0.42f, 0.16f);
            indicator.range = 0.9f;
            indicator.intensity = 0f;
            indicator.shadows = LightShadows.None;
            indicator.enabled = false;
        }

        private void Start()
        {
            Bind();
            if (switchLever != null)
            {
                switchBase = switchLever.localRotation;
                switchKnown = true;
            }
        }

        private void Bind()
        {
            if (parts == null)
            {
                var player = FindAnyObjectByType<FirstPersonController>();
                if (player != null)
                    parts = player.GetComponent<MeteoParts>();
            }

            if (generator == null)
                generator = FindAnyObjectByType<GeneratorController>();

            if (hud == null)
                hud = FindAnyObjectByType<WoodHud>();
        }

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
            Bind();

            if (!IsPowered)
            {
                Fail("Передатчик: нет питания — запусти генератор.");
                return;
            }

            if (!HasFuses)
            {
                Fail("Передатчик: нет предохранителей.");
                return;
            }

            if (!IsTuned)
            {
                Fail("Передатчик: настрой частоту на 4.8.");
                return;
            }

            if (!antennaConnected)
            {
                StartCoroutine(TestCarrier());
                Debug.Log("Передатчик: несущая есть, антенна не подключена.");
                hud?.ShowSubtitle(
                    "Передатчик исправен. Для сигнала нужна антенная мачта.", 4f);
                return;
            }

            signalSent = true;
            StartCoroutine(SendSignal());
            Debug.Log("Передатчик: сигнал на 4.8 МГц отправлен.");
            hud?.ShowSubtitle(
                "Сигнал ушёл на 4.8. Разведи сигнальный костёр в ясную погоду.", 5f);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        private void Fail(string message)
        {
            Debug.Log(message);
            hud?.ShowSubtitle(message, 3f);
        }

        private IEnumerator TestCarrier()
        {
            SetSwitch(true);
            SetLamp(true);
            oneShot.PlayOneShot(SoundBank.TransmitterCarrier, 0.7f);
            yield return new WaitForSeconds(1.7f);
            SetLamp(false);
            SetSwitch(false);
        }

        private IEnumerator SendSignal()
        {
            SetSwitch(true);
            SetLamp(true);
            oneShot.PlayOneShot(SoundBank.TransmitterCarrier, 0.75f);
            yield return new WaitForSeconds(0.4f);
            oneShot.PlayOneShot(SoundBank.TransmitterMorse, 0.75f);
            yield return new WaitForSeconds(2.2f);
            SetLamp(false);
            SetSwitch(false);
        }

        private void SetSwitch(bool on)
        {
            if (!switchKnown || switchLever == null)
                return;

            switchLever.localRotation = switchBase *
                Quaternion.Euler(on ? -26f : 0f, 0f, 0f);
        }

        private void SetLamp(bool on)
        {
            if (indicator == null)
                return;

            indicator.enabled = on;
            indicator.intensity = on ? 0.9f : 0f;
        }

        public void Restore(float savedTuning, bool antenna, bool sent)
        {
            tuning = Mathf.Clamp01(savedTuning);
            antennaConnected = antenna;
            signalSent = sent;
        }

        /// <summary>Short status for the debug HUD.</summary>
        public string DescribeShort()
        {
            if (!IsPowered)
                return "нет пит.";
            if (!HasFuses)
                return "нет предохр.";
            if (!IsTuned)
                return Frequency.ToString("F1");
            if (signalSent)
                return "сигнал";
            return antennaConnected ? "готов" : "нет ант.";
        }
    }
}
