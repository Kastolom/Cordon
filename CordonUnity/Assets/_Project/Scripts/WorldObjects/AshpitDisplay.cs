using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Shows a handful of coal lumps in the ashpit drawer as it fills with ash.
    /// Plain primitives; no colliders, so they never block the drawer itself.
    /// </summary>
    public class AshpitDisplay : MonoBehaviour
    {
        public StoveController stove;
        public GameObject[] coals;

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
