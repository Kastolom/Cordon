using Cordon.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Cordon.Player
{
    /// <summary>
    /// Footprints left on snow and packed paths. A fixed pool of quads is reused
    /// round-robin, each print fades out after a few minutes. Wooden floors and
    /// the shed get no prints.
    /// </summary>
    public class SnowTracks : MonoBehaviour
    {
        public Footsteps footsteps;
        public int maxPrints = 160;
        public float lifetime = 180f;
        public float fadeSeconds = 25f;
        public float printWidth = 0.16f;
        public float printLength = 0.28f;
        public float sideOffset = 0.12f;
        public float lift = 0.006f;
        public Color tint = new Color(0.50f, 0.58f, 0.70f, 0.55f);

        private Transform[] prints;
        private Renderer[] renderers;
        private float[] life;
        private MaterialPropertyBlock block;
        private Material material;
        private TimeAndWeatherSystem weather;
        private int next;
        private bool leftFoot;
        private bool ready;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static Mesh quad;

        private void Start()
        {
            if (footsteps == null)
                footsteps = GetComponent<Footsteps>();

            weather = TimeAndWeatherSystem.Instance;
            BuildMaterial();
            BuildPool();

            if (footsteps != null)
                footsteps.Stepped += OnStep;
        }

        private void OnDestroy()
        {
            if (footsteps != null)
                footsteps.Stepped -= OnStep;
            if (material != null)
                Destroy(material);
        }

        private void OnStep(Vector3 point, float yaw, int surface)
        {
            // 2 = wooden boards: no footprints indoors.
            if (surface == 2)
                return;

            bool packed = surface == 1;
            Print(
                point, yaw,
                packed ? printWidth * 0.85f : printWidth,
                packed ? printLength * 0.90f : printLength);
        }

        /// <summary>Leave a beast print: same pool, explicit width and length.</summary>
        public void Print(Vector3 point, float yaw, float width, float length)
        {
            if (!ready)
                return;

            var rotation = Quaternion.Euler(0f, yaw + Random.Range(-5f, 5f), 0f);
            Vector3 side = rotation * Vector3.right;
            leftFoot = !leftFoot;

            var position = point + side * (leftFoot ? -sideOffset : sideOffset);
            position.y += lift;

            int index = next;
            next = (next + 1) % maxPrints;

            var print = prints[index];
            print.gameObject.SetActive(true);
            print.position = position;
            print.rotation = rotation;

            float jitter = Random.Range(0.92f, 1.08f);
            print.localScale = new Vector3(width, 1f, length) * jitter;

            life[index] = lifetime;
            ApplyAlpha(index, 1f);
        }

        private void Update()
        {
            if (!ready)
                return;

            // Wind and fresh snow wipe the prints much faster than calm weather.
            float decay = weather != null ? weather.TrackDecay : 1f;

            for (int i = 0; i < maxPrints; i++)
            {
                if (life[i] <= 0f)
                    continue;

                life[i] -= Time.deltaTime * decay;
                if (life[i] <= 0f)
                {
                    prints[i].gameObject.SetActive(false);
                    continue;
                }

                ApplyAlpha(i, Mathf.Clamp01(life[i] / fadeSeconds));
            }
        }

        private void ApplyAlpha(int index, float alpha)
        {
            block.Clear();
            block.SetColor(BaseColorId, new Color(tint.r, tint.g, tint.b, tint.a * alpha));
            renderers[index].SetPropertyBlock(block);
        }

        private void BuildPool()
        {
            prints = new Transform[maxPrints];
            renderers = new Renderer[maxPrints];
            life = new float[maxPrints];
            block = new MaterialPropertyBlock();

            var root = new GameObject("Footprints").transform;

            for (int i = 0; i < maxPrints; i++)
            {
                var go = new GameObject("Footprint_" + i);
                go.transform.SetParent(root, false);

                var filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = QuadMesh();

                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                prints[i] = go.transform;
                renderers[i] = renderer;
                go.SetActive(false);
            }

            ready = true;
        }

        private void BuildMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            material = new Material(shader);
            material.name = "Mat_Footprint";
            material.SetTexture("_BaseMap", BuildSoleTexture());
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", 0.05f);
            material.SetColor("_BaseColor", Color.white);

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>Flat 1 x 1 quad in the XZ plane, normal up, toe towards +Z.</summary>
        private static Mesh QuadMesh()
        {
            if (quad != null)
                return quad;

            quad = new Mesh { name = "FootprintQuad" };
            quad.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, 0.5f),
                new Vector3(-0.5f, 0f, 0.5f),
            };
            quad.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f),
            };
            quad.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            return quad;
        }

        /// <summary>Boot sole with a waist, a wide toe, a heel and tread grooves.</summary>
        private static Texture2D BuildSoleTexture()
        {
            const int width = 64;
            const int height = 128;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = "T_Footprint";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (float)y / (height - 1);          // 0 heel, 1 toe
                float halfWidth;
                if (v > 0.62f)
                    halfWidth = Mathf.Lerp(0.56f, 0.86f, Mathf.SmoothStep(0f, 1f, (v - 0.62f) / 0.38f));
                else if (v > 0.34f)
                    halfWidth = Mathf.Lerp(0.50f, 0.56f, (v - 0.34f) / 0.28f);
                else
                    halfWidth = Mathf.Lerp(0.64f, 0.72f, Mathf.SmoothStep(0f, 1f, v / 0.34f));

                for (int x = 0; x < width; x++)
                {
                    float u = ((float)x / (width - 1) - 0.5f) * 2f;
                    float edge = 1f - Mathf.SmoothStep(0.70f, 1.0f, Mathf.Abs(u) / halfWidth);
                    float tread = 0.70f + 0.30f * Mathf.Abs(Mathf.Sin(v * Mathf.PI * 10f));
                    // A soft gap between the heel block and the sole.
                    float heelGap = 1f - 0.55f * Mathf.Exp(-Mathf.Pow((v - 0.33f) / 0.035f, 2f));
                    float alpha = edge * tread * heelGap * 0.85f;
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            return texture;
        }
    }
}
