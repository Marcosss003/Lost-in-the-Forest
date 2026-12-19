using UnityEngine;
using UnityEngine.InputSystem;

namespace Magasa.Forest
{
    internal sealed class ForestControls : MonoBehaviour
    {
        private const float AutoHideDistance = 4f;
        private const float PanelWidth = 390f;
        private const float PanelHeight = 468f;
        private const float RowHeight = 30f;

        private static readonly (string Key, string Action)[] Bindings =
        {
            ("WASD / flechas", "Moverte"),
            ("Ratón", "Mirar y girar"),
            ("Mayús izq.", "Correr hacia delante"),
            ("Espacio", "Saltar · mantén para subir más"),
            ("F", "Atacar con la espada"),
            ("Clic derecho", "Cubrirte con el escudo"),
            ("Ctrl izq.", "Esquivar · sin moverte, atrás"),
            ("Q", "Media vuelta"),
            ("R", "Volver al inicio")
        };

        private static readonly Color Ink = new Color(.93f, .95f, .89f);
        private static readonly Color Amber = new Color(.98f, .80f, .43f);
        private static readonly Color Border = new Color(.47f, .39f, .23f);
        private static readonly Color Pine = new Color(.047f, .085f, .068f, .98f);
        private static readonly Color FadedGold = new Color(.72f, .61f, .39f);
        private static readonly Color Muted = new Color(.73f, .80f, .72f);
        private static readonly Color Dimmer = new Color(.016f, .026f, .022f, .64f);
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
        private GUIStyle pauseButtonStyle, centeredCaptionStyle;
        private Font displayFont;
        private Texture2D paper, titleShade, trailEtching;
        private GUIStyle coverTitle, openingLine, smallRight, primaryButtonStyle;
        private bool titleGuide;
        private Texture2D studioLogo;
        private float logoUntil;
        private bool LogoIsVisible => studioLogo && Time.unscaledTime < logoUntil;
        private enum Prompt { None, Restart, Quit }
        private Prompt prompt;
        private float resultShownAt = -1f;

        internal void Configure(ForestSession game, Transform actor, Vector3 position)
        {
            session = game;
            player = actor;
            start = position;
            studioLogo = Resources.Load<Texture2D>("ForestBrand/StudioLogo");
            if (studioLogo) logoUntil = Time.unscaledTime + 1.65f;
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (LogoIsVisible)
            {
                if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame ||
                    keyboard.enterKey.wasPressedThisFrame)) logoUntil = 0f;
                return;
            }
            if (session && session.IsAtTitle)
            {
                if (keyboard == null) return;
                if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
                    session.BeginJourney();
                else if (keyboard.tabKey.wasPressedThisFrame)
                    titleGuide = !titleGuide;
                else if (keyboard.escapeKey.wasPressedThisFrame)
                    titleGuide = false;
                return;
            }
            if (session && session.IsPaused) return;
            prompt = Prompt.None;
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
            if (LogoIsVisible)
            {
                DrawStudioLogo();
                return;
            }
            EnsureStyles();
            float idealScale = Mathf.Clamp(Screen.height / 900f, .85f, 1.4f);
            float scale = Mathf.Min(idealScale, Screen.width / (PanelWidth + 40f), Screen.height / (PanelHeight + 85f));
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

