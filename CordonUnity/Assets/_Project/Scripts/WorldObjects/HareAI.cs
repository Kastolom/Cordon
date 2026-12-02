using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Live hare: sits and twitches its ears, hops around its home, and bolts
    /// into the forest when the player gets close. Legs are separate child
    /// meshes animated by code, no rig.
    /// </summary>
    public class HareAI : MonoBehaviour
    {
        [Header("Home")]
        public float wanderRadius = 6f;

        [Header("Hop")]
        public float hopDistance = 0.30f;
        public float hopDuration = 0.22f;
        public float hopHeight = 0.09f;
        public float idlePause = 0.55f;
        public float sitChance = 0.35f;

        [Header("Flee")]
        public float fleeRadius = 8f;
        public float fleeDistance = 0.62f;
        public float fleePause = 0.05f;
        public float fleeTimeout = 10f;
        public float fleeSafeDistance = 25f;

        private Transform earL;
        private Transform earR;
        private Transform legFL;
        private Transform legFR;
        private Transform legBL;
        private Transform legBR;
        private Transform tail;

        private Vector3 home;
        private Vector3 hopStart;
        private Vector3 hopTarget;
        private float hopTime;
        private bool hopping;
        private float pauseTimer;
        private bool fleeing;
        private float fleeTimer;
        private float seed;
        private float snareCheck;
        private FirstPersonController player;
        private SnareTrap[] snares;
        private AudioSource audioSource;
        private bool rustled;
        private Quaternion baseRotation = Quaternion.identity;

        private void Awake()
        {
            baseRotation = transform.rotation;

            earL = transform.Find("Hare_EarL");
            earR = transform.Find("Hare_EarR");
            legFL = transform.Find("Hare_LegFL");
            legFR = transform.Find("Hare_LegFR");
            legBL = transform.Find("Hare_LegBL");
            legBR = transform.Find("Hare_LegBR");
            tail = transform.Find("Hare_Tail");

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 1f;
            audioSource.maxDistance = 14f;
            audioSource.volume = 0.5f;
            audioSource.enabled = true;
        }

        private void Start()
        {
            home = transform.position;
            seed = Random.value * 10f;
            pauseTimer = Random.Range(0.2f, 1.0f);

            player = FindAnyObjectByType<FirstPersonController>();
            snares = FindObjectsByType<SnareTrap>(FindObjectsInactive.Exclude);
        }

        private void Update()
        {
            CheckSnare();

            float distance = player != null
                ? Vector3.Distance(transform.position, player.transform.position)
                : 999f;

            if (!fleeing && distance < fleeRadius)
                StartFlee();

            if (fleeing)
            {
                fleeTimer += Time.deltaTime;
                if (fleeTimer > fleeTimeout ||
                    Vector3.Distance(transform.position, home) > fleeSafeDistance)
                {
                    Destroy(gameObject);
                    return;
                }
            }

            if (hopping)
            {
                hopTime += Time.deltaTime / hopDuration;
                Vector3 position = Vector3.Lerp(hopStart, hopTarget, Mathf.Clamp01(hopTime));
                position.y += Mathf.Sin(Mathf.Clamp01(hopTime) * Mathf.PI) * hopHeight;
                transform.position = position;

                if (hopTime >= 1f)
                {
                    hopping = false;
                    pauseTimer = fleeing ? fleePause : Random.Range(idlePause * 0.7f, idlePause * 1.4f);
                }
            }
            else
            {
                pauseTimer -= Time.deltaTime;
                if (pauseTimer <= 0f)
                    StartHop(distance);
            }

            AnimateLegs();
            AnimateEars();
        }

        private void CheckSnare()
        {
            if (snares == null)
                return;

            snareCheck -= Time.deltaTime;
            if (snareCheck > 0f)
                return;

            snareCheck = 0.2f;
            foreach (var snare in snares)
            {
                if (snare == null || !snare.armed)
                    continue;

                Vector3 delta = snare.transform.position - transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > 0.7f * 0.7f)
                    continue;

                snare.CatchHare();
                Destroy(gameObject);
                return;
            }
        }

        private void StartHop(float playerDistance)
        {
            Vector3 origin = transform.position;
            Vector3 target;

            if (fleeing || playerDistance < fleeRadius)
            {
                Vector3 away = player != null
                    ? transform.position - player.transform.position
                    : transform.forward;
                away.y = 0f;
                target = origin + away.normalized * fleeDistance;
                hopTarget = target;
                hopDuration = 0.18f;
            }
            else if (Random.value < sitChance)
            {
                // Just a small shuffle in place.
                target = origin + Random.insideUnitSphere * 0.15f;
                hopTarget = target;
                hopDuration = 0.20f;
            }
            else
            {
                Vector2 circle = Random.insideUnitCircle * wanderRadius;
                target = home + new Vector3(circle.x, 0f, circle.y);
                hopTarget = target;
                hopDuration = 0.22f;
            }

            target.y = GroundHeight(target);
            hopStart = origin;
            hopTarget = target;
            hopTime = 0f;
            hopping = true;

            Vector3 direction = target - origin;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Euler(
                    0f, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, 0f) *
                    baseRotation;
        }

        private void StartFlee()
        {
            fleeing = true;
            hopDuration = 0.18f;
            pauseTimer = 0f;

            if (!rustled && audioSource != null && audioSource.isActiveAndEnabled)
            {
                rustled = true;
                audioSource.PlayOneShot(SoundBank.GrainRustle, 0.55f);
            }
        }

        private static float GroundHeight(Vector3 point)
        {
            if (Physics.Raycast(point + Vector3.up * 1.5f, Vector3.down,
                    out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;

            return point.y;
        }

        private void AnimateLegs()
        {
            float swing = hopping ? Mathf.Sin(Mathf.Clamp01(hopTime) * Mathf.PI) : 0f;
            float front = swing * 38f;
            float hind = swing * -34f;

            if (legFL != null) legFL.localRotation = Quaternion.Euler(front, 0f, 0f);
            if (legFR != null) legFR.localRotation = Quaternion.Euler(-front * 0.85f, 0f, 0f);
            if (legBL != null) legBL.localRotation = Quaternion.Euler(hind, 0f, 0f);
            if (legBR != null) legBR.localRotation = Quaternion.Euler(-hind * 0.85f, 0f, 0f);
            if (tail != null)
                tail.localRotation = Quaternion.Euler(swing * -12f, 0f, 0f);
        }

        private void AnimateEars()
        {
            float twitch = Mathf.Sin(Time.time * 2.6f + seed) * (fleeing ? 4f : 7f);
            float pinned = fleeing ? -48f : 0f;
            if (earL != null)
                earL.localRotation = Quaternion.Euler(pinned + twitch, 0f, -4f);
            if (earR != null)
                earR.localRotation = Quaternion.Euler(pinned - twitch, 0f, 4f);
        }
    }
}
