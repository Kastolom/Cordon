using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Live hare: sits, hops in short steps around its home, and bolts into the
    /// forest when the player gets close. The mesh is a single body, so the hop
    /// is sold by the arc, the body pitch and a gradual turn.
    /// </summary>
    public class HareAI : MonoBehaviour
    {
        [Header("Home")]
        public float wanderRadius = 6f;
        public float retargetMin = 3f;
        public float retargetMax = 6f;

        [Header("Hop")]
        public float hopDistance = 0.30f;
        public float hopDuration = 0.22f;
        public float hopHeight = 0.09f;
        public float hopPitch = 7f;
        public float idlePause = 0.55f;
        public float sitChance = 0.35f;

        [Header("Turning")]
        public float turnRate = 180f;
        [Tooltip("The FBX mesh faces -Z; the movement heading follows +Z.")]
        public float modelYawOffset = 180f;

        [Header("Flee")]
        public float fleeRadius = 8f;
        public float fleeDistance = 0.62f;
        public float fleeDuration = 0.18f;
        public float fleePause = 0.05f;
        public float fleeTimeout = 10f;
        public float fleeSafeDistance = 25f;

        [Tooltip("Inactive carcass template cloned when the hare is shot.")]
        public GameObject carcassTemplate;

        private Vector3 home;
        private Vector3 wanderPoint;
        private float retargetTimer;
        private float heading;
        private Vector3 hopStart;
        private Vector3 hopTarget;
        private float hopTime;
        private bool hopping;
        private float pauseTimer;
        private bool fleeing;
        private float fleeTimer;
        private float snareCheck;
        private FirstPersonController player;
        private SnareTrap[] snares;
        private AudioSource audioSource;
        private bool rustled;
        private Quaternion baseRotation = Quaternion.identity;

        /// <summary>Debug: length of the last hop, for checking the gait.</summary>
        [System.NonSerialized] public float lastHopLength;

        private void Awake()
        {
            baseRotation = transform.rotation;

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
            heading = Random.Range(0f, 360f);
            pauseTimer = Random.Range(0.2f, 1.0f);
            PickWanderPoint();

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

            retargetTimer -= Time.deltaTime;
            if (!fleeing &&
                (retargetTimer <= 0f ||
                 FlatDistance(transform.position, wanderPoint) < 0.5f))
                PickWanderPoint();

            // Turn gradually towards the chosen direction, never in one snap.
            float desired = DesiredHeading(distance);
            heading = Mathf.MoveTowardsAngle(heading, desired, turnRate * Time.deltaTime);

            if (hopping)
            {
                hopTime += Time.deltaTime / hopDuration;
                float t = Mathf.Clamp01(hopTime);
                Vector3 position = Vector3.Lerp(hopStart, hopTarget, t);
                position.y += Mathf.Sin(t * Mathf.PI) * hopHeight;
                transform.position = position;

                if (hopTime >= 1f)
                {
                    hopping = false;
                    pauseTimer = fleeing
                        ? fleePause
                        : Random.Range(idlePause * 0.7f, idlePause * 1.4f);
                }
            }
            else
            {
                pauseTimer -= Time.deltaTime;
                if (pauseTimer <= 0f)
                    StartHop();
            }

            ApplyRotation();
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

        /// <summary>A pellet found the hare: leave a carcass for the knife.</summary>
        public void HitByShot()
        {
            if (carcassTemplate != null)
            {
                Vector3 spot = transform.position;
                spot.y = GroundHeight(spot) + 0.01f;
                var carcass = Instantiate(
                    carcassTemplate, spot, Quaternion.Euler(0f, heading, 0f));
                carcass.name = "SM_HareCarcass_01";
                carcass.SetActive(true);

                var highlight = carcass.GetComponent<Highlightable>();
                if (highlight != null)
                    highlight.renderers = carcass.GetComponentsInChildren<Renderer>(true);
            }

            Debug.Log("Заяц: подстрелен.");
            Destroy(gameObject);
        }

        /// <summary>A shot nearby: bolt even if the player is still far away.</summary>
        public void AlarmedByShot()
        {
            if (!fleeing)
                StartFlee();
        }

        private float DesiredHeading(float playerDistance)
        {
            if (fleeing || playerDistance < fleeRadius)
            {
                Vector3 away = player != null
                    ? transform.position - player.transform.position
                    : transform.forward;
                away.y = 0f;
                if (away.sqrMagnitude > 0.001f)
                    return Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
            }

            Vector3 toPoint = wanderPoint - transform.position;
            toPoint.y = 0f;
            if (toPoint.sqrMagnitude > 0.04f)
                return Mathf.Atan2(toPoint.x, toPoint.z) * Mathf.Rad2Deg;

            return heading;
        }

        private void StartHop()
        {
            float distance = hopDistance * Random.Range(0.85f, 1.15f);
            hopDuration = 0.22f;

            if (fleeing)
            {
                distance = fleeDistance * Random.Range(0.90f, 1.10f);
                hopDuration = fleeDuration;
            }
            else if (Random.value < sitChance)
            {
                // A short shuffle, almost on the spot.
                distance *= 0.25f;
                hopDuration = 0.20f;            }

            Vector3 direction = Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
            hopStart = transform.position;
            hopTarget = hopStart + direction * distance;
            hopTarget.y = GroundHeight(hopTarget);
            lastHopLength = distance;
            hopTime = 0f;
            hopping = true;
        }

        private void StartFlee()
        {
            fleeing = true;
            hopDuration = fleeDuration;
            pauseTimer = 0f;

            if (!rustled && audioSource != null && audioSource.isActiveAndEnabled)
            {
                rustled = true;
                audioSource.PlayOneShot(SoundBank.GrainRustle, 0.55f);
            }
        }

        private void PickWanderPoint()
        {
            bool farFromHome = Vector3.Distance(transform.position, home) > wanderRadius * 0.9f;
            float radius = farFromHome ? 2.0f : wanderRadius;
            Vector2 circle = Random.insideUnitCircle * radius;
            wanderPoint = home + new Vector3(circle.x, 0f, circle.y);
            retargetTimer = Random.Range(retargetMin, retargetMax);
        }

        private void ApplyRotation()
        {
            float pitch = 0f;
            if (hopping)
            {
                float t = Mathf.Clamp01(hopTime);
                // Nose dips on the take-off and the landing, rises mid-hop.
                pitch = (0.5f - Mathf.Abs(t - 0.5f)) * 2f * hopPitch;
            }

            transform.rotation =
                Quaternion.Euler(0f, heading + modelYawOffset, 0f) *
                Quaternion.Euler(pitch, 0f, 0f) *
                baseRotation;
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private static float GroundHeight(Vector3 point)
        {
            if (Physics.Raycast(point + Vector3.up * 1.5f, Vector3.down,
                    out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                return hit.point.y;

            return point.y;
        }
    }
}
