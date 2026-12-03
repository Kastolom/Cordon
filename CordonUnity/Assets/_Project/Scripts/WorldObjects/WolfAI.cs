using System;
using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Night wolf: patrols the eastern tree line, stalks the ranger outside the
    /// fenced yard, and attacks if he lingers in the open. The body is one mesh;
    /// the lunge and the pitch sell the movement.
    /// </summary>
    public class WolfAI : MonoBehaviour
    {
        public enum WolfState
        {
            Patrol,
            Stalk,
            Attack,
            Retreat,
            Flee,
            Dead,
        }

        [Header("Patrol")]
        public Transform[] patrolPoints;
        public float patrolSpeed = 1.15f;
        public float stalkSpeed = 2.1f;
        public float lungeSpeed = 5.5f;
        public float turnRate = 240f;
        public float idleMin = 1.5f;
        public float idleMax = 4.0f;

        [Header("Senses")]
        public float sightRadius = 35f;
        public float meatSightRadius = 50f;
        public float attackRadius = 6.5f;
        public float biteRadius = 1.9f;

        [Header("Safe yard")]
        public Vector3 yardCenter = new Vector3(1.9f, 0f, -2.5f);
        public Vector3 yardSize = new Vector3(10.4f, 0f, 9.8f);

        [Header("Body")]
        [Tooltip("The FBX mesh faces -Z; the movement heading follows +Z.")]
        public float modelYawOffset = 180f;
        public float lungePitch = 8f;

        public event Action Died;

        /// <summary>The single wolf currently alive, for the debug HUD.</summary>
        public static WolfAI Active { get; private set; }

        public WolfState State => state;
        public bool IsDead => state == WolfState.Dead;
        public Vector3 ShotPoint => transform.position + Vector3.up * 0.45f;
        public float ShotRadius => 0.34f;

        private WolfState state = WolfState.Patrol;
        private FirstPersonController player;
        private PlayerHands hands;
        private TimeAndWeatherSystem clock;
        private SnowTracks tracks;
        private AudioSource audioSource;
        private Quaternion baseRotation = Quaternion.identity;
        private float heading;
        private int patrolIndex;
        private float pauseTimer;
        private float attackCooldown;
        private float howlTimer;
        private float growlTimer;
        private float stateTimer;
        private float lungeTimer;
        private Vector3 lungeStart;
        private Vector3 lungeTarget;
        private Vector3 lastPrint;
        private bool hasPrinted;
        private float spawnTime;

        private void OnEnable()
        {
            Active = this;
        }

        private void OnDisable()
        {
            if (Active == this)
                Active = null;
        }

        private void Awake()
        {
            float yaw = transform.eulerAngles.y;
            baseRotation = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f)) *
                           transform.rotation;
            heading = yaw;

            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.minDistance = 2f;
            audioSource.maxDistance = 60f;
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.volume = 0.8f;

            howlTimer = UnityEngine.Random.Range(8f, 18f);
            spawnTime = Time.time;
        }

        private void Start()
        {
            player = FindAnyObjectByType<FirstPersonController>();
            if (player != null)
                hands = player.GetComponent<PlayerHands>();
            clock = TimeAndWeatherSystem.Instance;
            tracks = FindAnyObjectByType<SnowTracks>();
            lastPrint = transform.position;

            FaceFirstPatrolPoint();
            ApplyRotation();

            Debug.Log("Волк: вышел к бурелому.");
        }

        private void FaceFirstPatrolPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0)
                return;

            var point = patrolPoints[0];
            if (point == null)
                return;

            Vector3 to = point.position - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
                heading = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        }

        private void Update()
        {
            if (state == WolfState.Dead)
                return;

            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            if (clock == null)
                clock = TimeAndWeatherSystem.Instance;

            if (clock != null && !IsNight(clock.CurrentHour) && state != WolfState.Flee)
                StartFlee(3f);

            attackCooldown -= dt;
            howlTimer -= dt;
            growlTimer -= dt;

            float distance = player != null
                ? FlatDistance(transform.position, player.transform.position)
                : 999f;
            bool playerSafe = player != null && IsInsideYard(player.transform.position);
            bool seesPlayer = player != null && !playerSafe && distance <= DetectRadius();

            switch (state)
            {
                case WolfState.Patrol:
                    Patrol(dt, distance, playerSafe, seesPlayer);
                    break;
                case WolfState.Stalk:
                    Stalk(dt, distance, playerSafe, seesPlayer);
                    break;
                case WolfState.Attack:
                    Attack(dt);
                    break;
                case WolfState.Retreat:
                    Retreat(dt);
                    break;
                case WolfState.Flee:
                    Flee(dt);
                    break;
            }

            EmitTracks();
            ApplyRotation();
        }

        // ------------------------------------------------------------ states

        private void Patrol(float dt, float distance, bool playerSafe, bool seesPlayer)
        {
            if (seesPlayer)
            {
                state = WolfState.Stalk;
                return;
            }

            if (patrolPoints == null || patrolPoints.Length == 0)
                return;

            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                return;
            }

            var target = patrolPoints[patrolIndex];
            if (target != null && FlatDistance(transform.position, target.position) > 1.1f)
            {
                MoveTowards(target.position, patrolSpeed, dt);
                return;
            }

            pauseTimer = UnityEngine.Random.Range(idleMin, idleMax);
            patrolIndex = (patrolIndex + 1) % patrolPoints.Length;

            if (howlTimer <= 0f)
                Howl();
        }

        private void Stalk(float dt, float distance, bool playerSafe, bool seesPlayer)
        {
            if (player == null || playerSafe || distance > sightRadius * 1.4f)
            {
                state = WolfState.Patrol;
                return;
            }

            if (distance <= attackRadius && attackCooldown <= 0f)
            {
                StartAttack();
                return;
            }

            MoveTowards(player.transform.position, stalkSpeed, dt);

            if (distance < 18f && growlTimer <= 0f)
            {
                Play(SoundBank.WolfGrowl, 0.65f);
                growlTimer = UnityEngine.Random.Range(4f, 7f);
            }

            if (howlTimer <= 0f)
                Howl();
        }

        private void StartAttack()
        {
            if (player == null)
            {
                state = WolfState.Patrol;
                return;
            }

            state = WolfState.Attack;
            lungeTimer = 0f;
            lungeStart = transform.position;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            if (distance < 0.01f)
                toPlayer = Vector3.forward;

            lungeTarget = transform.position +
                          toPlayer.normalized * Mathf.Max(0.5f, distance - 0.5f);
            lungeTarget.y = GroundHeight(lungeTarget);

            heading = Mathf.Atan2(toPlayer.x, toPlayer.z) * Mathf.Rad2Deg;
            Play(SoundBank.WolfSnarl, 0.75f);
        }

        private void Attack(float dt)
        {
            lungeTimer += dt / 0.32f;
            float t = Mathf.Clamp01(lungeTimer);
            Vector3 position = Vector3.Lerp(lungeStart, lungeTarget, t);
            position.y = GroundHeight(position) + Mathf.Sin(t * Mathf.PI) * 0.10f;
            transform.position = position;

            if (player != null)
            {
                Vector3 to = player.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                {
                    float desired = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
                    heading = Mathf.MoveTowardsAngle(heading, desired, turnRate * 1.5f * dt);
                }
            }

            if (t < 1f)
                return;

            if (player != null &&
                FlatDistance(transform.position, player.transform.position) <= biteRadius)
            {
                Bite();
            }

            state = WolfState.Retreat;
            stateTimer = 2.2f;
            attackCooldown = UnityEngine.Random.Range(7f, 10f);
        }

        private void Retreat(float dt)
        {
            if (player == null)
            {
                state = WolfState.Patrol;
                return;
            }

            Vector3 away = transform.position - player.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f)
                away = Vector3.forward;

            Vector3 target = OutsideYard(transform.position + away.normalized * 6f, 1.5f);
            MoveTowards(target, stalkSpeed, dt);

            stateTimer -= dt;
            if (stateTimer > 0f)
                return;

            state = IsInsideYard(player.transform.position)
                ? WolfState.Patrol
                : WolfState.Stalk;
        }

        private void Flee(float dt)
        {
            if (player != null)
            {
                Vector3 away = transform.position - player.transform.position;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f)
                    away = Vector3.forward;

                MoveTowards(
                    OutsideYard(transform.position + away.normalized * 10f, 1.5f),
                    lungeSpeed * 0.8f, dt);
            }

            stateTimer -= dt;
            if (stateTimer <= 0f ||
                (player != null &&
                 FlatDistance(transform.position, player.transform.position) > 45f))
            {
                Destroy(gameObject);
            }
        }

        private void Bite()
        {
            if (player == null)
                return;

            Vector3 away = player.transform.position - transform.position;
            away.y = 0f;

            var movement = player.GetComponent<FirstPersonController>();
            if (movement != null)
                movement.Knockback(away, 0.7f);

            var thermo = player.GetComponent<ThermoregulationSystem>();
            if (thermo != null)
                thermo.BiteWound();

            Play(SoundBank.WolfBite, 0.9f);
            Debug.Log("Волк: укус.");
        }

        // ------------------------------------------------------------ combat

        public void AlarmedByShot()
        {
            if (state == WolfState.Dead || state == WolfState.Flee)
                return;

            Play(SoundBank.WolfSnarl, 0.6f);
            StartFlee(12f);
        }

        /// <summary>A pellet found the wolf: a close hit kills, a far one wounds.</summary>
        public void HitByShot(float distance)
        {
            if (state == WolfState.Dead)
                return;

            if (distance <= 15f)
            {
                Die();
                return;
            }

            Play(SoundBank.WolfYelp, 0.9f);
            Debug.Log("Волк: ранен и уходит.");
            StartFlee(20f);
        }

        public void Howl()
        {
            if (state == WolfState.Dead)
                return;

            Play(SoundBank.WolfHowl, 0.8f);
            howlTimer = UnityEngine.Random.Range(25f, 50f);
        }

        private void StartFlee(float seconds)
        {
            state = WolfState.Flee;
            stateTimer = seconds;
        }

        private void Die()
        {
            state = WolfState.Dead;
            Play(SoundBank.WolfYelp, 1f);

            var highlight = GetComponent<Highlightable>();
            if (highlight == null)
                highlight = gameObject.AddComponent<Highlightable>();
            highlight.renderers = GetComponentsInChildren<Renderer>(true);

            var carcass = GetComponent<WolfCarcass>();
            if (carcass == null)
                carcass = gameObject.AddComponent<WolfCarcass>();
            carcass.highlight = highlight;
            carcass.fallAxis = MovementForward();

            Died?.Invoke();
            Debug.Log("Волк: убит.");
            enabled = false;
        }

        // ------------------------------------------------------------ motion

        private void MoveTowards(Vector3 target, float speed, float dt)
        {
            Vector3 to = target - transform.position;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f)
                return;

            float desired = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            heading = Mathf.MoveTowardsAngle(heading, desired, turnRate * dt);

            Vector3 direction = new Vector3(
                Mathf.Sin(heading * Mathf.Deg2Rad), 0f,
                Mathf.Cos(heading * Mathf.Deg2Rad));

            Vector3 step = direction * (speed * dt);
            Vector3 origin = transform.position + Vector3.up * 0.5f;
            var hits = Physics.SphereCastAll(
                origin, 0.28f, direction, step.magnitude + 0.5f,
                ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.transform.IsChildOf(transform))
                    continue;

                Vector3 side = Vector3.Cross(Vector3.up, direction).normalized;
                float sign = Vector3.Dot(side, hit.normal) >= 0f ? 1f : -1f;
                Vector3 steer = (direction * 0.25f + side * sign * 0.75f).normalized;
                float steerHeading = Mathf.Atan2(steer.x, steer.z) * Mathf.Rad2Deg;
                heading = Mathf.MoveTowardsAngle(heading, steerHeading, turnRate * dt);
                step = steer * (speed * dt);
                break;
            }

            Vector3 next = transform.position + step;
            next.y = GroundHeight(next);
            transform.position = next;
        }

        private void ApplyRotation()
        {
            float pitch = 0f;
            if (state == WolfState.Attack)
                pitch = Mathf.Sin(Mathf.Clamp01(lungeTimer) * Mathf.PI) * lungePitch;
            else if (state == WolfState.Stalk || state == WolfState.Patrol)
                pitch = Mathf.Sin((Time.time - spawnTime) * 7f) * 1.2f;

            transform.rotation =
                Quaternion.Euler(0f, heading + modelYawOffset, 0f) *
                Quaternion.Euler(pitch, 0f, 0f) *
                baseRotation;
        }

        private void EmitTracks()
        {
            if (tracks == null)
                return;

            if (hasPrinted && FlatDistance(transform.position, lastPrint) < 0.65f)
                return;

            tracks.Print(transform.position, heading, 0.11f, 0.20f);
            lastPrint = transform.position;
            hasPrinted = true;
        }

        private bool IsInsideYard(Vector3 point)
        {
            return Mathf.Abs(point.x - yardCenter.x) <= yardSize.x * 0.5f &&
                   Mathf.Abs(point.z - yardCenter.z) <= yardSize.z * 0.5f;
        }

        private Vector3 OutsideYard(Vector3 point, float margin)
        {
            float halfX = yardSize.x * 0.5f + margin;
            float halfZ = yardSize.z * 0.5f + margin;
            float dx = point.x - yardCenter.x;
            float dz = point.z - yardCenter.z;

            if (Mathf.Abs(dx) >= halfX || Mathf.Abs(dz) >= halfZ)
                return point;

            float pushX = halfX - Mathf.Abs(dx);
            float pushZ = halfZ - Mathf.Abs(dz);

            if (pushX < pushZ)
                point.x = yardCenter.x + Mathf.Sign(dx == 0f ? 1f : dx) * halfX;
            else
                point.z = yardCenter.z + Mathf.Sign(dz == 0f ? 1f : dz) * halfZ;

            return point;
        }

        private Vector3 MovementForward()
        {
            return new Vector3(
                Mathf.Sin(heading * Mathf.Deg2Rad), 0f,
                Mathf.Cos(heading * Mathf.Deg2Rad));
        }

        private float DetectRadius()
        {
            return hands != null && hands.meat > 0 ? meatSightRadius : sightRadius;
        }

        private float GroundHeight(Vector3 point)
        {
            var hits = Physics.RaycastAll(
                point + Vector3.up * 1.5f, Vector3.down, 3f,
                ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider == null || hit.transform.IsChildOf(transform))
                    continue;
                return hit.point.y;
            }

            return point.y;
        }

        private void Play(AudioClip clip, float volume)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip, volume);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        public static bool IsNight(float hour)
        {
            return hour >= 19f || hour < 6f;
        }

        public string Describe()
        {
            switch (state)
            {
                case WolfState.Patrol: return "рыщет";
                case WolfState.Stalk: return "идёт по следу";
                case WolfState.Attack: return "бросок";
                case WolfState.Retreat: return "отходит";
                case WolfState.Flee: return "уходит";
                default: return "убит";
            }
        }
    }
}
