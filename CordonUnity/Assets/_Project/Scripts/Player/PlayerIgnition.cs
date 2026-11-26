using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Minimal ignition inventory for the prototype: matches are physical items,
    /// not a HUD counter. Each stove lighting consumes one match.
    /// </summary>
    public class PlayerIgnition : MonoBehaviour
    {
        public int matches;

        public bool ConsumeMatch()
        {
            if (matches <= 0)
                return false;

            matches--;
            Debug.Log("Спичка израсходована, осталось: " + matches);
            return true;
        }

        public void AddMatches(int amount)
        {
            if (amount <= 0)
                return;

            matches += amount;
            Debug.Log("Спички: +" + amount + ", всего " + matches);
        }
    }
}
