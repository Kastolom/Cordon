using Cordon.Core;
using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Brings one wolf out of the eastern deadfall at night and takes it away
    /// at dawn. The wolf is not saved; like the hares, it belongs to the night.
    /// </summary>
    public class WolfSpawner : MonoBehaviour
    {
        public GameObject wolfPrefab;
        public Transform den;
        public Transform[] patrolPoints;
        public float spawnHour = 19f;
        public float despawnHour = 6f;
        public float firstSpawnDelay = 18f;
        public float retryDelay = 5f;

        private WolfAI current;
        private bool spawnedThisNight;
        private float timer;
        private TimeAndWeatherSystem clock;
        private FirstPersonController player;

        private void Start()
        {
            clock = TimeAndWeatherSystem.Instance;
            player = FindAnyObjectByType<FirstPersonController>();
            timer = firstSpawnDelay;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            if (clock == null)
                clock = TimeAndWeatherSystem.Instance;

            if (clock == null)
                return;

            bool night = clock.CurrentHour >= spawnHour || clock.CurrentHour < despawnHour;
            if (!night)
            {
                if (current != null)
                    Destroy(current.gameObject);
                current = null;
                spawnedThisNight = false;
                timer = firstSpawnDelay;
                return;
            }

            if (spawnedThisNight)
                return;

            timer -= dt;
            if (timer > 0f)
                return;

            if (wolfPrefab == null)
                return;

            Vector3 spawnPoint = den != null ? den.position : transform.position;
            if (player != null && FlatDistance(player.transform.position, spawnPoint) < 25f)
            {
                timer = retryDelay;
                return;
            }

            Spawn(spawnPoint);
        }

        private void Spawn(Vector3 point)
        {
            // Step out of the deadfall towards the first patrol point so the
            // wolf never appears inside the den props or snaps round on frame one.
            if (patrolPoints != null && patrolPoints.Length > 0 &&
                patrolPoints[0] != null)
            {
                Vector3 to = patrolPoints[0].position - point;
                to.y = 0f;
                if (to.sqrMagnitude > 0.01f)
                    point += to.normalized * 1.2f;
            }

            var wolf = Instantiate(wolfPrefab, point, wolfPrefab.transform.rotation);
            wolf.name = "SM_Wolf_01";

            AddBodyCollider(wolf);

            var ai = wolf.AddComponent<WolfAI>();
            ai.patrolPoints = patrolPoints;
            ai.Died += OnWolfDied;

            current = ai;
            spawnedThisNight = true;

            ai.Howl();

            var hud = FindAnyObjectByType<WoodHud>();
            hud?.ShowSubtitle("Где-то за бугром протяжно воет волк.", 5f);
        }

        private void OnWolfDied()
        {
            current = null;
            spawnedThisNight = true;

            var hud = FindAnyObjectByType<WoodHud>();
            hud?.ShowSubtitle("Волк убит. Тушу можно разделать ножом.", 4f);
        }

        private static void AddBodyCollider(GameObject wolf)
        {
            var body = new GameObject("WolfBody");
            body.transform.SetParent(wolf.transform, false);
            body.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

            var capsule = body.AddComponent<CapsuleCollider>();
            capsule.height = 0.95f;
            capsule.radius = 0.27f;
            capsule.center = new Vector3(0f, 0.45f, 0f);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
