using Cordon.WorldObjects;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.Player
{
    /// <summary>
    /// Temporary debug HUD for the wood cycle prototype. F1 toggles it.
    /// The final game keeps interaction diegetic, this panel is for testing.
    /// </summary>
    public class WoodHud : MonoBehaviour
    {
        public PlayerHands hands;
        public DryingStation drying;
        public StoveController stove;
        public bool visible = true;

        private GUIStyle label;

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

            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label);
                label.fontSize = 14;
                label.normal.textColor = Color.white;
            }

            string handLine = hands == null
                ? "руки: ?"
                : "руки: " + (hands.hasAxe ? "колун" : "—") +
                  (hands.held == WoodKind.None
                      ? ""
                      : " + " + PlayerHands.KindLabel(hands.held) + " ×" + hands.count);

            string dryLine = drying == null
                ? "сушка: ?"
                : drying.DryingCount == 0
                    ? "сушка: пусто"
                    : drying.IsReady
                        ? "сушка: " + drying.DryingCount + " готовы"
                        : "сушка: " + drying.DryingCount + " ещё " +
                          Mathf.CeilToInt(drying.SecondsLeft) + " с";

            string burnLine = "";
            if (stove != null && stove.isLit && stove.fuelLogs > 0)
            {
                float left = stove.RemainingBurnSeconds;
                burnLine = left >= 120f
                    ? ", ещё ~" + Mathf.RoundToInt(left / 60f) + " мин"
                    : ", ещё ~" + Mathf.CeilToInt(left) + " с";
            }

            string stoveLine = stove == null
                ? "печь: ?"
                : "печь: " + stove.fuelLogs + "/" + stove.maxLogs +
                  ", сухость " + Mathf.RoundToInt(stove.fuelQuality * 100f) + "%" +
                  ", зола " + Mathf.RoundToInt(stove.ashLevel * 100f) + "%" +
                  (stove.isLit ? ", горит" : ", потухла") +
                  (stove.doorOpen ? ", дверца открыта" : ", дверца закрыта") +
                  burnLine +
                  ", дым " + Mathf.RoundToInt(stove.smokeLevel * 100f) + "%";

            string hintLine = stove != null && stove.ashLevel > 0.7f
                ? "Поддувало забито — E выдвинуть зольник, R вычистить"
                : "E по дверце: открыть/закрыть · в топке: положить полено или поджечь";

            var rect = new Rect(12f, Screen.height - 118f, 560f, 106f);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 22f), handLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 30f, rect.width - 20f, 22f), dryLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 54f, rect.width - 20f, 22f), stoveLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 78f, rect.width - 20f, 22f), hintLine, label);
        }
    }
}
