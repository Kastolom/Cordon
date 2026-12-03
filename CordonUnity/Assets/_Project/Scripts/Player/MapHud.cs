using Cordon.WorldObjects;
using UnityEngine;

namespace Cordon.Player
{
    /// <summary>
    /// Draws the schematic cordon map when a MapBoard is unfolded. North is up
    /// (+Z). The layout is compressed to fit the sheet and is not to scale.
    /// </summary>
    public class MapHud : MonoBehaviour
    {
        private const float MinX = -10f;
        private const float MaxX = 22f;
        private const float MinZ = -38f;
        private const float MaxZ = 6f;

        private static readonly Color Paper = new Color(0.80f, 0.76f, 0.60f);
        private static readonly Color Ink = new Color(0.20f, 0.16f, 0.11f);
        private static readonly Color FaintInk = new Color(0.32f, 0.27f, 0.18f, 0.45f);
        private static readonly Color Building = new Color(0.30f, 0.23f, 0.15f);
        private static readonly Color PlayerInk = new Color(0.56f, 0.13f, 0.10f);

        private GUIStyle titleStyle;
        private GUIStyle subtitleStyle;
        private GUIStyle labelStyle;
        private GUIStyle rightStyle;
        private GUIStyle smallStyle;
        private GUIStyle playerStyle;
        private Texture2D white;

        private void Awake()
        {
            white = Texture2D.whiteTexture;
        }

        private void OnGUI()
        {
            if (MapBoard.Open == null)
                return;

            EnsureStyles();

            float width = Mathf.Min(Screen.width - 60f, 880f);
            float height = Mathf.Min(Screen.height - 60f, 600f);
            var panel = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width, height);

            Fill(panel, new Color(0.09f, 0.08f, 0.06f, 0.95f));
            Fill(new Rect(panel.x + 4f, panel.y + 4f, panel.width - 8f, panel.height - 8f),
                new Color(0.17f, 0.14f, 0.10f));

            GUI.Label(new Rect(panel.x + 26f, panel.y + 14f, panel.width - 52f, 30f),
                "Карта кордона", titleStyle);
            GUI.Label(new Rect(panel.x + 26f, panel.y + 44f, panel.width - 52f, 22f),
                "Схема, не в масштабе. Север — вверху.", subtitleStyle);

            var map = new Rect(panel.x + 26f, panel.y + 76f, panel.width - 52f, panel.height - 116f);
            Fill(map, Paper);
            Border(map, new Color(0.34f, 0.27f, 0.16f), 3f);

            DrawGrid(map);
            DrawTrails(map);
            DrawForest(map);
            DrawPlaces(map);
            DrawPlayer(map);
            DrawRose(map);

