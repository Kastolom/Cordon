using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>
    /// Marks the cabin interior. While the player is inside, the stove's room
    /// temperature drives thermoregulation; outside, ambient weather does.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ThermalZone : MonoBehaviour
    {
        public StoveController stove;
        public BurzhuykaStove burzhuyka;

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<ThermoregulationSystem>();
            if (player == null)
                return;

            if (burzhuyka != null)
                player.SetIndoor(burzhuyka);
            else
                player.SetIndoor(stove);
        }

        private void OnTriggerExit(Collider other)
        {
            var player = other.GetComponentInParent<ThermoregulationSystem>();
            if (player != null)
                player.SetIndoor((StoveController)null);
        }
    }
}
