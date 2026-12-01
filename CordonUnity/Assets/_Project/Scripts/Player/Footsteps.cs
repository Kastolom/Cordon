using Cordon.Core;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Footsteps on the surface under the player: snow, packed path or wooden
    /// boards. The stride comes from the travelled distance, the clip from the
    /// collider's material or name.
    /// </summary>
    public class Footsteps : MonoBehaviour
    {
        public FirstPersonController movement;
        public float snowVolume = 0.42f;
        public float packedVolume = 0.50f;
        public float woodVolume = 0.52f;

        private AudioSource source;
        private Vector3 lastPosition;
        private float travelled;
        private float warmup = 0.5f;

        /// <summary>Debug counter: steps actually played since the scene started.</summary>
        [System.NonSerialized] public int stepsPlayed;
        [System.NonSerialized] public string lastSurface = "—";

        /// <summary>Raised on every step: ground point, yaw and surface (0 snow, 1 packed, 2 wood).</summary>
        public event System.Action<Vector3, float, int> Stepped;

        private void Awake()
        {
            source = gameObject.GetComponent<AudioSource>();
            if (source == null)
                source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;

            lastPosition = transform.position;
        }

        private void Update()
        {
            if (movement == null)
                return;

            Vector3 position = transform.position;
            Vector3 delta = position - lastPosition;
            lastPosition = position;
            delta.y = 0f;

            // No step while the controller settles on spawn.
            if (warmup > 0f)
            {
                warmup -= Time.deltaTime;
                travelled = 0f;
                return;
            }

            // A teleport or a save load must not fire a step.
            if (delta.sqrMagnitude > 4f)
            {
                travelled = 0f;
                return;
            }

            if (delta.sqrMagnitude < 1e-6f)
                return;

            travelled += delta.magnitude;

            float speed = Mathf.Max(0.1f, movement.CurrentSpeed);
            float stride = Mathf.Lerp(
                0.55f, 1.00f, Mathf.Clamp01(speed / Mathf.Max(0.1f, movement.runSpeed)));

            if (travelled < stride)
                return;

            travelled = 0f;

            if (!Physics.Raycast(
                    position + Vector3.up * 0.5f, Vector3.down,
                    out var hit, 1.1f, ~0, QueryTriggerInteraction.Ignore))
                return;

            int surface = SurfaceOf(hit);
            AudioClip clip = ClipFor(surface, Random.Range(0, 4));
            if (clip == null)
                return;

            float volume = surface == 0
                ? snowVolume
                : surface == 1 ? packedVolume : woodVolume;

            source.pitch = Random.Range(0.94f, 1.06f);
            source.PlayOneShot(clip, volume * (movement.IsRunning ? 1.15f : 1f));

            stepsPlayed++;
            lastSurface = surface == 0 ? "снег" : surface == 1 ? "дорожка" : "доски";
            Stepped?.Invoke(hit.point, transform.eulerAngles.y, surface);
        }

        /// <summary>0 = snow, 1 = packed path, 2 = wooden boards.</summary>
        private static int SurfaceOf(RaycastHit hit)
        {
            var renderer = hit.collider.GetComponent<Renderer>();
            string material = renderer != null && renderer.sharedMaterial != null
                ? renderer.sharedMaterial.name
                : string.Empty;
            string name = hit.collider.gameObject.name;

            if (material.Contains("Packed") || name.Contains("Path"))
                return 1;
            if (material.Contains("Snow") || name.Contains("Snow"))
                return 0;
            return 2;
        }

        private static AudioClip ClipFor(int surface, int variant)
        {
            switch (surface)
            {
                case 0: return SoundBank.StepSnow(variant);
                case 1: return SoundBank.StepPacked(variant);
                default: return SoundBank.StepWood(variant);
            }
        }
    }
}
