using System.Collections;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Full-screen black fade used while sleeping. Drawn in IMGUI like the rest
    /// of the prototype HUD, so it needs no canvas and no prefab.
    /// </summary>
    public class SleepFade : MonoBehaviour
    {
        public static SleepFade Instance { get; private set; }

        private float alpha;

        private void Awake()
        {
            Instance = this;
        }

        private void OnGUI()
        {
            if (alpha <= 0.001f)
                return;

            var previous = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
            GUI.DrawTexture(
                new Rect(0f, 0f, Screen.width, Screen.height),
                Texture2D.whiteTexture);
            GUI.color = previous;
        }

        /// <summary>Fades the screen to the target alpha over the given seconds.</summary>
        public IEnumerator FadeTo(float target, float seconds)
        {
            float start = alpha;
            float duration = Mathf.Max(0.01f, seconds);
            float elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                alpha = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }

            alpha = target;
        }
    }
}
