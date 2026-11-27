using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Builds the ashpit coal lumps at runtime and shows them by ash level.
    /// Nothing is serialized per lump, so the scene stays small.
    /// </summary>
    public class AshpitCoalField : MonoBehaviour
    {
        public StoveController stove;
        public Material coalMaterial;
        public int columns = 4;
        public int rows = 9;
        public int layers = 3;

        private GameObject[] coals;

        private void Awake()
        {
            Build();
        }

        public void Build()
        {
            if (coals != null)
                return;

            coals = new GameObject[columns * rows * layers];
            var random = new System.Random(7331);
            int index = 0;

            for (int layer = 0; layer < layers; layer++)
            {
                float y = 0.135f + layer * 0.050f;
                for (int iz = 0; iz < rows; iz++)
                {
                    float z = -0.34f + iz * 0.075f;
                    for (int ix = 0; ix < columns; ix++)
                    {
                        float x = -0.12f + ix * 0.080f;

                        var coal = GameObject.CreatePrimitive(PrimitiveType.Cube);
                        coal.name = "AshpitCoal_" + index;
                        coal.transform.position = new Vector3(
                            x + ((float)random.NextDouble() - 0.5f) * 0.012f,
                            y,
                            z + ((float)random.NextDouble() - 0.5f) * 0.012f);
                        coal.transform.rotation = Quaternion.Euler(
                            (float)random.NextDouble() * 40f,
                            (float)random.NextDouble() * 360f,
                            (float)random.NextDouble() * 40f);

                        float size = 0.038f + (float)random.NextDouble() * 0.012f;
                        coal.transform.localScale = new Vector3(size, size * 0.8f, size);

                        var collider = coal.GetComponent<Collider>();
                        if (collider != null)
                            Destroy(collider);

                        var renderer = coal.GetComponent<MeshRenderer>();
                        if (renderer != null && coalMaterial != null)
                            renderer.sharedMaterial = coalMaterial;

                        coal.transform.SetParent(transform, true);
                        coal.SetActive(false);
                        coals[index++] = coal;
                    }
                }
            }
        }

        private void Update()
        {
            if (stove == null || coals == null)
                return;

            int visible = Mathf.RoundToInt(Mathf.Clamp01(stove.ashLevel) * coals.Length);
            for (int i = 0; i < coals.Length; i++)
            {
                var coal = coals[i];
                if (coal == null)
                    continue;

                bool active = i < visible;
                if (coal.activeSelf != active)
                    coal.SetActive(active);
            }
        }
    }
}
