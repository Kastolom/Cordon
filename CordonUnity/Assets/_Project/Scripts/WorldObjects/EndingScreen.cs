using Cordon.Player;
using UnityEngine;

namespace Cordon.WorldObjects
{
    /// <summary>Full-screen end card after the rescue helicopter arrives.</summary>
    public class EndingScreen : MonoBehaviour
    {
        private bool shown;
        private string title = "";
        private string body = "";
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;

        public void Show(string heading, string text)
        {
            title = heading;
            body = text;
            shown = true;

            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            var hud = FindAnyObjectByType<WoodHud>();
            if (hud != null)
                hud.visible = false;

            var crosshair = FindAnyObjectByType<Crosshair>();
            if (crosshair != null)
                crosshair.enabled = false;
        }

        private void OnGUI()
        {
            if (!shown)
                return;

            GUI.depth = -1000;

            var previous = GUI.color;
            GUI.color = new Color(0.015f, 0.02f, 0.025f, 0.96f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height),
                Texture2D.whiteTexture);
            GUI.color = previous;

            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label);
                titleStyle.fontSize = 38;
                titleStyle.fontStyle = FontStyle.Bold;
                titleStyle.alignment = TextAnchor.MiddleCenter;
                titleStyle.normal.textColor = new Color(0.94f, 0.92f, 0.84f);

                bodyStyle = new GUIStyle(GUI.skin.label);
                bodyStyle.fontSize = 18;
                bodyStyle.wordWrap = true;
                bodyStyle.alignment = TextAnchor.MiddleCenter;
                bodyStyle.normal.textColor = new Color(0.82f, 0.82f, 0.78f);
            }

            GUI.Label(new Rect(0f, Screen.height * 0.28f, Screen.width, 60f),
                title, titleStyle);
            GUI.Label(new Rect(Screen.width * 0.2f, Screen.height * 0.40f,
                    Screen.width * 0.6f, 220f),
                body, bodyStyle);
            GUI.Label(new Rect(0f, Screen.height * 0.78f, Screen.width, 30f),
                "Спасибо, что дошли до Гребня.", bodyStyle);
        }
    }
}
