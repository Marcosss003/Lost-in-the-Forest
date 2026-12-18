using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace Magasa.Forest
{
    internal static class ForestCharacterArt
    {
        private const string ResourcePath = "ForestCharacters/";

        internal static bool AddHelmet(Transform knight, Material armor, Color tint)
        {
            var template = Resources.Load<GameObject>(ResourcePath + "Helmet");
            if (!template) return false;
            var helmet = Object.Instantiate(template, knight, false);
            helmet.name = "Yelmo de Quaternius";
            // El FBX tiene un origen distinto al de la armadura original.
            if (!FitAt(helmet.transform, knight, .38f, new Vector3(0f, 1.49f, .018f)))
            {
                helmet.SetActive(false);
                return false;
            }
            var paint = new MaterialPropertyBlock();
            paint.SetColor("_BaseColor", tint);
            paint.SetColor("_Color", tint);
            foreach (Renderer part in helmet.GetComponentsInChildren<Renderer>())
            {
                if (armor) part.sharedMaterial = armor;
                part.SetPropertyBlock(paint);
            }
            return true;
        }

        internal static ForestGoblinMotion AddGoblin(Transform costume, bool scout)
        {
            var template = Resources.Load<GameObject>(ResourcePath + "Goblin");
            if (!template) return null;
            var goblin = Object.Instantiate(template, costume, false);
            goblin.name = "Goblin de Quaternius";
            var motion = goblin.AddComponent<ForestGoblinMotion>();
            if (!FitAt(goblin.transform, costume, scout ? 1.43f : 1.65f,
                    Vector3.down) || !motion.ReadClips())
            {
                goblin.SetActive(false);
                return null;
            }

            // Ambos usan la misma malla; el guardián tiene una silueta más robusta.
            if (!scout)
            {
                Vector3 scale = goblin.transform.localScale;
                goblin.transform.localScale = new Vector3(scale.x * 1.17f, scale.y, scale.z * 1.08f);
            }
            foreach (Renderer part in costume.GetComponentsInChildren<Renderer>())
                if (!part.transform.IsChildOf(goblin.transform)) part.enabled = false;

            return motion;
        }

        private static bool FitAt(Transform model, Transform parent, float height, Vector3 feet)
        {
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return false;
            Vector3 min = Vector3.one * float.PositiveInfinity;
            Vector3 max = Vector3.one * float.NegativeInfinity;
            foreach (Renderer renderer in renderers)
            {
                Bounds bounds = renderer.localBounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 p = bounds.center + Vector3.Scale(bounds.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1,
                            (corner & 4) == 0 ? -1 : 1));
                    p = parent.InverseTransformPoint(renderer.transform.TransformPoint(p));
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }

            float span = max.y - min.y;
            if (span < .0001f || float.IsNaN(span) || float.IsInfinity(span)) return false;
            float factor = height / span;
            Vector3 anchor = new Vector3((min.x + max.x) * .5f, min.y, (min.z + max.z) * .5f);
            model.localScale *= factor;
            model.localPosition += feet - anchor * factor;
            return true;
        }
    }

    internal sealed class ForestGoblinMotion : MonoBehaviour
    {
        private enum Pose { Idle, Walk, Run, Attack, Stagger, Death }

        private readonly AnimationClip[] clips = new AnimationClip[6];
        private readonly AnimationClipPlayable[] tracks = new AnimationClipPlayable[6];
        private Animator animator;
        private PlayableGraph graph;
        private AnimationMixerPlayable mixer;
        private int currentPose = -1;

        internal bool ReadClips()
        {
            animator = GetComponentInChildren<Animator>();
            if (!animator) return false;
            foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>("ForestCharacters/Goblin"))
            {
                if (clip.legacy) continue;
                string name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                switch (name)
                {
                    case "Idle": clips[(int)Pose.Idle] = clip; break;
                    case "Walk": clips[(int)Pose.Walk] = clip; break;
                    case "Run": clips[(int)Pose.Run] = clip; break;
                    case "Attack": clips[(int)Pose.Attack] = clip; break;
                    case "HitRecieve": clips[(int)Pose.Stagger] = clip; break;
                    case "Death": clips[(int)Pose.Death] = clip; break;
                }
            }
            return clips[(int)Pose.Idle] && clips[(int)Pose.Walk] &&
                   clips[(int)Pose.Run] && clips[(int)Pose.Attack];
        }

        private void CreateGraph()
        {
            animator.applyRootMotion = false;
            graph = PlayableGraph.Create("Movimiento del goblin");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                if (!clips[i]) continue;
                tracks[i] = AnimationClipPlayable.Create(graph, clips[i]);
                graph.Connect(tracks[i], 0, mixer, i);
            }
            AnimationPlayableOutput output = AnimationPlayableOutput.Create(graph, "Goblin", animator);
            output.SetSourcePlayable(mixer);
            graph.Play();
        }

        internal void Step(float speed, bool attacking, float swingProgress, float stagger, float dt)
        {
            if (!graph.IsValid()) CreateGraph();
            Pose pose = stagger > 0f && clips[(int)Pose.Stagger] ? Pose.Stagger : attacking ? Pose.Attack :
                speed > 3.1f ? Pose.Run : speed > .32f ? Pose.Walk : Pose.Idle;
            int next = (int)pose;
            if (next != currentPose)
            {
                tracks[next].SetTime(0f);
                currentPose = next;
            }

            // Ajusta la zancada al movimiento. El ataque, en cambio, sigue el tiempo del golpe.
            if (pose == Pose.Attack || pose == Pose.Stagger)
            {
                tracks[next].SetSpeed(0);
                tracks[next].SetTime((pose == Pose.Attack ? swingProgress : 1f - stagger) * clips[next].length);
            }
            else
            {
                float rate = pose == Pose.Idle ? 1f : Mathf.Clamp(speed / (pose == Pose.Run ? 4.7f : 2.4f), .65f, 1.42f);
                tracks[next].SetSpeed(rate);
                double time = tracks[next].GetTime();
                if (time >= clips[next].length) tracks[next].SetTime(time % clips[next].length);
            }

            for (int i = 0; i < clips.Length; i++)
                if (clips[i]) mixer.SetInputWeight(i, Mathf.MoveTowards(mixer.GetInputWeight(i),
                    i == next ? 1f : 0f, dt * 12f));
            graph.Evaluate(dt);
        }

        internal bool PlayFall(float progress)
        {
            int death = (int)Pose.Death;
            AnimationClip clip = clips[death];
            if (!clip) return false;
            if (!graph.IsValid()) CreateGraph();
            currentPose = death;
            for (int i = 0; i < clips.Length; i++)
                if (clips[i]) mixer.SetInputWeight(i, i == death ? 1f : 0f);
            tracks[death].SetSpeed(0);
            tracks[death].SetTime(progress * Mathf.Max(0f, clip.length - 1f / 60f));
            graph.Evaluate(0f);
            return true;
        }

        private void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}
