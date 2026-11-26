using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.Player
{
    /// <summary>
    /// Test aim point in the screen centre. A dim dot always sits there; when
    /// the interaction ray hits something it grows a warm ring. F1 toggles it
    /// together with the debug HUD.
    /// </summary>
    public class Crosshair : MonoBehaviour
    {
        public InteractionSystem interaction;
        public bool visible = true;
        public float dotSize = 6f;
        public float ringSize = 20f;

        private Texture2D dot;
        private Texture2D ring;

        private void Awake()
        {
            dot = MakeDisc(24, 0f, 0.55f);
            ring = MakeDisc(48, 0.62f, 0.95f);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                visible = !visible;
        }

        private void OnGUI()
        {
            if (!visible)
                return;

            bool hasTarget = interaction != null && interaction.Current != null;
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            float size = hasTarget ? dotSize * 1.25f : dotSize;
            GUI.color = hasTarget
                ? new Color(1f, 0.88f, 0.62f, 0.95f)
                : new Color(1f, 1f, 1f, 0.45f);
            GUI.DrawTexture(new Rect(cx - size * 0.5f, cy - size * 0.5f, size, size), dot);

            if (hasTarget)
            {
                GUI.color = new Color(1f, 0.78f, 0.38f, 0.85f);
                GUI.DrawTexture(
                    new Rect(cx - ringSize * 0.5f, cy - ringSize * 0.5f, ringSize, ringSize),
                    ring);
            }

            GUI.color = Color.white;
        }

        /// <summary>Soft ring or disc depending on the inner radius.</summary>
        private static Texture2D MakeDisc(int size, float inner, float outer)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;

            float c = (size - 1) * 0.5f;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - c) / c;
                    float dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    float alpha = Mathf.Clamp01((outer - d) / 0.10f);
                    if (inner > 0f)
                        alpha *= Mathf.Clamp01((d - inner) / 0.08f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }
    }
}
