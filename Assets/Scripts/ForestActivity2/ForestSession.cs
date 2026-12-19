using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Magasa.Forest
{
    // Los marcadores de la escena original siguen siendo el punto de partida.
    internal static class ForestEntry
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register()
        {
            SceneManager.sceneLoaded -= Enter;
            SceneManager.sceneLoaded += Enter;
        }

        // En el Editor, Play puede empezar con la escena ya cargada.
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

    [DefaultExecutionOrder(-100)]
    public sealed class ForestSession : MonoBehaviour
    {
        private enum State { Playing, Fallen, Recovering, Won }
        private const int GoblinCount = 12;
        internal const int MaxHealth = 3;
        private const float HitGraceSeconds = .8f;
        private const float DefeatMessageDelay = 1.4f;
        private const float TempleRadius = 2.8f;
        private const float TempleHeightTolerance = 2f;
        private const float ActiveGoblinRadius = 55f;
        private const float SwordCooldown = .65f;
        private const float SwordContactDelay = .235f;
        private const float OutOfBoundsDepth = 25f;
        private const float OutOfBoundsResetDelay = 1.15f;
        private const float PatrolSeparation = 16f;
        private const string VolumePreference = "Forest.MasterVolume";
        private const string AmbiencePath = "ForestAudio/soundreality-nature-forest-sound-537925";
        private State state;
        private ForestWalker walker;
        private readonly ForestSentinel[] goblins = new ForestSentinel[GoblinCount];
        private readonly Vector3[] patrolHomes = new Vector3[GoblinCount];
        private float nextSwingAllowedAt, swordContactAt;
        private ForestWalkCycle playerPose;
        private Transform result;
        private TextMesh resultText;
        private Vector3 templeGoal;
        private Vector3 start;
        private Vector3 enemyOrigin;
        private float resetAt;
        private float nextDamageAt;
        private float defeatMessageAt;
        private float timeBeforePause = 1f;
        private float fallResetThreshold;
        internal int RemainingHealth { get; private set; } = MaxHealth;
        internal bool HasWon => state == State.Won;
        internal bool ShowDefeat => state == State.Fallen && Time.time >= defeatMessageAt;
        internal bool IsPaused { get; private set; }
        internal bool IsAtTitle { get; private set; }
        internal float Volume { get; private set; }

        internal void BeginJourney()
        {
            if (!IsAtTitle) return;
            IsAtTitle = false;
            TogglePause();
        }

        internal void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            AudioListener.volume = Volume;
            if (Application.isPlaying) PlayerPrefs.SetFloat(VolumePreference, Volume);
        }

        private void PrepareSound()
        {
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePreference, .65f));
            AudioListener.volume = Volume;
            AudioClip clip = Resources.Load<AudioClip>(AmbiencePath);
            if (!clip) return;
            var ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = clip;
            ambience.loop = true;
            ambience.spatialBlend = 0f;
            ambience.playOnAwake = false;
            ambience.volume = .45f;
            // El bosque sigue sonando en pausa para poder oír el ajuste de volumen.
            if (Application.isPlaying) ambience.Play();
        }

        private void OnApplicationQuit() => PlayerPrefs.Save();

        internal void TogglePause()
        {
            if (IsPaused)
            {
                LeavePause();
                walker.SetPlaying(true);
                return;
            }
            if (state != State.Playing) return;
            timeBeforePause = Time.timeScale;
            IsPaused = true;
            Time.timeScale = 0f;
            walker.SetPlaying(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void LeavePause()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = timeBeforePause;
            if (Application.isPlaying) PlayerPrefs.Save();
        }

        internal void Configure(Transform startMarker, Transform exitMarker, Transform enemyMarker, Camera view)
        {
            const string characters = "ForestCharacters/";
            var catalog = Resources.Load<ForestCharacterCatalog>(characters + "Catalogo");
            var knightPrefab = catalog ? catalog.caballero : Resources.Load<GameObject>(characters + "Caballero");
            var scoutPrefab = catalog ? catalog.explorador : Resources.Load<GameObject>(characters + "GoblinExplorador");
            var guardianPrefab = catalog ? catalog.guardian : Resources.Load<GameObject>(characters + "GoblinGuardian");
            if (!knightPrefab || !scoutPrefab || !guardianPrefab)
            {
                Debug.LogError("Lost in the Forest: faltan los prefabs de personajes.");
                return;
            }

            Vector3 templeEntrance = ForestScenery.Prepare(exitMarker.position);
            templeGoal = FindGround(templeEntrance);
            HideSpawnMarker(startMarker);
            HideSpawnMarker(enemyMarker);
            HideSpawnMarker(exitMarker);
            start = FindGround(startMarker.position);
            enemyOrigin = FindGround(enemyMarker.position);
            fallResetThreshold = Mathf.Min(start.y, templeGoal.y, enemyOrigin.y) - OutOfBoundsDepth;

            var player = Instantiate(knightPrefab, transform);
            player.name = knightPrefab.name;
            playerPose = player.GetComponentInChildren<ForestWalkCycle>();
            playerPose.Bind(true);
            walker = player.GetComponent<ForestWalker>();
            walker.Configure(player.GetComponent<CharacterController>(), view.transform);

            for (int i = 0; i < goblins.Length; i++)
            {
                bool scout = i % 2 == 0;
                patrolHomes[i] = FindPatrolHome(i);
                var actor = Instantiate(scout ? scoutPrefab : guardianPrefab, transform);
                actor.name = (scout ? "Goblin explorador" : "Goblin guardián") + $" {i + 1}";
                goblins[i] = actor.GetComponent<ForestSentinel>();
                goblins[i].Configure();
            }

            PrepareSound();
            gameObject.AddComponent<ForestControls>().Configure(this, player.transform, start);

            result = new GameObject("Final del recorrido").transform;
            result.SetParent(transform, false);
            resultText = MakeText(result.gameObject, "", 0.021f);
            result.gameObject.SetActive(false);
            ResetRun();
            TogglePause();
            IsAtTitle = true;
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
            if (!walker || !goblins[GoblinCount - 1]) return;
            if (IsAtTitle) return;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                TogglePause();
                return;
            }
            if (IsPaused) return;
            if (keys != null && keys.rKey.wasPressedThisFrame)
            {
                ResetRun();
                return;
            }

            if (state == State.Fallen) return;
            if (state == State.Recovering)
            {
                if (Time.time >= resetAt) ResetRun();
                return;
            }
            if (state == State.Won) return;
            if (walker.transform.position.y < fallResetThreshold)
            {
                state = State.Recovering;
                walker.SetPlaying(false);
                ShowResult("Fuera del sendero");
                resetAt = Time.time + OutOfBoundsResetDelay;
                return;
            }

            Vector3 fromExit = walker.transform.position - templeGoal;
            // La victoria se activa delante de la fachada, no en el antiguo marcador.
            if (Horizontal(fromExit).sqrMagnitude <= TempleRadius * TempleRadius && Mathf.Abs(fromExit.y) <= TempleHeightTolerance)
            {
                Win();
                return;
            }
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                swordContactAt = 0f;
                walker.SetGuard(false);
                return;
            }
            bool dodging = walker.ReadCombatMovement(keys);
            Mouse mouse = Mouse.current;
            walker.SetGuard(mouse != null && mouse.rightButton.isPressed);
            if (dodging || walker.Defending)
            {
                swordContactAt = 0f;
                if (playerPose) playerPose.CancelSwing();
            }
            UpdateSword(keys, Time.time);
            UpdateGoblins();
        }

        private void UpdateSword(Keyboard keys, float now)
        {
            if (swordContactAt > 0f && now >= swordContactAt)
            {
                swordContactAt = 0f;
                ResolveStrike();
            }
            if (!walker.Dodging && !walker.Defending && keys != null && keys.fKey.wasPressedThisFrame &&
                now >= nextSwingAllowedAt)
            {
                nextSwingAllowedAt = now + SwordCooldown;
                // El impacto coincide con el arco de la espada, no con la pulsación.
                swordContactAt = now + SwordContactDelay;
                if (playerPose) playerPose.Swing();
            }
        }

        private void UpdateGoblins()
        {
            foreach (ForestSentinel goblin in goblins)
            {
                if ((goblin.transform.position - walker.transform.position).sqrMagnitude > ActiveGoblinRadius * ActiveGoblinRadius) continue;
                if (!goblin.Tick(walker, Time.deltaTime)) continue;
                if (walker.Blocks(goblin.transform.position))
                {
                    if (playerPose) playerPose.ShieldImpact();
                }
                else TakeDamage(Time.time);
                if (state == State.Fallen) break;
            }
        }

        private void ResolveStrike()
        {
            ForestSentinel closest = null;
            float closestDistance = 2.6f;
            foreach (ForestSentinel goblin in goblins)
            {
                if (!goblin.CanBeHit(walker, out float distance) || distance >= closestDistance) continue;
                closestDistance = distance;
                closest = goblin;
            }
            if (closest) closest.TakeHit();
        }

        private void TakeDamage(float now)
        {
            if (state != State.Playing || now < nextDamageAt || walker.Evading) return;

            RemainingHealth--;
            // Varios goblins pueden atacar a la vez, pero no quitan toda la vida en un instante.
            nextDamageAt = now + HitGraceSeconds;
            swordContactAt = 0f;
            if (RemainingHealth > 0)
            {
                if (playerPose) playerPose.Recoil();
                return;
            }

            state = State.Fallen;
            walker.SetPlaying(false);
            if (playerPose) playerPose.Fall(true);
            defeatMessageAt = now + DefeatMessageDelay;
        }

        private void Win()
        {
            state = State.Won;
            walker.SetPlaying(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ShowResult(string message)
        {
            Transform view = walker.View;
            // El aviso aparece delante de la cámara sin cargar otra escena.
            result.position = view.position + view.forward * 1.45f;
            result.rotation = view.rotation;
            resultText.text = message;
            result.gameObject.SetActive(true);
        }

        internal void ResetRun()
        {
            LeavePause();
            state = State.Playing;
            RemainingHealth = MaxHealth;
            nextDamageAt = defeatMessageAt = 0f;
            walker.Place(start, Horizontal(templeGoal - start));
            for (int i = 0; i < goblins.Length; i++) goblins[i].ResetAt(patrolHomes[i]);
            nextSwingAllowedAt = swordContactAt = 0f;
            if (playerPose) playerPose.ResetPose();
            result.gameObject.SetActive(false);
            walker.SetPlaying(true);
        }

        private Vector3 FindPatrolHome(int index)
        {
            // Reparte los encuentros para no bloquear el acceso al templo.
            float progress = (index + 1f) / (goblins.Length + 1f);
            Vector3 center = Vector3.Lerp(start, templeGoal, progress);
            var terrain = Terrain.activeTerrain;
            Vector3 heading = Horizontal(templeGoal - start).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, heading);
            float preferred = index % 2 == 0 ? 1f : -1f;
            Vector3 road = center;
            if (terrain)
            {
                var data = terrain.terrainData;
                int dirt = System.Array.FindIndex(data.terrainLayers,
                    layer => layer && layer.name.IndexOf("Dirt", System.StringComparison.OrdinalIgnoreCase) >= 0);
                if (dirt >= 0)
                {
                    Vector3 origin = terrain.transform.position;
                    Vector3 dimensions = data.size;
                    float best = float.NegativeInfinity;
                    for (int longitudinal = -8; longitudinal <= 8; longitudinal += 4)
                    for (int lateral = -60; lateral <= 60; lateral += 2)
                    {
                        Vector3 trial = center + heading * longitudinal + side * lateral;
                        Vector3 local = trial - origin;
                        if (local.x < 0f || local.z < 0f || local.x >= dimensions.x || local.z >= dimensions.z) continue;
                        int x = Mathf.Clamp(Mathf.RoundToInt(local.x / dimensions.x * (data.alphamapWidth - 1)), 0, data.alphamapWidth - 1);
                        int z = Mathf.Clamp(Mathf.RoundToInt(local.z / dimensions.z * (data.alphamapHeight - 1)), 0, data.alphamapHeight - 1);
                        float weight = data.GetAlphamaps(x, z, 1, 1)[0, 0, dirt];
                        float score = weight - .0025f * Mathf.Abs(lateral) - .009f * Mathf.Abs(longitudinal);
                        if (score <= best) continue;
                        best = score;
                        road = trial;
                    }
                }
            }

            // Deja libre el camino y evita que dos patrullas arranquen juntas.
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float offset = preferred * (4.5f + attempt * 1.15f) * (attempt % 2 == 0 ? 1f : -1f);
                Vector3 p = FindGround(road + side * offset);
                bool nearAnotherPatrol = false;
                for (int i = 0; i < index; i++)
                {
                    if (Horizontal(p - patrolHomes[i]).sqrMagnitude >= PatrolSeparation * PatrolSeparation) continue;
                    nearAnotherPatrol = true;
                    break;
                }
                if (!nearAnotherPatrol && !Physics.CheckCapsule(p + Vector3.up * .39f,
                    p + Vector3.up * 1.35f, .29f, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) return p;
            }
            return FindGround(road);
        }

        private void OnDestroy()
        {
            LeavePause();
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
