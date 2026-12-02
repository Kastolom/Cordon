using System.Collections;
using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Dead wolf: falls on its side, then the knife takes three cuts of meat.
    /// </summary>
    public class WolfCarcass : MonoBehaviour, IInteractable
    {
        public int meatPerCarcass = 3;
        public Highlightable highlight;
        public Vector3 fallAxis = Vector3.right;

        private AudioSource audioSource;

        public bool CanInteract => true;
        public bool IsHold => false;
        public float HoldDuration => 0f;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 0.5f;
            audioSource.maxDistance = 6f;
        }

        private void Start()
        {
            StartCoroutine(Fall());
        }

        private IEnumerator Fall()
        {
            Quaternion start = transform.rotation;
            Vector3 startPosition = transform.position;
            Vector3 axis = fallAxis.sqrMagnitude > 0.01f
                ? fallAxis.normalized
                : Vector3.right;

            Quaternion target = Quaternion.AngleAxis(82f, axis) * start;
            Vector3 targetPosition = startPosition + Vector3.up * 0.22f;

            float time = 0f;
            const float duration = 0.65f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / duration));
                transform.rotation = Quaternion.Slerp(start, target, t);
                transform.position = Vector3.Lerp(startPosition, targetPosition, t);
                yield return null;
            }

            transform.rotation = target;
            transform.position = targetPosition;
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
            var hands = source != null ? source.GetComponent<PlayerHands>() : null;
            if (hands == null)
                return;

            if (!hands.hasKnife)
            {
                Debug.Log("Волк: нужен нож, чтобы разделать тушу.");
                return;
            }

            hands.AddMeat(meatPerCarcass);
            if (audioSource != null)
                audioSource.PlayOneShot(SoundBank.Slice, 0.7f);

            Debug.Log("Волк: разделал тушу, мяса +" + meatPerCarcass + ".");
            Destroy(gameObject);
        }

        public void OnHoldComplete(InteractionSystem source)
        {
            // Tap-only.
        }
    }
}
