using Cordon.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Cordon.Core
{
    /// <summary>
    /// Startup gate shown when a save exists. The game does not load silently:
    /// the world is frozen, the player and HUD are disabled, and the save system
    /// is switched off until the player picks Continue or New game. Quitting
    /// from this screen therefore cannot overwrite the slot.
    /// </summary>
    public class StartupMenu : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private SaveSystem saves;
        private FirstPersonController controller;
        private InteractionSystem interaction;
        private WoodHud hud;
        private Crosshair crosshair;

        private bool closed;
        private float previousTimeScale = 1f;
        private bool previousAudioPause;
        private string message = "";

        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle hintStyle;
        private GUIStyle buttonStyle;

        public void Init(SaveSystem saveSystem)
        {
            saves = saveSystem;
        }

        private void Awake()
        {
            IsOpen = true;
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;

            Time.timeScale = 0f;
            AudioListener.pause = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            controller = FindAnyObjectByType<FirstPersonController>();
            interaction = FindAnyObjectByType<InteractionSystem>();
            hud = FindAnyObjectByType<WoodHud>();
            crosshair = FindAnyObjectByType<Crosshair>();

            if (controller != null)
                controller.enabled = false;
            if (interaction != null)
                interaction.enabled = false;
            if (hud != null)
                hud.enabled = false;
            if (crosshair != null)
                crosshair.enabled = false;
        }

        private void Update()
        {
            if (closed)
                return;

            var keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (keyboard.enterKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame ||
                keyboard.eKey.wasPressedThisFrame)
            {
                Continue();
            }
            else if (keyboard.nKey.wasPressedThisFrame)
            {
                NewGame();
            }
        }

        private void OnGUI()
        {
            if (closed)
                return;

            GUI.depth = -100;
            EnsureStyles();

            GUI.color = new Color(0f, 0f, 0f, 0.78f);
            GUI.DrawTexture(
                new Rect(0f, 0f, Screen.width, Screen.height),
                Texture2D.whiteTexture);
            GUI.color = Color.white;

            const float width = 560f;
            const float height = 330f;
            var panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);
            GUI.Box(panel, GUIContent.none);

            GUI.Label(
                new Rect(panel.x + 24f, panel.y + 18f, panel.width - 48f, 42f),
                "КОРДОН",
                titleStyle);
            GUI.Label(
                new Rect(panel.x + 24f, panel.y + 58f, panel.width - 48f, 22f),
                "Лесной кордон · прототип",
                bodyStyle);
            GUI.Label(
                new Rect(panel.x + 24f, panel.y + 94f, panel.width - 48f, 22f),
                "Сохранение от " + (saves != null ? saves.SaveDate : "—"),
                bodyStyle);

            if (GUI.Button(
                    new Rect(panel.x + 24f, panel.y + 136f, panel.width - 48f, 46f),
                    "Продолжить   Enter / E",
                    buttonStyle))
            {
                Continue();
            }

            if (GUI.Button(
                    new Rect(panel.x + 24f, panel.y + 192f, panel.width - 48f, 46f),
                    "Новая игра   N",
                    buttonStyle))
            {
                NewGame();
            }

            if (!string.IsNullOrEmpty(message))
            {
                GUI.Label(
                    new Rect(panel.x + 24f, panel.y + 248f, panel.width - 48f, 40f),
                    message,
                    hintStyle);
            }
            else
            {
                GUI.Label(
                    new Rect(panel.x + 24f, panel.y + 250f, panel.width - 48f, 22f),
                    "Мир остановлен · сохранение не загружено",
                    hintStyle);
            }

            GUI.Label(
                new Rect(panel.x + 24f, panel.y + 284f, panel.width - 48f, 22f),
                "Старый слот останется до первого нового сохранения",
                bodyStyle);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 36,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
            };
            titleStyle.normal.textColor = new Color(0.92f, 0.95f, 1f);

            bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                alignment = TextAnchor.MiddleCenter,
            };
            bodyStyle.normal.textColor = new Color(0.76f, 0.80f, 0.86f);

            hintStyle = new GUIStyle(bodyStyle)
            {
                fontSize = 13,
                wordWrap = true,
            };
            hintStyle.normal.textColor = new Color(0.95f, 0.70f, 0.48f);

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 18,
            };
        }

        private void Continue()
        {
            if (closed)
                return;

            if (saves == null)
            {
                message = "Сохранение недоступно. Начните новую игру.";
                return;
            }

            if (!saves.Load())
            {
                message = "Слот повреждён, резервная копия не помогла. Начните новую игру.";
                return;
            }

            Close(true);
        }

        private void NewGame()
        {
            if (closed)
                return;

            Close(false);
        }

        private void Close(bool loaded)
        {
            if (closed)
                return;

            closed = true;
            IsOpen = false;

            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            AudioListener.pause = previousAudioPause;

            if (hud != null)
                hud.enabled = true;
            if (crosshair != null)
                crosshair.enabled = true;
            if (interaction != null)
                interaction.enabled = true;

            if (controller != null)
            {
                controller.enabled = true;
                controller.LockForPlay();
            }

            if (saves != null)
            {
                saves.SuppressAutoSave = false;
                saves.enabled = true;
            }

            if (!loaded && hud != null)
                hud.ShowSubtitle("Новая игра", 3f);

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (closed)
                return;

            IsOpen = false;
            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            AudioListener.pause = previousAudioPause;
        }
    }
}
