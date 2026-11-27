using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Shows one log prop per loaded fuel log and hides it when it burns down.
    /// </summary>
    public class StoveLogDisplay : MonoBehaviour
    {
        public StoveController stove;
        public GameObject[] logs;

        private void Update()
        {
            if (stove == null || logs == null)
                return;

            for (int i = 0; i < logs.Length; i++)
            {
                var log = logs[i];
                if (log == null)
                    continue;

                bool active = i < stove.fuelLogs;
                if (log.activeSelf != active)
                    log.SetActive(active);
            }
        }
    }
}
