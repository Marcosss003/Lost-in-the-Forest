using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Magasa.Forest
{
    // Binds the gameplay to the markers already placed in the academic scene.
    internal static class ForestEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Enter;
            SceneManager.sceneLoaded += Enter;
        }

        // Also handle Play in the Editor when Unity keeps the first scene loaded.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnterInitialScene()
        {
            Enter(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void Enter(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "PrincipalForest") return;
            foreach (GameObject existing in scene.GetRootGameObjects())
                if (existing.TryGetComponent<ForestSession>(out _)) return;
            var start = GameObject.Find("PlayerSpawn");
            var exit = GameObject.Find("LevelEnd");
            var enemy = GameObject.Find("EnemySpawn");
            var view = Camera.main;
            if (!start || !exit || !enemy || !view)
            {
                Debug.LogError("Lost in the Forest: faltan PlayerSpawn, LevelEnd, EnemySpawn o Main Camera.");
                return;
            }

            var root = new GameObject("Actividad 2 - Sistema de juego");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<ForestSession>().Configure(start.transform, exit.transform, enemy.transform, view);
        }
    }

    public sealed class ForestSession : MonoBehaviour
    {
        private enum State { Playing, Caught, Won }
        private State state;
        private ForestWalker walker;
        private readonly ForestSentinel[] goblins = new ForestSentinel[2];
        private float nextStrike;
        private Transform exit;
        private Transform result;
        private TextMesh resultText;
        private Vector3 exitGround;
        private Vector3 start;
        private Vector3 enemyOrigin;
        private float resetAt;
        private float minimumY;

        internal void Configure(Transform startMarker, Transform exitMarker, Transform enemyMarker, Camera view)
        {
            exit = exitMarker;
            exitGround = FindGround(exit.position);
            var markerMesh = enemyMarker.GetComponentInChildren<Renderer>();
            Material enemyMaterial = markerMesh ? markerMesh.sharedMaterial : null;
            HideSpawnMarker(startMarker);
            HideSpawnMarker(enemyMarker);
            foreach (Collider shape in exit.GetComponentsInChildren<Collider>()) shape.enabled = false;
            start = FindGround(startMarker.position);
            enemyOrigin = FindGround(enemyMarker.position);
            minimumY = Mathf.Min(start.y, exit.position.y, enemyOrigin.y) - 25f;

            var player = new GameObject("Explorador");
            player.transform.SetParent(transform, false);
            player.layer = 2; // The camera ignores the player body during its obstruction cast.
            ForestBlockout.Knight(player.transform, enemyMaterial);
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.32f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.35f;
            controller.skinWidth = 0.035f;
            controller.slopeLimit = 55f;
            controller.minMoveDistance = 0f;
            walker = player.AddComponent<ForestWalker>();
            walker.Configure(controller, view.transform);

            for (int i = 0; i < goblins.Length; i++)
            {
                bool scout = i == 1;
                var actor = new GameObject(scout ? "Goblin explorador" : "Goblin guardián");
                actor.transform.SetParent(transform, false);
                Renderer tunic = ForestBlockout.Goblin(actor.transform, enemyMaterial, scout);
                goblins[i] = actor.AddComponent<ForestSentinel>();
                goblins[i].Configure(tunic, scout);
            }

            var sign = new GameObject("Objetivo en el escenario");
            sign.transform.SetParent(transform, false);
            sign.transform.position = start + Vector3.ClampMagnitude(Horizontal(exit.position - start), 4f) + Vector3.up * 1.9f;
            var signText = MakeText(sign, "Llega al templo\nWASD · Ratón · Espacio para saltar\nMayús: correr · F: espada\nR: reiniciar · Esc: liberar ratón", 0.026f);
            signText.color = new Color(1f, 0.97f, 0.77f);
            sign.transform.rotation = Quaternion.LookRotation(Horizontal(sign.transform.position - start));

            result = new GameObject("Final del recorrido").transform;
            result.SetParent(transform, false);
            resultText = MakeText(result.gameObject, "", 0.021f);
            result.gameObject.SetActive(false);
            ResetRun();
        }

        private static void HideSpawnMarker(Transform marker)
        {
            foreach (Collider shape in marker.GetComponentsInChildren<Collider>()) shape.enabled = false;
            foreach (Renderer mesh in marker.GetComponentsInChildren<Renderer>()) mesh.enabled = false;
        }

        private static TextMesh MakeText(GameObject go, string value, float size)
        {
            var label = go.AddComponent<TextMesh>();
            label.text = value;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 60;
            label.characterSize = size;
            label.color = Color.white;
            return label;
        }

        private void Update()
        {
            if (!walker || !goblins[0] || !goblins[1]) return;
            if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            { ResetRun(); return; }

            if (state == State.Caught)
            {
                if (Time.time >= resetAt) ResetRun();
                return;
            }
            if (state == State.Won) return;
            if (walker.transform.position.y < minimumY) { Lose(); return; }

            Vector3 fromExit = walker.transform.position - exitGround;
            // World-space distance keeps the original marker prefab and needs no trigger collider.
            if (Horizontal(fromExit).sqrMagnitude <= 16f && Mathf.Abs(fromExit.y) <= 5f)
            {
                Win();
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked) return;
            if (Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame &&
                Time.time >= nextStrike)
            {
                nextStrike = Time.time + 0.65f;
                ForestSentinel closest = null;
                float closestDistance = 2.45f;
                foreach (ForestSentinel goblin in goblins)
                {
                    if (!goblin.CanBeHit(walker, out float distance) || distance >= closestDistance) continue;
                    closestDistance = distance;
                    closest = goblin;
                }
                if (closest) closest.Stagger();
            }
            foreach (ForestSentinel goblin in goblins)
            {
                if (goblin.Tick(walker, Time.deltaTime)) { Lose(); break; }
            }
        }

        private void Lose()
        {
            state = State.Caught;
            walker.SetPlaying(false);
            ShowResult("Te ha atrapado un goblin");
            resetAt = Time.time + 1.15f;
        }

        private void Win()
        {
            state = State.Won;
            walker.SetPlaying(false);
            ShowResult("Has llegado al templo\nPulsa R para volver al inicio");
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ShowResult(string message)
        {
            Transform view = walker.View;
            // A world-space sign, not a HUD or a second scene.
            result.position = view.position + view.forward * 1.45f;
            result.rotation = view.rotation;
            resultText.text = message;
            result.gameObject.SetActive(true);
        }

        private void ResetRun()
        {
            state = State.Playing;
            walker.Place(start, Horizontal(exit.position - start));
            goblins[0].ResetAt(enemyOrigin);
            goblins[1].ResetAt(FindGround(enemyOrigin + new Vector3(-9f, 0f, -16f)));
            nextStrike = 0f;
            result.gameObject.SetActive(false);
            walker.SetPlaying(true);
        }

        private void OnDestroy()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        internal static Vector3 Horizontal(Vector3 value) => new Vector3(value.x, 0f, value.z);

        internal static Vector3 FindGround(Vector3 point)
        {
            var terrain = Terrain.activeTerrain;
            if (terrain)
            {
                Vector3 p = point - terrain.transform.position;
                Vector3 size = terrain.terrainData.size;
                if (p.x >= 0f && p.z >= 0f && p.x <= size.x && p.z <= size.z)
                {
                    point.y = terrain.SampleHeight(point) + terrain.transform.position.y + 0.08f;
                    return point;
                }
            }
            if (Physics.Raycast(point + Vector3.up * 6f, Vector3.down, out RaycastHit hit,
                18f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                point.y = hit.point.y + 0.08f;
            return point;
        }
    }
}
