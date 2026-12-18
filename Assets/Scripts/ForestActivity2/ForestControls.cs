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
        private GUIStyle resultTitleStyle, resultMessageStyle, resultHintStyle;
        private GUIStyle pauseTitleStyle, pauseButtonStyle, centeredCaptionStyle;
        private enum Prompt { None, Restart, Quit }
        private Prompt prompt;
        private float resultShownAt = -1f;

        internal void Configure(ForestSession game, Transform actor, Vector3 position)
        {
            session = game;
            player = actor;
            start = position;
        }

        private void Update()
        {
            if (session && session.IsPaused) return;
            prompt = Prompt.None;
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
            try
            {
                GUI.matrix *= Matrix4x4.Scale(new Vector3(scale, scale, 1f));
                GUI.color = Color.white;
                DrawOverlay(Screen.width / scale, Screen.height / scale);
            }
            finally
            {
                GUI.matrix = previousMatrix;
                GUI.color = previousColor;
            }
        }

        private void DrawOverlay(float width, float height)
        {
            if (session && (session.HasWon || session.ShowDefeat))
            {
                DrawResult(width, height, session.HasWon);
                return;
            }

            resultShownAt = -1f;
            if (session && session.IsPaused)
            {
                DrawPause(width, height);
                return;
            }

            DrawHealthBar(width - 154f, 20f);
            // En una ventana estrecha, la guía baja para no tapar la vida.
            float panelY = width < PanelWidth + 175f ? 65f : 20f;
            DrawPanel(20f, panelY);
        }

        private void DrawResult(float screenWidth, float screenHeight, bool won)
        {
            if (resultShownAt < 0f) resultShownAt = Time.unscaledTime;
            float settle = Mathf.SmoothStep(12f, 0f, (Time.unscaledTime - resultShownAt) / .32f);
            float width = Mathf.Min(510f, screenWidth - 40f);
            const float height = 237f;
            float x = (screenWidth - width) * .5f;
            float y = (screenHeight - height) * .67f + settle;
            float center = x + width * .5f;
            DrawFrame(new Rect(x, y, width, height));

            if (won) DrawTempleGlyph(center, y + 19f);
            else DrawFallenBlade(center, y + 18f);
            GUI.Label(new Rect(x + 12f, y + 46f, width - 24f, 46f),
                won ? "VICTORIA" : "Has muerto", resultTitleStyle);
            Fill(new Rect(center - 29f, y + 103f, 58f, 1f), Border);
            GUI.Label(new Rect(x + 20f, y + 114f, width - 40f, 60f),
                won ? "El bosque recuerda cada pisada.\nEl templo guarda las que nunca volvieron."
                    : "El sendero no termina aquí.", resultMessageStyle);

            if (won)
            {
                DrawKey(center - 77f, y + 189f, 28f, "R");
                GUI.Label(new Rect(center - 40f, y + 186f, 145f, 30f),
                    "Volver al inicio", resultHintStyle);
            }
            else
            {
                GUI.Label(new Rect(x + 12f, y + 186f, width - 24f, 30f),
                    "Pulsa R para revivir", centeredCaptionStyle);
            }
        }

        private static void DrawFallenBlade(float center, float top)
        {
            for (int step = 0; step < 6; step++)
                Fill(new Rect(center - 12f + step * 3f, top + 20f - step * 3f, 4f, 3f), Amber);
            Fill(new Rect(center - 9f, top + 11f, 2f, 8f), Amber);
            Fill(new Rect(center + 7f, top + 1f, 4f, 3f), Border);
        }

        private void DrawPause(float screenWidth, float screenHeight)
        {
            Fill(new Rect(0f, 0f, screenWidth, screenHeight), Shadow);
            float width = Mathf.Min(356f, screenWidth - 36f);
            const float height = 342f;
            var panel = new Rect((screenWidth - width) * .5f, (screenHeight - height) * .5f, width, height);
            DrawFrame(panel);
            GUI.Label(new Rect(panel.x, panel.y + 20f, width, 22f), "LOST IN THE FOREST", centeredCaptionStyle);
            GUI.Label(new Rect(panel.x, panel.y + 43f, width, 45f), "Pausa", pauseTitleStyle);
            var button = new Rect(panel.x + 32f, panel.y + 102f, width - 64f, 38f);

            if (prompt == Prompt.None)
            {
                if (PauseButton(button, "Reanudar", true))
                {
                    session.TogglePause();
                    return;
                }
                button.y += 47f;
                if (PauseButton(button, "Reiniciar partida")) prompt = Prompt.Restart;
                button.y += 47f;
                if (PauseButton(button, "Salir del juego")) prompt = Prompt.Quit;
                DrawVolume(panel);
                GUI.Label(new Rect(panel.x, panel.y + 307f, width, 24f), "Esc  ·  Volver al juego", centeredCaptionStyle);
                return;
            }

            string detail = prompt == Prompt.Restart ? "Volverás al inicio del sendero." : "Se cerrará la partida actual.";
            GUI.Label(new Rect(panel.x, panel.y + 94f, width, 32f), detail, centeredCaptionStyle);
            button.y = panel.y + 143f;
            if (PauseButton(button, "Cancelar", true))
            {
                prompt = Prompt.None;
                return;
            }
            button.y += 47f;
            if (!PauseButton(button, prompt == Prompt.Restart ? "Sí, reiniciar" : "Sí, salir")) return;
            if (prompt == Prompt.Restart) session.ResetRun();
            else QuitGame();
            prompt = Prompt.None;
        }

        private void DrawVolume(Rect panel)
        {
            float x = panel.x + 32f;
            float y = panel.y + 244f;
            float width = panel.width - 64f;
            Fill(new Rect(x, y, width, 1f), Border);
            GUI.Label(new Rect(x, y + 6f, width - 58f, 22f), "Volumen del juego", actionStyle);
            int percent = Mathf.RoundToInt(session.Volume * 100f);
            GUI.Label(new Rect(x + width - 56f, y + 6f, 56f, 22f),
                percent == 0 ? "Silencio" : $"{percent} %", keyStyle);

            EventType input = Event.current.type;
            float volume = GUI.HorizontalSlider(new Rect(x, y + 34f, width, 17f), session.Volume, 0f, 1f);
            if (input != EventType.Layout && input != EventType.Repaint &&
                !Mathf.Approximately(volume, session.Volume))
                session.SetVolume(volume);
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private bool PauseButton(Rect area, string title, bool primary = false)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            Fill(area, primary || hover ? KeyBackground : AltRow);
            Fill(new Rect(area.x, area.y, 2f, area.height), primary || hover ? Amber : Border);
            return GUI.Button(area, title, pauseButtonStyle);
        }

        private static void DrawFrame(Rect panel)
        {
            Fill(new Rect(panel.x + 4f, panel.y + 6f, panel.width, panel.height), Shadow);
            Fill(panel, Pine);
            Fill(new Rect(panel.x + 5f, panel.y + 5f, panel.width - 10f, 1f), Border);
            Fill(new Rect(panel.x + 5f, panel.yMax - 6f, panel.width - 10f, 1f), Border);
            Fill(new Rect(panel.x + 5f, panel.y + 5f, 1f, panel.height - 10f), Border);
            Fill(new Rect(panel.xMax - 6f, panel.y + 5f, 1f, panel.height - 10f), Border);
            Fill(new Rect(panel.center.x - 19f, panel.y + 5f, 38f, 1f), Amber);
        }

        private static void DrawTempleGlyph(float center, float top)
        {
            // Frontón escalonado: se lee como un grabado incluso en una ventana pequeña.
            for (int step = 0; step < 4; step++)
            {
                float half = 3f + 3f * step;
                Fill(new Rect(center - half, top + step * 2f, half * 2f, 2f), Amber);
            }
            for (int pillar = -1; pillar <= 1; pillar++)
                Fill(new Rect(center + pillar * 7f - 1f, top + 10f, 2f, 8f), Amber);
            Fill(new Rect(center - 12f, top + 20f, 24f, 1f), Amber);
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
                GUI.Label(new Rect(x + 15f, y + 5f, 157f, 36f), "Lost in the Forest", actionStyle);
                DrawKey(x + 258f, y + 10f, 44f, "Tab");
                GUI.Label(new Rect(x + 309f, y + 5f, 76f, 36f), "Controles", actionStyle);
                DrawKey(x + 178f, y + 10f, 55f, "Esc");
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
            GUI.Label(new Rect(x + 262f, y + 325f, 111f, 33f), "Pausar", actionStyle);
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
            resultTitleStyle = Label(37, Amber, FontStyle.Bold, TextAnchor.MiddleCenter);
            resultMessageStyle = Label(17, Ink, FontStyle.Italic, TextAnchor.MiddleCenter);
            resultMessageStyle.wordWrap = true;
            resultHintStyle = Label(15, Ink);
            pauseTitleStyle = Label(31, Amber, FontStyle.Bold, TextAnchor.MiddleCenter);
            centeredCaptionStyle = Label(12, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            pauseButtonStyle = Label(16, Ink, FontStyle.Bold, TextAnchor.MiddleCenter);
            pauseButtonStyle.hover.textColor = Color.white;
            pauseButtonStyle.active.textColor = Amber;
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
