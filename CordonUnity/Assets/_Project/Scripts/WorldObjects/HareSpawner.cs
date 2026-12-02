using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Keeps a couple of hares near the forest edge. Hares are not saved; if one
    /// bolts or is caught, a new one appears after a while.
    /// </summary>
    public class HareSpawner : MonoBehaviour
    {
        public GameObject harePrefab;
        public GameObject carcassTemplate;
        public Transform[] spawnPoints;
        public int maxHares = 2;
        public float respawnMin = 60f;
        public float respawnMax = 120f;

        private float timer = 10f;

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer > 0f)
                return;

            timer = Random.Range(respawnMin, respawnMax);

            if (harePrefab == null || spawnPoints == null || spawnPoints.Length == 0)
                return;

            var hares = FindObjectsByType<HareAI>(FindObjectsInactive.Exclude);
            if (hares.Length >= maxHares)
                return;

            var point = spawnPoints[Random.Range(0, spawnPoints.Length)];
            // Keep the FBX root's axis-conversion rotation; a yaw is applied by
            // the hare itself on its first hop.
            var hare = Instantiate(harePrefab, point.position, harePrefab.transform.rotation);
            hare.name = "SM_Hare_01";
            var hareAI = hare.AddComponent<HareAI>();
            hareAI.carcassTemplate = carcassTemplate;
        }
    }
}
