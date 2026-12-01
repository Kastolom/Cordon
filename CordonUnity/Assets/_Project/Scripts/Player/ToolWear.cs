using System;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Sharpness of the axe and the bow saw. Work dulls them; a dull axe gives
    /// one log per buck, an almost dead one refuses, a dull saw cuts slower.
    /// The grindstone in the shed restores both.
    /// </summary>
    public class ToolWear : MonoBehaviour
    {
        public static ToolWear Instance { get; private set; }

        [Header("State")]
        [Range(0f, 1f)] public float axeSharpness = 1f;
        [Range(0f, 1f)] public float sawSharpness = 1f;

        [Header("Wear")]
        public float axeWearPerChop = 0.08f;
        public float sawWearPerCut = 0.06f;

        [Header("Thresholds")]
        [Range(0f, 1f)] public float axeOneLogThreshold = 0.35f;
        [Range(0f, 1f)] public float axeBrokenThreshold = 0.10f;
        [Range(0f, 1f)] public float sawBrokenThreshold = 0.15f;
        [Range(0f, 1f)] public float sharpenGain = 0.35f;

        public event Action Changed;

        public bool AxeUsable => axeSharpness > axeBrokenThreshold;
        public bool SawUsable => sawSharpness > sawBrokenThreshold;

        /// <summary>Logs a single buck gives: one when the axe is dull.</summary>
        public int ChopYield => axeSharpness <= axeOneLogThreshold ? 1 : 2;

        /// <summary>Hold time multiplier for sawing, 1 at full sharpness.</summary>
        public float SawTimeFactor => 1f + 0.8f * (1f - sawSharpness);

        private void Awake()
        {
            Instance = this;
        }

        public void WearAxe()
        {
            axeSharpness = Mathf.Clamp01(axeSharpness - axeWearPerChop);
            Changed?.Invoke();
        }

        public void WearSaw()
        {
            sawSharpness = Mathf.Clamp01(sawSharpness - sawWearPerCut);
            Changed?.Invoke();
        }

        public void Sharpen()
        {
            axeSharpness = Mathf.Clamp01(axeSharpness + sharpenGain);
            sawSharpness = Mathf.Clamp01(sawSharpness + sharpenGain);
            Changed?.Invoke();
        }

        /// <summary>Put the saved sharpness back.</summary>
        public void Restore(float axe, float saw)
        {
            axeSharpness = Mathf.Clamp01(axe);
            sawSharpness = Mathf.Clamp01(saw);
            Changed?.Invoke();
        }
    }
}
