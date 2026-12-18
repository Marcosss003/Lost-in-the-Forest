using UnityEngine;
using UnityEngine.InputSystem;

namespace Magasa.Forest
{
    internal sealed class ForestControls : MonoBehaviour
    {
        private const float AutoHideDistance = 4f;
        private const float PanelWidth = 390f;
        private const float PanelHeight = 370f;
        private const float RowHeight = 30f;

        private static readonly (string Key, string Action)[] Bindings =
        {
            ("WASD / flechas", "Moverte"),
            ("Ratón", "Mirar y girar"),
            ("Mayús izq.", "Correr hacia delante"),
            ("Espacio", "Saltar · mantén para subir más"),
            ("F", "Atacar con la espada"),
            ("R", "Volver al inicio")
        };

        private static readonly Color Ink = new Color(.93f, .95f, .89f);
        private static readonly Color Amber = new Color(.98f, .80f, .43f);
        private static readonly Color Border = new Color(.47f, .39f, .23f);
        private static readonly Color Pine = new Color(.045f, .085f, .075f, .96f);
        private static readonly Color KeyBackground = new Color(.14f, .22f, .18f);
        private static readonly Color AltRow = new Color(.09f, .14f, .12f);
        private static readonly Color Shadow = new Color(0f, 0f, 0f, .35f);

        private ForestSession session;
        private Transform player;
        private Vector3 start;
        private bool expanded = true;
        private bool autoHidePending = true;
        private GUIStyle titleStyle, actionStyle, keyStyle, captionStyle;
        private GUIStyle victoryTitleStyle, victoryMessageStyle, victoryHintStyle;

        internal void Configure(ForestSession game, Transform actor, Vector3 position)
        {
            session = game;
            player = actor;
            start = position;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame)
            {
                expanded = !expanded;
                autoHidePending = false;
            }

            // Solo se recoge la primera vez. A partir de ahí el jugador decide con Tab.
            if (autoHidePending && player &&
                ForestSession.Horizontal(player.position - start).sqrMagnitude > AutoHideDistance * AutoHideDistance)
            {
                expanded = false;
                autoHidePending = false;
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            float scale = Mathf.Min(1f, Screen.width / (PanelWidth + 40f), Screen.height / (PanelHeight + 85f));
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previousColor = GUI.color;
            GUI.matrix *= Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            GUI.color = Color.white;
            if (session && session.HasWon)
            {
                DrawVictory(Screen.width / scale, Screen.height / scale);
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
                return;
            }

            DrawHealthBar(Screen.width / scale - 154f, 20f);

            // En una ventana muy estrecha, baja la guía para dejar visible la vida.
            float panelY = Screen.width / scale < PanelWidth + 175f ? 65f : 20f;
            DrawPanel(20f, panelY);
            GUI.matrix = previousMatrix;
            GUI.color = previousColor;
        }

        private void DrawVictory(float screenWidth, float screenHeight)
        {
            float width = Mathf.Min(510f, screenWidth - 40f);
            const float height = 218f;
            float x = (screenWidth - width) * .5f;
            float y = (screenHeight - height) * .64f;
            Fill(new Rect(x + 5f, y + 6f, width, height), Shadow);
            Fill(new Rect(x, y, width, height), Pine);
            Fill(new Rect(x, y, width, 3f), Amber);
            Fill(new Rect(x + 20f, y + 83f, width - 40f, 1f), Border);
            Fill(new Rect(x, y + height - 1f, width, 1f), Border);

            GUI.Label(new Rect(x + 12f, y + 23f, width - 24f, 49f), "VICTORIA", victoryTitleStyle);
            GUI.Label(new Rect(x + 20f, y + 95f, width - 40f, 65f),
                "El bosque recuerda cada pisada.\nEl templo guarda las que nunca volvieron.", victoryMessageStyle);
            DrawKey(x + width * .5f - 85f, y + 174f, 28f, "R");
            GUI.Label(new Rect(x + width * .5f - 48f, y + 171f, 145f, 30f),
                "Volver al inicio", victoryHintStyle);
        }

