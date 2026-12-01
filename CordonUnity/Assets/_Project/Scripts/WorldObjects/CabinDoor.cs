using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Cabin door: E swings it open or shut around the hinge edge, with a
    /// procedural creak. The leaf collider blocks the doorway while closed.
    /// </summary>
    public class CabinDoor : MonoBehaviour, IInteractable
    {
        public float openAngle = -95f;
        public float swingSeconds = 0.8f;
        public bool open;
        public string label = "Дверь";

        private Quaternion closedRotation;
        private float progress;
        private AudioSource audioSource;
        private AudioClip creak;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Awake()
        {
            closedRotation = transform.rotation;

            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.5f;
            audioSource.maxDistance = 8f;
            creak = CreateCreak();
        }

        public void OnFocusEnter()
        {
        }

        public void OnFocusExit()
        {
        }

        public void Interact(InteractionSystem source)
        {
            open = !open;
            if (audioSource != null && creak != null)
            {
                audioSource.pitch = Random.Range(0.92f, 1.05f);
                audioSource.PlayOneShot(creak, 0.55f);
            }
            Debug.Log(label + (open ? " открыта." : " закрыта."));
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }

        private void Update()
        {
            float target = open ? 1f : 0f;
            progress = Mathf.MoveTowards(
                progress, target, Time.deltaTime / Mathf.Max(0.05f, swingSeconds));
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            transform.rotation = Quaternion.Euler(0f, openAngle * eased, 0f) * closedRotation;
        }

        /// <summary>Put the saved door back into its state without swinging.</summary>
        public void Restore(bool wantOpen)
        {
            open = wantOpen;
            progress = open ? 1f : 0f;
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            transform.rotation = Quaternion.Euler(0f, openAngle * eased, 0f) * closedRotation;
        }

        private static AudioClip CreateCreak()
        {
            const int rate = 22050;
            const float duration = 0.55f;
            int count = Mathf.CeilToInt(duration * rate);
            var data = new float[count];
            var rng = new System.Random(17);
            float lowPass = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float envelope = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / duration));
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lowPass += (white - lowPass) * 0.08f;
                float wobble = 0.6f + 0.4f * Mathf.Sin(t * 90f);
                data[i] = lowPass * envelope * wobble * 1.4f;
            }

            var clip = AudioClip.Create("DoorCreak", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
