using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Keeps the first-person arms readable in the dark without a camera lamp:
    /// a faint self-illumination on the hand materials. No light reaches the
    /// world, unlike the old ViewmodelLight.
    /// </summary>
    public class ViewmodelGlow : MonoBehaviour
    {
        [Range(0f, 0.5f)] public float amount = 0.16f;

        private void Awake()
        {
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                foreach (var material in renderer.materials)
                {
                    if (material == null || !material.HasProperty("_EmissionColor"))
                        continue;

                    var baseColor = material.HasProperty("_BaseColor")
                        ? material.GetColor("_BaseColor")
                        : Color.white;
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor",
                        new Color(baseColor.r * amount, baseColor.g * amount, baseColor.b * amount));
                }
            }
        }
    }
}
