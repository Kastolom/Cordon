using Cordon.Core;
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
        public FirewoodRack rack;
        public StoveController stove;
        public Bucket bucket;
        public KeroseneLamp lamp;
        public FieldRadio radio;
        public TimeAndWeatherSystem clock;
        public InteractionSystem interaction;
        public SurvivalSystem survival;
        public ThermoregulationSystem thermo;
        public MeteoParts meteo;
        public GeneratorController generator;
        public TransmitterController transmitter;
        public ToolWear toolWear;
        public bool visible = true;

        private GUIStyle label;
        private GUIStyle subtitleStyle;
        private GUIStyle readTitle;
        private GUIStyle readBody;
        private string subtitle;
        private float subtitleUntil;

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                visible = !visible;
        }

        private void OnGUI()
        {
            DrawReadable();

            if (!visible)
                return;

            if (label == null)
            {
                label = new GUIStyle(GUI.skin.label);
                label.fontSize = 14;
                label.normal.textColor = Color.white;
            }

            string clockLine;
            if (clock == null)
            {
                clockLine = "время: ?";
            }
            else
            {
                int hours = Mathf.FloorToInt(clock.CurrentHour) % 24;
                int minutes = Mathf.FloorToInt((clock.CurrentHour - Mathf.Floor(clock.CurrentHour)) * 60f);
                clockLine = hours.ToString("00") + ":" + minutes.ToString("00") +
                            " · улица " + Mathf.RoundToInt(clock.ambientTemperature) + " °C" +
                            " · ветер " + clock.windSpeed.ToString("F0") + " м/с" +
                            " · " + clock.WeatherLabel;
                if (WolfAI.Active != null)
                    clockLine += " · волк: " + WolfAI.Active.Describe();
            }

            string tools = "";
            if (hands != null)
            {
                if (hands.hasAxe)
                    tools = "колун";
                if (hands.hasSaw)
                    tools = tools.Length > 0 ? tools + " + пила" : "пила";
                if (hands.hasShotgun)
                    tools = tools.Length > 0 ? tools + " + ИЖ-27" : "ИЖ-27";
            }
            if (tools.Length == 0)
                tools = "—";

            string handLine = hands == null
                ? "руки: ?"
                : "руки: " + tools +
                  (hands.held == WoodKind.None
                      ? ""
                      : " + " + PlayerHands.KindLabel(hands.held) + " ×" + hands.count) +
                  (hands.grain > 0 ? " · крупа ×" + hands.grain : "") +
                  (hands.meat > 0 ? " · мясо ×" + hands.meat : "") +
                  (hands.hasShotgun
                      ? " · патроны " + hands.shotgunLoaded + "/" + hands.shells
                      : "");

            string survivalLine = survival == null
                ? "сытость: ? · жажда: ?"
                : "сытость " + Mathf.RoundToInt(survival.satiety * 100f) + "%" +
                  " · жажда " + Mathf.RoundToInt(survival.thirst * 100f) + "%" +
                  (survival.IsStarving ? " · истощение" : "");

            if (toolWear != null)
            {
                survivalLine += " · колун " + Mathf.RoundToInt(toolWear.axeSharpness * 100f) +
                                "% · пила " + Mathf.RoundToInt(toolWear.sawSharpness * 100f) + "%";
            }

            if (thermo != null && thermo.Wounds > 0)
                survivalLine += " · укусы " + thermo.Wounds;

            if (meteo != null)
            {
                int found = meteo.CountFound;
                if (found > 0)
                    survivalLine += " · метео " + found + "/4";
            }

            if (generator != null)
                survivalLine += " · ген: " + (generator.IsRunning ? "раб." : "стоит");

            if (transmitter != null)
                survivalLine += " · пер: " + transmitter.DescribeShort();

            string rackLine = rack == null
                ? "дровница: ?"
                : "дровница: " + rack.stored + "/" + rack.Capacity +
                  (rack.drying > 0 ? " · сохнет " + rack.drying : "") +
                  (rack.IsEmpty && rack.drying == 0 ? " (пусто)" : "");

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
                  ", вьюшка " + Mathf.RoundToInt(stove.damperOpen * 100f) + "%" +
                  ", поддувало " + Mathf.RoundToInt(stove.ashpitOpen * 100f) + "%" +
                  (stove.isLit ? ", горит" : ", потухла") +
                  (stove.doorOpen ? ", дверца открыта" : ", дверца закрыта") +
                  burnLine +
                  ", дым " + Mathf.RoundToInt(stove.smokeLevel * 100f) + "%";

            string bucketLine = bucket == null
                ? "ведро: ?"
                : bucket.Describe();

            string lampLine = lamp == null
                ? "лампа: ?"
                : lamp.Describe();

            string radioLine = radio == null
                ? "рация: ?"
                : radio.Describe();

            string hintLine;
            if (interaction != null && interaction.Dragging != null)
            {
                hintLine = "Тяни мышью вверх/вниз: " + interaction.Dragging.DragLabel +
                           " " + Mathf.RoundToInt(interaction.Dragging.Value * 100f) +
                           "% · E — отпустить";
            }
            else if (bucket != null && bucket.held && bucket.HasWater)
            {
                hintLine = "Ведро с водой — поставь на плиту (E) и выпей";
            }
            else if (bucket != null && bucket.held)
            {
                hintLine = "Ведро в руках: E у сугроба — набрать снег, E у плиты — поставить";
            }
            else if (interaction != null && interaction.Current is Bucket focusedBucket &&
                     focusedBucket.onPlate && focusedBucket.HasWater)
            {
                hintLine = "Ведро на плите: E — выпить · R — взять в руки";
            }
            else if (interaction != null && interaction.Current is DeadfallStation deadfall)
            {
                hintLine = deadfall.Describe();
            }
            else if (interaction != null && interaction.Current is Pot pot)
            {
                hintLine = pot.Describe();
            }
            else if (interaction != null && interaction.Current is GrainBag bag)
            {
                hintLine = bag.Describe();
            }
            else if (stove != null && stove.ashLevel > 0.7f)
            {
                hintLine = "Поддувало забито — E выдвинуть зольник, R вычистить";
            }
            else if (hands != null && hands.hasShotgun &&
                     hands.shotgunLoaded == 0 && hands.shells > 0)
            {
                hintLine = "ИЖ-27 пуст — R перезарядить";
            }
            else if (hands != null && hands.hasShotgun &&
                     hands.shotgunLoaded == 0 && hands.shells == 0)
            {
                hintLine = "Патроны кончились — обыщи сейф и ящик";
            }
            else if (survival != null && survival.satiety < 0.35f)
            {
                hintLine = "Живот урчит — поесть бы";
            }
            else if (survival != null && survival.thirst < 0.35f)
            {
                hintLine = "Во рту пересохло — воды бы";
            }
            else
            {
                hintLine = "E по дверце: открыть/закрыть · вьюшка и зольник тянутся мышью";
            }

            var rect = new Rect(12f, Screen.height - 286f, 720f, 274f);
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 6f, rect.width - 20f, 22f), clockLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 30f, rect.width - 20f, 22f), handLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 54f, rect.width - 20f, 22f), survivalLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 78f, rect.width - 20f, 22f), rackLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 102f, rect.width - 20f, 22f), bucketLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 126f, rect.width - 20f, 22f), lampLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 150f, rect.width - 20f, 22f), radioLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 174f, rect.width - 20f, 66f), stoveLine, label);
            GUI.Label(new Rect(rect.x + 10f, rect.y + 244f, rect.width - 20f, 22f), hintLine, label);

            DrawSubtitle();
        }

        /// <summary>Shows a radio transmission line for a few seconds.</summary>
        public void ShowSubtitle(string text, float seconds)
        {
            subtitle = text;
            subtitleUntil = Time.time + Mathf.Max(1f, seconds);
        }

        private void DrawSubtitle()
        {
            if (string.IsNullOrEmpty(subtitle) || Time.time >= subtitleUntil)
                return;

            if (subtitleStyle == null)
            {
                subtitleStyle = new GUIStyle(GUI.skin.label);
                subtitleStyle.fontSize = 15;
                subtitleStyle.alignment = TextAnchor.MiddleCenter;
                subtitleStyle.wordWrap = true;
                subtitleStyle.normal.textColor = new Color(0.92f, 0.95f, 1f);
            }

            var box = new Rect(Screen.width * 0.5f - 330f, 56f, 660f, 76f);
            GUI.Box(box, GUIContent.none);
            GUI.Label(
                new Rect(box.x + 12f, box.y + 8f, box.width - 24f, box.height - 16f),
                subtitle, subtitleStyle);
        }

        private void DrawReadable()
        {
            if (interaction == null)
                return;

            if (!(interaction.Current is ReadableInteraction readable) ||
                !readable.showOverlay || !readable.IsReading)
                return;

            if (readTitle == null)
            {
                readTitle = new GUIStyle(GUI.skin.label);
                readTitle.fontSize = 20;
                readTitle.fontStyle = FontStyle.Bold;
                readTitle.normal.textColor = new Color(0.95f, 0.93f, 0.86f);

                readBody = new GUIStyle(GUI.skin.label);
                readBody.fontSize = 15;
                readBody.wordWrap = true;
                readBody.normal.textColor = new Color(0.90f, 0.89f, 0.84f);
            }

            var box = new Rect(
                Screen.width * 0.5f - 310f,
                Screen.height * 0.5f - 185f,
                620f, 370f);
            GUI.Box(box, GUIContent.none);
            GUI.Label(
                new Rect(box.x + 22f, box.y + 14f, box.width - 44f, 30f),
                readable.title, readTitle);
            GUI.Label(
                new Rect(box.x + 22f, box.y + 50f, box.width - 44f, box.height - 96f),
                readable.body, readBody);
            GUI.Label(
                new Rect(box.x + 22f, box.y + box.height - 34f, box.width - 44f, 24f),
                "E — закрыть", readBody);
        }
    }
}
