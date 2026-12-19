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
        private Texture2D paper, titleShade, trailEtching, forestSketch;
        private GUIStyle coverTitle, openingLine, smallRight, primaryButtonStyle, chapterLabel;
        private GUIStyle cardNote, cardNumber, mapLabel, mapCaption;
        private bool titleGuide;
        private Texture2D studioLogo;
        private const float LogoDuration = 3.15f;
        private float logoOnScreen;
        private int lastLogoFrame = -1;
        private bool logoDismissed;
        private float coverShownAt = -1f;
        private bool LogoIsVisible => studioLogo && !logoDismissed && logoOnScreen < LogoDuration;

        private enum Prompt { None, Restart, Quit }
        private Prompt prompt;
        private float resultShownAt = -1f;

        internal void Configure(ForestSession game, Transform actor, Vector3 position)
        {
            session = game;
            player = actor;
            start = position;
            studioLogo = Resources.Load<Texture2D>("ForestBrand/StudioLogo");

        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (LogoIsVisible)
            {
                if (logoOnScreen >= 1.5f && keyboard != null && (keyboard.escapeKey.wasPressedThisFrame ||
                    keyboard.enterKey.wasPressedThisFrame)) logoDismissed = true;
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
            // El reloj solo corre si ya se está pintando la intro en una ventana activa.
            if (Event.current.type == EventType.Repaint && lastLogoFrame != Time.frameCount)
            {
                if (lastLogoFrame >= 0 && Application.isFocused)
                    logoOnScreen += Mathf.Min(Time.unscaledDeltaTime, .05f);
                lastLogoFrame = Time.frameCount;
            }

            Color previous = GUI.color;
            int previousDepth = GUI.depth;
            GUI.depth = -100;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color32(254, 254, 254, 255));
            float size = Mathf.Clamp(Mathf.Min(Screen.width, Screen.height) * .36f, 96f, 270f);
            var logo = new Rect((Screen.width - size) * .5f, (Screen.height - size) * .5f, size, size);
            GUI.color = new Color(1f, 1f, 1f, Mathf.Min(1f, (LogoDuration - logoOnScreen) * 4f));
            GUI.DrawTexture(logo, studioLogo, ScaleMode.ScaleToFit);
            GUI.color = previous;
            GUI.depth = previousDepth;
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
            float margin = Mathf.Max(25f, width * .074f);
            float column = Mathf.Min(width - margin * 2f, 505f);
            if (coverShownAt < 0f) coverShownAt = Time.unscaledTime;
            float arrival = Mathf.Clamp01((Time.unscaledTime - coverShownAt) / .42f);

            if (titleGuide)
            {
                DrawFieldGuide(width, height);
                return;
            }

            var brass = new Color(.78f, .66f, .43f, .75f);
            if (width >= 790f)
            {
                float plateWidth = Mathf.Min(width * .405f, 480f);
                float plateHeight = Mathf.Min(height * .60f, plateWidth * .94f);
                var plate = new Rect(width - margin - plateWidth, (height - plateHeight) * .44f,
                    plateWidth, plateHeight);
                column = Mathf.Min(column, plate.x - margin - 24f);
                DrawMapPlate(plate);
            }

            float top = Mathf.Max(39f, (height - 422f) * .47f) + 10f * (1f - arrival);
            float size = Mathf.Clamp(column * .18f, 52f, 88f);
            coverTitle.fontSize = Mathf.RoundToInt(size);
            Fill(new Rect(margin, top + 11f, 21f, 1f), brass);
            GUI.Label(new Rect(margin + 32f, top, column - 32f, 23f), "EL SENDERO DEL TEMPLO", chapterLabel);

            float titleTop = top + 35f;
            GUI.Label(new Rect(margin - 4f, titleTop, column, size + 22f), "Lost in", coverTitle);
            GUI.Label(new Rect(margin - 4f, titleTop + size * .85f, column, size + 22f), "the Forest", coverTitle);
            float lineTop = titleTop + size * 1.85f + 20f;
            GUI.Label(new Rect(margin, lineTop, column, 38f),
                "El sendero se pierde entre los pinos.", openingLine);

            var play = new Rect(margin, lineTop + 51f, Mathf.Min(264f, column), 49f);
            if (PauseButton(play, "Comenzar", true, "Intro")) session.BeginJourney();
            var guide = new Rect(play.x, play.yMax + 8f, play.width, 40f);
            if (QuietButton(guide, "Controles", "Tab")) titleGuide = true;
        }

        private void DrawMapPlate(Rect plate)
        {
            if (plate.width < 28f || plate.height < 32f) return;

            var slate = new Color(.057f, .103f, .096f, 1f);
            var well = new Color(.085f, .140f, .128f, 1f);
            var rule = new Color(.26f, .35f, .31f, 1f);
            Fill(plate, slate);

            float inset = Mathf.Min(Mathf.Clamp(plate.width * .055f, 8f, 26f), plate.height * .25f);
            bool showCaption = plate.height >= 115f && plate.width >= 170f;
            float footer = showCaption ? 36f : 0f;
            var art = new Rect(plate.x + inset, plate.y + inset, plate.width - inset * 2f, plate.height - inset * 2f - footer);
            Fill(art, well);
            if (forestSketch)
            {
                float breathingRoom = Mathf.Clamp(Mathf.Min(art.width, art.height) * .04f, 2f, 12f);
                var print = new Rect(art.x + breathingRoom, art.y + breathingRoom,
                    art.width - breathingRoom * 2f, art.height - breathingRoom * 2f);
                if (print.width > 0f && print.height > 0f)
                    GUI.DrawTexture(print, forestSketch, ScaleMode.ScaleToFit, true);
            }

            if (!showCaption) return;

            float baseline = art.yMax + 8f;
            Fill(new Rect(art.x, baseline, art.width, 1f), rule);
            GUI.Label(new Rect(art.x, baseline + 4f, art.width - 30f, 21f),
                plate.width >= 265f ? "Templo entre los pinos" : "El templo", mapCaption);
            GUI.Label(new Rect(art.xMax - 28f, baseline + 4f, 28f, 21f), "01", mapLabel);
        }

        private bool QuietButton(Rect area, string title, string shortcut)
        {
            bool hover = area.Contains(Event.current.mousePosition);
            if (hover) Fill(area, new Color(.14f, .21f, .17f, .82f));
            Fill(new Rect(area.x, area.yMax - 1f, area.width, 1f), hover ? FadedGold : Border);
            bool pressed = GUI.Button(area, title, pauseButtonStyle);
            if (shortcut != null)
            {
                var tag = new Rect(area.xMax - 55f, area.y + 8f, 41f, area.height - 16f);
                Fill(tag, hover ? AltRow : KeyBackground);
                GUI.Label(tag, shortcut, keyStyle);
            }
            return pressed;
        }

        private void DrawFieldGuide(float screenWidth, float screenHeight)
        {
            bool wide = screenWidth >= 842f;
            float width = Mathf.Min(wide ? 770f : 471f, screenWidth - 36f);
            float height = wide ? 388f : 516f;
            var panel = new Rect((screenWidth - width) * .5f, (screenHeight - height) * .5f, width, height);
            Fill(new Rect(0f, 0f, screenWidth, screenHeight), new Color(.025f, .04f, .029f, .46f));
            DrawFrame(panel);
            DrawMenuHeading(panel, "Controles", "Guía del viajero", "01");

            float x = panel.x + 25f, y = panel.y + 105f, inside = width - 50f;
            if (wide)
            {
                float half = (inside - 32f) * .5f;
                DrawBindingGroup(x, y, half, "Moverse", MovementBindings);
                DrawBindingGroup(x + half + 32f, y, half, "Combatir y volver", CombatBindings);
                Fill(new Rect(x + half + 16f, y + 4f, 1f, 185f), Border);
            }
            else
            {
                DrawBindingGroup(x, y, inside, "Moverse", MovementBindings);
                DrawBindingGroup(x, y + 173f, inside, "Combatir y volver", CombatBindings);
            }

            float footer = panel.yMax - 54f;
            Fill(new Rect(x, footer - 6f, inside, 1f), Border);
            if (QuietButton(new Rect(x, footer, Mathf.Min(243f, inside), 36f), "Volver a la portada", "Esc"))
                titleGuide = false;
        }

        private static readonly int[] MovementBindings = { 0, 1, 2, 3, 7 };
        private static readonly int[] CombatBindings = { 4, 5, 6, 8 };

        private void DrawBindingGroup(float x, float y, float width, string group, int[] rows)
        {
            GUI.Label(new Rect(x, y, width, 25f), group, cardNote);
            float rowY = y + 28f;
            foreach (int index in rows)
            {
                var (key, action) = Bindings[index];
                float keyWidth = width < 345f ? 101f : 111f;
                DrawKey(x, rowY + 2f, keyWidth, key);
                GUI.Label(new Rect(x + keyWidth + 12f, rowY, width - keyWidth - 12f, 27f), action, actionStyle);
                rowY += 28f;
            }
        }

        private void DrawMenuHeading(Rect panel, string title, string note, string index)
        {
            float x = panel.x + 25f, top = panel.y + 19f, width = panel.width - 50f;
            GUI.Label(new Rect(x, top, width - 70f, 44f), title, titleStyle);
            GUI.Label(new Rect(x, top + 42f, width - 70f, 25f), note, cardNote);
            GUI.Label(new Rect(x + width - 57f, top + 5f, 57f, 55f), index, cardNumber);
            Fill(new Rect(x, top + 72f, width, 1f), Border);
            Fill(new Rect(x, top + 72f, 29f, 1f), FadedGold);
        }

        private void DrawPause(float screenWidth, float screenHeight)
        {
            Fill(new Rect(0f, 0f, screenWidth, screenHeight), Dimmer);
            bool wide = screenWidth >= 710f;
            float width = wide ? 652f : Mathf.Min(433f, screenWidth - 36f);
            float height = wide ? 332f : 438f;
            var panel = new Rect((screenWidth - width) * .5f, (screenHeight - height) * .5f, width, height);
            DrawFrame(panel);
            DrawMenuHeading(panel, "En pausa", "Lost in the Forest", "02");

            float left = panel.x + 25f, inside = width - 50f;
            var button = new Rect(left, panel.y + 105f, wide ? 273f : inside, 45f);
            if (prompt != Prompt.None)
            {
                DrawConfirmation(panel, button);
                return;
            }

            if (PauseButton(button, "Reanudar", true, "Esc"))
            {
                session.TogglePause();
                return;
            }
            button.y += 53f;
            if (QuietButton(button, "Reiniciar partida", null)) prompt = Prompt.Restart;
            button.y += 50f;
            if (QuietButton(button, "Salir del juego", null)) prompt = Prompt.Quit;

            float settingsX = wide ? panel.center.x + 26f : left;
            float settingsY = wide ? panel.y + 111f : panel.y + 268f;
            float settingsWidth = wide ? panel.xMax - 25f - settingsX : inside;
            if (wide) Fill(new Rect(panel.center.x - 3f, settingsY, 1f, 146f), Border);
            else Fill(new Rect(settingsX, settingsY - 5f, settingsWidth, 1f), Border);
            DrawVolume(new Rect(settingsX, settingsY, settingsWidth, 94f));
            GUI.Label(new Rect(left, panel.yMax - 32f, inside, 18f), "ESC  /  VOLVER AL JUEGO", smallRight);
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
            var rule = primary ? new Color(.97f, .86f, .61f) : (hover ? FadedGold : Border);
            Fill(new Rect(area.x, area.y, area.width, 1f), rule);
            Fill(new Rect(area.x, area.yMax - 1f, area.width, 1f), rule * new Color(1f, 1f, 1f, .42f));
            if (primary || hover) Fill(new Rect(area.x, area.y + 1f, 2f, area.height - 2f), rule);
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
            forestSketch = MakeForestSketch();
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
            coverTitle = Label(57, new Color(.96f, .91f, .78f), FontStyle.Normal, TextAnchor.UpperLeft);
            chapterLabel = Label(12, new Color(.88f, .73f, .47f), FontStyle.Bold);
            openingLine = Label(17, Muted, FontStyle.Italic);
            openingLine.wordWrap = true;
            smallRight = Label(12, FadedGold, FontStyle.Bold, TextAnchor.MiddleRight);
            centeredCaptionStyle = Label(12, Muted, FontStyle.Bold, TextAnchor.MiddleCenter);
            cardNote = Label(16, new Color(.84f, .76f, .60f), FontStyle.Italic);
            cardNumber = Label(29, new Color(.74f, .62f, .39f), FontStyle.Normal, TextAnchor.MiddleRight);
            mapLabel = Label(11, new Color(.66f, .74f, .70f), FontStyle.Bold, TextAnchor.MiddleRight);
            mapCaption = Label(14, new Color(.88f, .90f, .84f), FontStyle.Italic, TextAnchor.MiddleLeft);
            if (displayFont)
            {
                titleStyle.font = displayFont;
                resultTitleStyle.font = displayFont;
                resultMessageStyle.font = displayFont;
                coverTitle.font = displayFont;
                cardNote.font = displayFont;
                cardNumber.font = displayFont;
                mapCaption.font = displayFont;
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

        private static Texture2D MakeForestSketch()
        {
            // Placa inspirada en los grabados topográficos: curvas, sendero y frontón.
            const int width = 512, height = 370;
            var pixels = new Color32[width * height];
            var ink = new Color32(231, 205, 150, 203);
            var light = new Color32(227, 197, 138, 106);
            var trace = new Color32(219, 194, 139, 55);

            void Stroke(float ax, float ay, float bx, float by, Color32 color, int weight = 1)
            {
                int count = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(bx - ax), Mathf.Abs(by - ay))));
                for (int step = 0; step <= count; step++)
                {
                    float t = (float)step / count;
                    int x = Mathf.RoundToInt(Mathf.Lerp(ax, bx, t));
                    int y = Mathf.RoundToInt(Mathf.Lerp(ay, by, t));
                    for (int dy = 0; dy < weight; dy++)
                    {
                        if (x < 0 || x >= width || y + dy < 0 || y + dy >= height) continue;
                        int index = (y + dy) * width + x;
                        if (pixels[index].a < color.a) pixels[index] = color;
                    }
                }
            }

            void Pine(float x, float y, float h)
            {
                Stroke(x, y, x + .8f, y + h, light);
                for (int i = 0; i < 5; i++)
                {
                    float tier = y + h * (.85f - i * .125f);
                    float reach = h * (.08f + i * .041f);
                    Stroke(x, tier, x - reach, tier - h * .22f, light);
                    Stroke(x, tier - 1f, x + reach, tier - h * .23f, trace);
                }
            }

            // Curvas de nivel abiertas para dejar respirar el centro de la placa.
            for (int ring = 0; ring < 10; ring++)
            {
                float rx = 109f + ring * 9f;
                float ry = 62f + ring * 8f;
                Vector2 last = default;
                for (int i = 0; i <= 146; i++)
                {
                    float a = Mathf.Lerp(.17f, 2.92f, i / 146f);
                    float ridge = 1f + .065f * Mathf.Sin(a * 7f) + .035f * Mathf.Cos(a * 13f);
                    var next = new Vector2(247f + rx * Mathf.Cos(a) * ridge,
                        128f + ry * Mathf.Sin(a) * ridge);
                    if (i > 0) Stroke(last.x, last.y, next.x, next.y, ring % 3 == 0 ? light : trace);
                    last = next;
                }
            }

            foreach (var tree in new[] {
                new Vector3(44, 99, 69), new Vector3(81, 103, 38), new Vector3(103, 135, 47),
                new Vector3(127, 149, 28), new Vector3(151, 169, 24), new Vector3(351, 145, 41),
                new Vector3(381, 130, 48), new Vector3(416, 110, 63), new Vector3(450, 98, 75),
                new Vector3(468, 94, 41), new Vector3(385, 263, 35), new Vector3(121, 251, 37)
            }) Pine(tree.x, tree.y, tree.z);

            var trail = new[] {
                new Vector2(155, 37), new Vector2(178, 52), new Vector2(241, 73), new Vector2(297, 99),
                new Vector2(305, 119), new Vector2(289, 133), new Vector2(246, 145), new Vector2(224, 161),
                new Vector2(233, 178), new Vector2(258, 193), new Vector2(272, 211), new Vector2(259, 231),
                new Vector2(244, 245), new Vector2(254, 268)
            };
            for (int i = 1; i < trail.Length; i++)
            {
                var a = trail[i - 1];
                var b = trail[i];
                float span = Mathf.Lerp(14f, 3f, i / (float)trail.Length);
                Stroke(a.x - span, a.y, b.x - span, b.y, light, 2);
                Stroke(a.x + span, a.y - 2f, b.x + span, b.y - 2f, ink, 2);
            }

            Stroke(211, 294, 254, 323, ink, 2);
            Stroke(254, 323, 302, 294, ink, 2);
            Stroke(211, 294, 302, 294, ink, 2);
            Stroke(226, 299, 253, 316, light);
            Stroke(253, 316, 284, 299, light);
            for (int col = 220; col <= 292; col += 18)
            {
                Stroke(col, 270, col, 291, ink, 2);
                Stroke(col + 3, 270, col + 3, 290, light);
            }
            Stroke(211, 270, 301, 270, ink, 2);
            Stroke(204, 266, 306, 266, light, 2);
            Stroke(199, 262, 311, 262, trace, 2);
            Stroke(62, 33, 134, 33, trace);
            Stroke(316, 33, 450, 33, trace);

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Grabado del templo",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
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
                float shade = Mathf.Clamp01(.98f - .72f * Mathf.SmoothStep(0f, 1f, across) + .24f * edge * edge);
                pixels[y * size + x] = new Color32(12, 21, 17, (byte)Mathf.RoundToInt(shade * 255f));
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
            if (forestSketch) Destroy(forestSketch);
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