        private void DrawHealthBar(float x, float y)
        {
            if (!session) return;
            Fill(new Rect(x, y, 134f, 42f), Pine);
            Fill(new Rect(x, y, 134f, 2f), Amber);
            GUI.Label(new Rect(x + 10f, y + 6f, 42f, 29f), "VIDA", captionStyle);
            for (int i = 0; i < ForestSession.MaxHealth; i++)
            {
                var slot = new Rect(x + 57f + i * 22f, y + 11f, 17f, 20f);
                Fill(slot, Border);
                slot = new Rect(slot.x + 1f, slot.y + 1f, slot.width - 2f, slot.height - 2f);
                Fill(slot, i < session.RemainingHealth ? new Color(.93f, .34f, .22f) : AltRow);
            }
        }

        private void DrawPanel(float x, float y)
        {
            float height = expanded ? PanelHeight : 48f;
            Fill(new Rect(x + 4f, y + 5f, PanelWidth, height), Shadow);
            Fill(new Rect(x, y, PanelWidth, height), Pine);
            Fill(new Rect(x, y, PanelWidth, 3f), Amber);
            Fill(new Rect(x, y + height - 1f, PanelWidth, 1f), Border);

            if (!expanded)
            {
                GUI.Label(new Rect(x + 15f, y + 5f, 235f, 36f), "Lost in the Forest", actionStyle);
                DrawKey(x + 258f, y + 10f, 44f, "Tab");
                GUI.Label(new Rect(x + 309f, y + 5f, 76f, 36f), "Controles", actionStyle);
                return;
            }

            GUI.Label(new Rect(x + 17f, y + 10f, 356f, 23f), "GUÍA DEL VIAJERO", captionStyle);
            GUI.Label(new Rect(x + 16f, y + 32f, 360f, 45f), "Lost in the Forest", titleStyle);
            GUI.Label(new Rect(x + 17f, y + 79f, 356f, 28f), "Objetivo: llega al templo", actionStyle);
            Fill(new Rect(x + 17f, y + 114f, 356f, 1f), Border);
            DrawBindings(x + 16f, y + 123f);
            Fill(new Rect(x + 17f, y + 314f, 356f, 1f), Border);
            DrawKey(x + 17f, y + 329f, 45f, "Tab");
            GUI.Label(new Rect(x + 69f, y + 325f, 120f, 33f), "Ocultar guía", actionStyle);
            DrawKey(x + 210f, y + 329f, 45f, "Esc");
            GUI.Label(new Rect(x + 262f, y + 325f, 111f, 33f), "Liberar ratón", actionStyle);
        }

        private void DrawBindings(float x, float y)
        {
            for (int i = 0; i < Bindings.Length; i++)
            {
                float rowY = y + i * RowHeight;
                var (key, action) = Bindings[i];
                if (i % 2 == 0) Fill(new Rect(x, rowY, 358f, RowHeight), AltRow);
                DrawKey(x + 5f, rowY + 3f, 120f, key);
                GUI.Label(new Rect(x + 140f, rowY, 214f, RowHeight), action, actionStyle);
            }
        }

        private void DrawKey(float x, float y, float width, string text)
        {
            var rect = new Rect(x, y, width, 24f);
            Fill(rect, KeyBackground);
            GUI.Label(rect, text, keyStyle);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = Label(29, Color.white, FontStyle.Bold);
            actionStyle = Label(15, Ink);
            keyStyle = Label(13, Amber, FontStyle.Bold, TextAnchor.MiddleCenter);
            captionStyle = Label(12, Amber, FontStyle.Bold);
            victoryTitleStyle = Label(37, Amber, FontStyle.Bold, TextAnchor.MiddleCenter);
            victoryMessageStyle = Label(17, Ink, FontStyle.Italic, TextAnchor.MiddleCenter);
            victoryMessageStyle.wordWrap = true;
            victoryHintStyle = Label(15, Ink);
        }

        private static void Fill(Rect area, Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static GUIStyle Label(int size, Color text, FontStyle font = FontStyle.Normal,
            TextAnchor alignment = TextAnchor.MiddleLeft)
        {
            var label = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = font,
                alignment = alignment,
                padding = new RectOffset()
            };
            label.normal.textColor = text;
            return label;
        }
    }
}