            GUI.Label(new Rect(panel.x + 30f, panel.y + panel.height - 34f, 300f, 22f),
                "▲ — вы здесь", playerStyle);
            GUI.Label(new Rect(panel.x + panel.width - 330f, panel.y + panel.height - 34f,
                    300f, 22f), "Esc — свернуть карту", smallStyle);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
                return;

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 22,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.93f, 0.90f, 0.80f) },
            };
            subtitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.72f, 0.68f, 0.58f) },
            };
            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = Ink },
            };
            rightStyle = new GUIStyle(labelStyle)
            {
                alignment = TextAnchor.MiddleRight,
            };
            smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                alignment = TextAnchor.MiddleRight,
                normal = { textColor = new Color(0.72f, 0.68f, 0.58f) },
            };
            playerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = new Color(0.79f, 0.64f, 0.52f) },
            };
        }

        private Vector2 Point(Rect map, float x, float z)
        {
            float u = Mathf.InverseLerp(MinX, MaxX, x);
            float v = Mathf.InverseLerp(MinZ, MaxZ, z);
            return new Vector2(
                map.x + u * map.width,
                map.y + (1f - v) * map.height);
        }

        private void DrawGrid(Rect map)
        {
            for (int i = 1; i < 4; i++)
            {
                float t = i / 4f;
                Fill(new Rect(map.x + map.width * t, map.y + 2f, 1f, map.height - 4f), FaintInk);
                Fill(new Rect(map.x + 2f, map.y + map.height * t, map.width - 4f, 1f), FaintInk);
            }
        }

        private void DrawTrails(Rect map)
        {
            var route = new[]
            {
                new Vector2(0f, 2f), new Vector2(0f, -8f), new Vector2(1.9f, -16f),
                new Vector2(3.2f, -27f), new Vector2(3.2f, -30f),
            };
            for (int i = 0; i < route.Length - 1; i++)
                DashedLine(Point(map, route[i].x, route[i].y),
                           Point(map, route[i + 1].x, route[i + 1].y));

            DashedLine(Point(map, 3.2f, -30f), Point(map, -1.5f, -33.5f));
            DashedLine(Point(map, 3.2f, -30f), Point(map, 16f, -26f));
            DashedLine(Point(map, 3.2f, -30f), Point(map, 7.2f, -33f));
            DashedLine(Point(map, 0f, 2f), Point(map, 5.5f, 5f));
            DashedLine(Point(map, 1.9f, -16f), Point(map, -5.5f, -16.5f));
            DashedLine(Point(map, 1.9f, -16f), Point(map, 10f, -12f));
            DashedLine(Point(map, 0.9f, -6.3f), Point(map, 14f, -2f));
        }

        private void DrawForest(Rect map)
        {
            var trees = new[]
            {
                new Vector2(-7.5f, -2f), new Vector2(-8.0f, -12f), new Vector2(-7.0f, -23f),
                new Vector2(-7.5f, -31f), new Vector2(8.0f, -5f), new Vector2(8.2f, -14f),
                new Vector2(8.0f, -23f), new Vector2(-4.5f, -27f),
            };
            foreach (var tree in trees)
            {
                var p = Point(map, tree.x, tree.y);
                Line(p + new Vector2(-4f, 5f), p + new Vector2(0f, -5f), Ink, 1.5f);
                Line(p + new Vector2(0f, -5f), p + new Vector2(4f, 5f), Ink, 1.5f);
                Line(p + new Vector2(0f, -5f), p + new Vector2(0f, 7f), Ink, 1.5f);
            }
        }

        private void DrawPlaces(Rect map)
        {
            DrawBuilding(map, 0f, 0f, "Изба", 10f, 2f);
            DrawBuilding(map, 0f, 3.2f, "Двор", 10f, -12f);

            Post(map, 1.9f, -16f, 3.2f, "Столб");
            DrawBuilding(map, -5.5f, -16.5f, "Землянка", 0f, 12f, true);
            DrawBuilding(map, 10f, -12f, "Лабаз", 10f, -14f);
            DrawBuilding(map, 14f, -2f, "Вышка", 10f, 12f);
            DrawBuilding(map, 3.2f, -30f, "Аппаратная", 0f, -16f, true);
            DrawBuilding(map, 16f, -26f, "Делянка", 10f, 12f);
            DrawBuilding(map, -1.5f, -33.5f, "Станция", -12f, 8f);
            Post(map, 7.2f, -33f, 2f, "Мачта");
            Post(map, 5.4f, -31.8f, 2.4f, "Костёр");
        }

        private void DrawBuilding(
            Rect map, float x, float z, string label, float dx, float dy,
            bool rightAlign = false)
        {
            var p = Point(map, x, z);
            var rect = new Rect(p.x - 6f, p.y - 6f, 12f, 12f);
            Fill(rect, Building);
            Border(rect, Ink, 1f);
            if (rightAlign)
                GUI.Label(new Rect(p.x - 148f, p.y + dy - 7f, 140f, 18f), label, rightStyle);
            else
                GUI.Label(new Rect(p.x + dx, p.y + dy - 7f, 130f, 18f), label, labelStyle);
        }

        private void Post(Rect map, float x, float z, float radius, string label)
        {
            var p = Point(map, x, z);
            Fill(new Rect(p.x - radius * 0.5f, p.y - radius * 0.5f, radius, radius), Ink);
            GUI.Label(new Rect(p.x + 7f, p.y - 16f, 110f, 18f), label, labelStyle);
        }

        private void DrawPlayer(Rect map)
        {
            var p = Point(map, transform.position.x, transform.position.z);
            float yaw = transform.eulerAngles.y * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Sin(yaw), -Mathf.Cos(yaw));
            var right = new Vector2(forward.y, -forward.x) * -1f;

            var tip = p + forward * 11f;
            var left = p - forward * 5f - right * 6f;
            var rightBase = p - forward * 5f + right * 6f;

            Line(tip, left, PlayerInk, 2.5f);
            Line(left, rightBase, PlayerInk, 2.5f);
            Line(rightBase, tip, PlayerInk, 2.5f);
            Fill(new Rect(p.x - 2.5f, p.y - 2.5f, 5f, 5f), PlayerInk);
        }

        private void DrawRose(Rect map)
        {
            var center = new Vector2(map.xMax - 46f, map.yMin + 48f);
            float radius = 22f;
            int segments = 28;
            var previous = center + new Vector2(0f, -radius);
            for (int i = 1; i <= segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                var next = center + new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * radius;
                Line(previous, next, FaintInk, 1.2f);
                previous = next;
            }

            Line(center + new Vector2(0f, -radius - 4f), center + new Vector2(0f, radius + 4f),
                FaintInk, 1.2f);
            Line(center + new Vector2(-radius - 4f, 0f), center + new Vector2(radius + 4f, 0f),
                FaintInk, 1.2f);
            Line(center, center + new Vector2(0f, -(radius - 3f)), PlayerInk, 2f);
            GUI.Label(new Rect(center.x - 8f, center.y - radius - 22f, 16f, 18f), "С", labelStyle);
        }

        private void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, white);
            GUI.color = previous;
        }

        private void Border(Rect rect, Color color, float width)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, width), color);
            Fill(new Rect(rect.x, rect.yMax - width, rect.width, width), color);
            Fill(new Rect(rect.x, rect.y, width, rect.height), color);
            Fill(new Rect(rect.xMax - width, rect.y, width, rect.height), color);
        }

        private void Line(Vector2 from, Vector2 to, Color color, float width)
        {
            var delta = to - from;
            if (delta.sqrMagnitude < 0.01f)
                return;

            var previous = GUI.matrix;
            var previousColor = GUI.color;
            GUI.color = color;
            GUIUtility.RotateAroundPivot(
                Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            GUI.DrawTexture(
                new Rect(from.x, from.y - width * 0.5f, delta.magnitude, width),
                white);
            GUI.matrix = previous;
            GUI.color = previousColor;
        }

        private void DashedLine(Vector2 from, Vector2 to)
        {
            var delta = to - from;
            float length = delta.magnitude;
            if (length < 0.01f)
                return;

            var direction = delta / length;
            const float dash = 7f;
            const float gap = 5f;
            for (float t = 0f; t < length; t += dash + gap)
            {
                float end = Mathf.Min(t + dash, length);
                Line(from + direction * t, from + direction * end, Ink, 1.4f);
            }
        }
    }
}
