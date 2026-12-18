using UnityEngine;
using UnityEngine.InputSystem;

namespace Magasa.Forest
{
    internal sealed class ForestControls : MonoBehaviour
    {
        private static readonly string[] Keys = { "WASD / flechas", "Ratón", "Mayús", "Espacio", "F", "R" };
        private static readonly string[] Actions = { "Moverse", "Girar y mirar", "Correr hacia delante", "Saltar", "Derrotar goblins", "Volver al inicio" };
        private static readonly Color Ink = new Color(.93f, .95f, .89f);
        private static readonly Color Gold = new Color(.98f, .80f, .43f);
        private static readonly Color Panel = new Color(.04f, .08f, .07f, .95f);

        private Transform player;
        private Vector3 start;
        private bool expanded = true;
        private bool firstSteps = true;
        private GUIStyle heading, subtitle, key, action, hint, eyebrow;

        internal void SetStart(Transform actor, Vector3 position)
        {
            player = actor;
            start = position;
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
            {
                expanded = !expanded;
                firstSteps = false;
            }

            // Tras los primeros pasos, el panel deja libre el campo de visión.
            if (firstSteps && player && ForestSession.Horizontal(player.position - start).sqrMagnitude > 16f)
            {
                expanded = false;
                firstSteps = false;
            }
        }

        private void OnGUI()
        {
            if (heading == null)
            {
                heading = Label(28, Color.white, FontStyle.Bold);
                subtitle = Label(16, Ink);
                key = Label(15, Gold, FontStyle.Bold);
                action = Label(16, Ink);
                hint = Label(13, Ink);
                eyebrow = Label(12, Gold, FontStyle.Bold);
            }

            const float x = 20f, y = 20f, width = 346f;
            float scale = Mathf.Min(1f, Screen.width / 415f, Screen.height / 410f);
            Matrix4x4 previousMatrix = GUI.matrix;
            Color previous = GUI.color;
            GUI.matrix = previousMatrix * Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float height = expanded ? 324f : 36f;
            Fill(new Rect(x + 4f, y + 5f, width, height), new Color(0f, 0f, 0f, .34f));
            Fill(new Rect(x, y, width, height), Panel);
            Fill(new Rect(x, y, width, 2f), Gold);
            Fill(new Rect(x, y + height - 1f, width, 1f), new Color(.52f, .43f, .24f, .9f));

            if (expanded)
            {
                GUI.Label(new Rect(x + 18f, y + 12f, width - 36f, 20f), "◆  GUÍA DEL VIAJERO", eyebrow);
                GUI.Label(new Rect(x + 16f, y + 30f, width - 32f, 35f), "El Bosque Perdido", heading);
                GUI.Label(new Rect(x + 17f, y + 69f, width - 32f, 25f), "Objetivo: llega al templo", subtitle);
                Fill(new Rect(x + 19f, y + 100f, width - 38f, 1f), new Color(.52f, .43f, .24f, .9f));
                for (int i = 0; i < Keys.Length; i++)
                {
                    float line = y + 112f + i * 26f;
                    Fill(new Rect(x + 18f, line, 121f, 22f), new Color(.15f, .21f, .15f));
                    GUI.Label(new Rect(x + 23f, line, 114f, 22f), Keys[i], key);
                    GUI.Label(new Rect(x + 150f, line, width - 160f, 22f), Actions[i], action);
                }
                GUI.Label(new Rect(x + 18f, y + 282f, width - 26f, 24f), "Tab  Ocultar    ·    Esc  Liberar ratón", hint);
            }
            else
                GUI.Label(new Rect(x + 16f, y + 5f, width - 24f, 24f), "Llega al templo    ·    Tab  Controles", hint);

            GUI.color = previous;
            GUI.matrix = previousMatrix;
        }

        private static void Fill(Rect area, Color tint)
        {
            GUI.color = tint;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private static GUIStyle Label(int size, Color text, FontStyle font = FontStyle.Normal)
        {
            var label = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = font };
            label.normal.textColor = text;
            return label;
        }
    }
}