        private void DrawStudioLogo()
        {
            Color previous = GUI.color;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color32(254, 254, 254, 255));
            float size = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * .28f, 90f, 240f);
            var logo = new Rect((Screen.width - size) * .5f, (Screen.height - size) * .5f, size, size);
            GUI.DrawTexture(logo, studioLogo, ScaleMode.ScaleToFit);
            GUI.color = previous;
        }

        private void DrawOverlay(float width, float height)
        {
            if (session && session.IsAtTitle)
            {
                DrawTitle(width, height);
                return;
            }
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
            const float height = 248f;
            float x = (screenWidth - width) * .5f;
            float y = (screenHeight - height) * .67f + settle;
            float center = x + width * .5f;
            Fill(new Rect(0f, 0f, screenWidth, screenHeight), new Color(.01f, .018f, .014f, .28f));
            DrawFrame(new Rect(x, y, width, height));
            DrawEvergreen(x + 39f, y + height - 19f, 42f, Border);
            DrawEvergreen(x + width - 39f, y + height - 19f, 42f, Border);

            if (won) DrawTempleGlyph(center, y + 19f);
            else DrawFallenBlade(center, y + 18f);
            GUI.Label(new Rect(x + 12f, y + 46f, width - 24f, 46f),
                won ? "VICTORIA" : "Has muerto", resultTitleStyle);
            Rule(center, y + 103f, 110f);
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

        private void DrawTitle(float width, float height)
        {
            GUI.DrawTexture(new Rect(0f, 0f, width, height), titleShade, ScaleMode.StretchToFill);
            float margin = Mathf.Max(27f, width * .074f);
            float top = Mathf.Max(36f, (height - 400f) * .48f);
            float column = Mathf.Min(width - margin * 2f, 440f);

            if (titleGuide)
            {
                DrawFieldGuide(new Rect(margin, (height - 440f) * .5f, column, 440f));
                return;
            }

            float titleSize = Mathf.Clamp(column * .18f, 56f, 78f);
            coverTitle.fontSize = Mathf.RoundToInt(titleSize);
            GUI.DrawTexture(new Rect(margin - 3f, top, 122f, 58f), trailEtching, ScaleMode.ScaleToFit);
            GUI.Label(new Rect(margin - 3f, top + 72f, column, 84f), "Lost in", coverTitle);
            GUI.Label(new Rect(margin - 3f, top + 72f + titleSize * .92f, column, 92f), "the Forest", coverTitle);
            GUI.Label(new Rect(margin + 1f, top + 236f, column, 48f),
                "Busca el templo. No te apartes del sendero.", openingLine);

            var startButton = new Rect(margin, top + 305f, Mathf.Min(267f, column), 52f);
            if (PauseButton(startButton, "Comenzar", true, "Intro")) session.BeginJourney();
            var guideButton = new Rect(startButton.x, startButton.y + 61f, startButton.width, 42f);
            if (PauseButton(guideButton, "Ver controles", false, "Tab")) titleGuide = true;
        }

        private void DrawFieldGuide(Rect panel)
        {
            DrawFrame(panel);
            GUI.Label(new Rect(panel.x + 22f, panel.y + 16f, panel.width - 44f, 24f), "GUÍA DEL VIAJERO", captionStyle);
            GUI.Label(new Rect(panel.x + 22f, panel.y + 40f, panel.width - 44f, 45f), "Controles", titleStyle);
            GUI.DrawTexture(new Rect(panel.xMax - 105f, panel.y + 22f, 78f, 37f), trailEtching, ScaleMode.ScaleToFit);
            Fill(new Rect(panel.x + 22f, panel.y + 87f, panel.width - 44f, 1f), Border);
            DrawBindings(panel.x + 18f, panel.y + 98f, panel.width - 36f);
            if (PauseButton(new Rect(panel.x + 22f, panel.y + 376f, panel.width - 44f, 43f),
                "Volver a la portada", true, "Esc"))
                titleGuide = false;
        }

        private void DrawPause(float screenWidth, float screenHeight)
        {
            Fill(new Rect(0f, 0f, screenWidth, screenHeight), Dimmer);
            bool wide = screenWidth >= 700f;
            float width = wide ? 624f : Mathf.Min(394f, screenWidth - 36f);
            float height = wide ? 326f : 425f;
            var panel = new Rect((screenWidth - width) * .5f, (screenHeight - height) * .5f, width, height);
            DrawFrame(panel);

            float left = panel.x + 28f;
            float top = panel.y + 24f;
            float inside = width - 56f;
            GUI.Label(new Rect(left, top, inside, 20f), "LOST IN THE FOREST", captionStyle);
            GUI.Label(new Rect(left, top + 22f, inside, 51f), "En pausa", titleStyle);
            GUI.DrawTexture(new Rect(panel.xMax - 139f, top + 12f, 105f, 49f), trailEtching, ScaleMode.ScaleToFit);
            Fill(new Rect(left, top + 82f, inside, 1f), Border);

            var button = new Rect(left, top + 101f, wide ? 251f : inside, 45f);
            if (prompt != Prompt.None)
            {
                DrawConfirmation(panel, button);
                return;
            }

            if (PauseButton(button, "Reanudar", true))
            {
                session.TogglePause();
                return;
            }
            button.y += 52f;
            if (PauseButton(button, "Reiniciar partida")) prompt = Prompt.Restart;
            button.y += 52f;
            if (PauseButton(button, "Salir del juego")) prompt = Prompt.Quit;

            float settingsX = wide ? panel.center.x + 23f : left;
            float settingsY = wide ? top + 101f : top + 266f;
            float settingsWidth = wide ? panel.xMax - 28f - settingsX : inside;
            if (wide) Fill(new Rect(panel.center.x - 1f, settingsY, 1f, 148f), Border);
            DrawVolume(new Rect(settingsX, settingsY, settingsWidth, 94f));
            GUI.Label(new Rect(left, panel.yMax - 27f, inside, 18f), "ESC  /  VOLVER AL JUEGO", smallRight);
        }

        private void DrawConfirmation(Rect panel, Rect button)
        {
            string detail = prompt == Prompt.Restart ? "Volverás al inicio del sendero." : "Se cerrará la partida actual.";
            GUI.Label(new Rect(button.x, button.y, panel.width - 56f, 38f), detail, openingLine);
            button.y += 54f;
            if (PauseButton(button, "Cancelar", true))
            {
                prompt = Prompt.None;
                return;
            }
            button.y += 52f;
            if (!PauseButton(button, prompt == Prompt.Restart ? "Sí, reiniciar" : "Sí, salir")) return;
            if (prompt == Prompt.Restart) session.ResetRun();
            else QuitGame();
            prompt = Prompt.None;
        }

        private void DrawVolume(Rect area)
        {
            float x = area.x;
            float y = area.y;
            float width = area.width;
            GUI.Label(new Rect(x, y, width, 20f), "AUDIO", captionStyle);
            GUI.Label(new Rect(x, y + 23f, width - 62f, 32f), "Volumen general", actionStyle);
            int percent = Mathf.RoundToInt(session.Volume * 100f);
            GUI.Label(new Rect(x + width - 62f, y + 23f, 62f, 32f),
                percent == 0 ? "Silencio" : $"{percent} %", smallRight);

            EventType input = Event.current.type;
            const float thumbWidth = 12f;
            float sliderY = y + 68f;
            Fill(new Rect(x + thumbWidth * .5f, sliderY - 1f, width - thumbWidth, 3f), AltRow);
            Fill(new Rect(x + thumbWidth * .5f, sliderY - 1f, (width - thumbWidth) * session.Volume, 3f), FadedGold);
            float volume = GUI.HorizontalSlider(new Rect(x, sliderY - 9f, width, 18f), session.Volume, 0f, 1f,
                GUIStyle.none, sliderThumb);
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

        private bool PauseButton(Rect area, string title, bool primary = false, string shortcut = null)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            Color surface = primary
                ? (hover ? new Color(.93f, .80f, .57f) : new Color(.82f, .70f, .47f))
                : (hover ? KeyBackground : AltRow);
            Fill(area, surface);
            bool pressed = GUI.Button(area, title, primary ? primaryButtonStyle : pauseButtonStyle);
            if (shortcut != null)
            {
                var tag = new Rect(area.xMax - 55f, area.y + 10f, 41f, area.height - 20f);
                Fill(tag, primary ? new Color(.21f, .16f, .07f, .16f) : KeyBackground);
                GUI.Label(tag, shortcut, primary ? primaryKeyStyle : keyStyle);
            }
            return pressed;
        }

        private void DrawFrame(Rect panel)
        {
            Fill(new Rect(panel.x + 4f, panel.y + 6f, panel.width, panel.height), Shadow);
            Fill(panel, Pine);
            GUI.DrawTexture(panel, paper, ScaleMode.StretchToFill);
            Fill(new Rect(panel.x, panel.y, panel.width, 1f), Border);
            Fill(new Rect(panel.x, panel.y, Mathf.Min(71f, panel.width), 2f), FadedGold);
        }

        private static void Rule(float center, float y, float width)
        {
            Fill(new Rect(center - width * .5f, y, width, 1f), Border);
            Diamond(center, y, 4, FadedGold);
        }

        private static void Diamond(float x, float y, int radius, Color tint)
        {
            for (int row = -radius; row <= radius; row++)
            {
                float half = radius - Mathf.Abs(row);
                Fill(new Rect(x - half, y + row, 2f * half + 1f, 1f), tint);
            }
        }

        // Una pequeña marca de grabado, la misma que aparece en la guía del viajero.
        private static void DrawEvergreen(float x, float ground, float height, Color tint)
        {
            Fill(new Rect(x - .5f, ground - height, 1f, height), tint);
            for (int tier = 0; tier < 4; tier++)
            {
                float tip = ground - height + height * .16f * tier;
                int length = Mathf.RoundToInt(height * (.19f + tier * .038f));
                for (int segment = 1; segment <= length; segment++)
                {
                    Fill(new Rect(x - segment, tip + segment, 1.4f, 1.35f), tint);
                    Fill(new Rect(x + segment - 1f, tip + segment, 1.4f, 1.35f), tint);
                }
            }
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
            DrawFrame(new Rect(x, y, 134f, 42f));
            GUI.Label(new Rect(x + 10f, y + 6f, 42f, 29f), "VIDA", captionStyle);
            for (int i = 0; i < ForestSession.MaxHealth; i++)
            {
                float center = x + 64f + i * 22f;
                Diamond(center, y + 21f, 8, Border);
                Diamond(center, y + 21f, 6, i < session.RemainingHealth ? new Color(.90f, .40f, .30f) : AltRow);
            }
        }

        private void DrawPanel(float x, float y)
        {
            float height = expanded ? PanelHeight : 48f;
            DrawFrame(new Rect(x, y, PanelWidth, height));

            if (!expanded)
            {
                GUI.Label(new Rect(x + 15f, y + 5f, 157f, 36f), "Lost in the Forest", actionStyle);
                DrawKey(x + 258f, y + 10f, 44f, "Tab");
                GUI.Label(new Rect(x + 309f, y + 5f, 76f, 36f), "Controles", actionStyle);
                DrawKey(x + 178f, y + 10f, 55f, "Esc");
                return;
            }

            GUI.Label(new Rect(x + 21f, y + 16f, 325f, 23f), "GUÍA DEL VIAJERO", captionStyle);
            GUI.Label(new Rect(x + 20f, y + 38f, 310f, 45f), "Lost in the Forest", titleStyle);
            GUI.Label(new Rect(x + 21f, y + 82f, 305f, 28f), "Sigue el sendero hasta el templo.", actionStyle);
            DrawEvergreen(x + 350f, y + 96f, 43f, FadedGold);
            DrawEvergreen(x + 365f, y + 96f, 24f, Border);
            Rule(x + PanelWidth * .5f, y + 119f, PanelWidth - 42f);
            DrawBindings(x + 16f, y + 133f);
            Fill(new Rect(x + 21f, y + 412f, PanelWidth - 42f, 1f), Border);
            DrawKey(x + 21f, y + 425f, 45f, "Tab");
            GUI.Label(new Rect(x + 75f, y + 421f, 130f, 33f), "Ocultar guía", actionStyle);
            DrawKey(x + 212f, y + 425f, 45f, "Esc");
            GUI.Label(new Rect(x + 266f, y + 421f, 108f, 33f), "Pausar", actionStyle);
        }

        private void DrawBindings(float x, float y, float width = 358f)
        {
            for (int i = 0; i < Bindings.Length; i++)
            {
                float rowY = y + i * RowHeight;
                var (key, action) = Bindings[i];
                if (i % 2 == 0) Fill(new Rect(x, rowY, width, RowHeight), AltRow);
                DrawKey(x + 5f, rowY + 3f, 112f, key);
                GUI.Label(new Rect(x + 130f, rowY, width - 136f, RowHeight), action, actionStyle);
            }
        }

        private void DrawKey(float x, float y, float width, string text)
        {
            var rect = new Rect(x, y, width, 24f);
            Fill(rect, KeyBackground);
            Fill(new Rect(x + 1f, y + 22f, width - 2f, 1f), Border);
            GUI.Label(rect, text, keyStyle);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            paper = MakePaper();
            titleShade = MakeTitleShade();
            trailEtching = MakeTrailEtching();
            var installedFonts = Font.GetOSInstalledFontNames();
            foreach (string face in new[] { "Georgia", "Liberation Serif", "DejaVu Serif" })
            {
                if (System.Array.IndexOf(installedFonts, face) < 0) continue;
                displayFont = Font.CreateDynamicFontFromOSFont(face, 34);
                if (displayFont) break;
            }
            sliderThumb = new GUIStyle(GUI.skin.horizontalSliderThumb)
            {
                fixedWidth = 12f,
                fixedHeight = 16f,
                margin = new RectOffset()
            };
            sliderThumb.normal.background = Texture2D.whiteTexture;
            sliderThumb.hover.background = Texture2D.whiteTexture;
            sliderThumb.active.background = Texture2D.whiteTexture;
            titleStyle = Label(32, Ink, FontStyle.Bold);
            actionStyle = Label(15, Ink);
            keyStyle = Label(13, Amber, FontStyle.Bold, TextAnchor.MiddleCenter);
            captionStyle = Label(12, Amber, FontStyle.Bold);
            resultTitleStyle = Label(37, Amber, FontStyle.Bold, TextAnchor.MiddleCenter);
            resultMessageStyle = Label(17, Ink, FontStyle.Italic, TextAnchor.MiddleCenter);
            resultMessageStyle.wordWrap = true;
            resultHintStyle = Label(15, Ink);
            coverTitle = Label(57, Ink, FontStyle.Normal, TextAnchor.UpperLeft);
            openingLine = Label(17, Muted, FontStyle.Italic);
            openingLine.wordWrap = true;
            smallRight = Label(12, FadedGold, FontStyle.Bold, TextAnchor.MiddleRight);
            centeredCaptionStyle = Label(12, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
            if (displayFont)
            {
                titleStyle.font = displayFont;
                resultTitleStyle.font = displayFont;
                resultMessageStyle.font = displayFont;
                coverTitle.font = displayFont;
                openingLine.font = displayFont;
            }
            pauseButtonStyle = Label(16, Ink, FontStyle.Bold);
            pauseButtonStyle.padding.left = 16;
            pauseButtonStyle.hover.textColor = Color.white;
            pauseButtonStyle.active.textColor = Amber;
            var buttonInk = new Color(.12f, .10f, .055f);
            primaryButtonStyle = Label(17, buttonInk, FontStyle.Bold);
            primaryButtonStyle.padding.left = 16;
            primaryButtonStyle.hover.textColor = buttonInk;
            primaryButtonStyle.active.textColor = buttonInk;
            primaryKeyStyle = Label(12, buttonInk, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        private GUIStyle sliderThumb, primaryKeyStyle;

        private static Texture2D MakeTrailEtching()
        {
            const int width = 168;
            const int height = 80;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Grabado del sendero",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[width * height];
            var gold = new Color32(231, 199, 130, 212);
            var pale = new Color32(223, 195, 139, 113);

            void Line(int ax, int ay, int bx, int by, Color32 color)
            {
                int count = Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay));
                for (int step = 0; step <= count; step++)
                {
                    float t = (float)step / Mathf.Max(count, 1);
                    int x = Mathf.RoundToInt(Mathf.Lerp(ax, bx, t));
                    int y = Mathf.RoundToInt(Mathf.Lerp(ay, by, t));
                    int i = y * width + x;
                    if (pixels[i].a < color.a) pixels[i] = color;
                }
            }

            void PineTree(int x, int foot, int size, Color32 color)
            {
                Line(x, foot, x, foot + size, color);
                for (int tier = 0; tier < 5; tier++)
                {
                    int crown = foot + size - tier * size / 7;
                    int reach = size * (tier + 3) / 22;
                    Line(x, crown, x - reach, crown - size / 5, color);
                    Line(x, crown - 1, x + reach, crown - size / 5 - 1, color);
                }
            }

            PineTree(30, 21, 33, pale);
            PineTree(51, 24, 49, gold);
            PineTree(74, 30, 33, pale);
            PineTree(112, 31, 29, pale);
            PineTree(132, 26, 42, gold);
            PineTree(151, 24, 27, pale);
            Line(10, 22, 38, 19, pale);
            Line(38, 19, 62, 23, pale);
            Line(119, 17, 137, 21, pale);
            Line(137, 21, 158, 19, pale);
            Line(70, 5, 94, 15, gold);
            Line(94, 15, 101, 22, gold);
            Line(101, 22, 88, 30, gold);
            Line(88, 30, 96, 38, pale);
            Line(91, 4, 109, 14, pale);
            Line(109, 14, 111, 21, pale);
            Line(111, 21, 99, 30, pale);

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D MakePaper()
        {
            const int size = 160;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Papel teñido",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int grain = ((x * 53 ^ y * 97 ^ (x * y * 31)) & 15) - 7;
                float gradient = (float)y / size;
                float light = Mathf.Max(0f, 1f - Mathf.Abs((float)x / size - .23f) * 1.5f);
                int tone = Mathf.RoundToInt(7 * gradient + 6 * light * gradient + grain * .45f);
                pixels[y * size + x] = new Color32((byte)(13 + tone), (byte)(23 + tone),
                    (byte)(19 + tone), 253);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D MakeTitleShade()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Sombra del bosque",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float across = x / (size - 1f);
                float edge = Mathf.Abs(y / (size - 1f) - .5f) * 2f;
                float shade = Mathf.Clamp01(.94f - .87f * Mathf.SmoothStep(0f, 1f, across) + .27f * edge * edge);
                pixels[y * size + x] = new Color32(9, 17, 13, (byte)Mathf.RoundToInt(shade * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (paper) Destroy(paper);
            if (titleShade) Destroy(titleShade);
            if (trailEtching) Destroy(trailEtching);
            if (displayFont) Destroy(displayFont);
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
