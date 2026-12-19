
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Magasa.Forest;

internal static class ForestCharacterAssets
{
    private const string Prefabs = "Assets/Prefabs/Personajes";
    private const string Animations = "Assets/Animaciones/Personajes";
    private const string ResourcesFolder = "Assets/Resources/ForestCharacters";
    private const BindingFlags Methods = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly string[] Names = { "Caballero", "GoblinExplorador", "GoblinGuardian" };
    private static readonly string[] Joints = { "Cadera I", "Cadera D", "Hombro I", "Hombro D", "Manto" };
    private static readonly string[] Channels =
    {
        "m_LocalPosition.x", "m_LocalPosition.y", "m_LocalPosition.z",
        "m_LocalRotation.x", "m_LocalRotation.y", "m_LocalRotation.z", "m_LocalRotation.w"
    };

    private enum Pose { Idle, Walk, Run, Attack, Hurt, Death, Jump, Turn, Dodge, Backstep, Shield, ShieldHit }

    [MenuItem("Herramientas/Lost in the Forest/Regenerar clips de personajes")]
    public static void Generate()
    {
        EnsureAssetFolder(Prefabs);
        EnsureAssetFolder(Animations);
        var characters = new GameObject[Names.Length];

        for (int i = 0; i < Names.Length; i++)
        {
            string name = Names[i];
            string path = $"{Prefabs}/{name}.prefab";
            string clipsFolder = $"{Animations}/{name}";
            EnsureAssetFolder(clipsFolder);
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
            {
                string error = AssetDatabase.MoveAsset($"{ResourcesFolder}/{name}.prefab", path);
                if (error.Length > 0) throw new InvalidOperationException(error);
            }
            bool knight = i == 0;
            GameObject rigAsset = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var behavior = FindPoseDriver(rigAsset);
                Invoke(behavior, "Bind", knight);
                foreach (string joint in Joints.Take(4))
                {
                    Transform bone = behavior.transform.Find(joint);
                    if (!bone || bone.childCount == 0)
                        throw new InvalidOperationException($"{name}: no se pudo preparar {joint}.");
                }
                var clips = CreateClips(rigAsset, clipsFolder, knight, i == 2);
                var controller = CreateAnimatorController(clipsFolder, name, clips);
                var animator = rigAsset.GetComponent<Animator>();
                if (!animator) animator = rigAsset.AddComponent<Animator>();
                animator.enabled = true;
                animator.applyRootMotion = false;
                animator.runtimeAnimatorController = controller;
                PrefabUtility.SaveAsPrefabAsset(rigAsset, path, out bool ok);
                if (!ok) throw new InvalidOperationException("No se pudo guardar " + name);
            }
            finally { PrefabUtility.UnloadPrefabContents(rigAsset); }
            characters[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        string catalogPath = $"{ResourcesFolder}/Catalogo.asset";
        var catalog = AssetDatabase.LoadAssetAtPath<ForestCharacterCatalog>(catalogPath);
        if (!catalog)
        {
            catalog = ScriptableObject.CreateInstance<ForestCharacterCatalog>();
            AssetDatabase.CreateAsset(catalog, catalogPath);
        }
        catalog.caballero = characters[0];
        catalog.explorador = characters[1];
        catalog.guardian = characters[2];
        EditorUtility.SetDirty(catalog);
        AssetDatabase.SaveAssets();
        Debug.Log("Lost in the Forest: actualizados 3 prefabs, 24 clips y 3 controladores.");
    }

    private static List<AnimationClip> CreateClips(GameObject prefab, string folder, bool knight, bool heavy)
    {
        var specs = new List<(Pose pose, string name, float seconds, bool loop)>
        {
            (Pose.Idle, "Reposo", 1.8f, true),
            (Pose.Walk, "Caminar", Period(knight ? 3.2f : 2.4f), true),
            (Pose.Run, "Correr", Period(knight ? 6.1f : 4.5f), true),
            (Pose.Attack, "Ataque", knight ? .58f : .52f, false),
            (Pose.Hurt, "Recibir golpe", .29f, false),
            (Pose.Death, "Muerte", knight ? 1.28f : (heavy ? 1.17f : .91f), false)
        };
        if (knight)
        {
            specs.Add((Pose.Jump, "Salto", .65f, false));
            specs.Add((Pose.Turn, "Media vuelta", .42f, false));
            specs.Add((Pose.Dodge, "Esquiva lateral", .32f, false));
            specs.Add((Pose.Backstep, "Esquiva atrás", .32f, false));
            specs.Add((Pose.Shield, "Guardia de escudo", .23f, false));
            specs.Add((Pose.ShieldHit, "Bloqueo de escudo", .36f, false));
        }

        var clips = new List<AnimationClip>();
        foreach (var spec in specs)
        {
            // Una copia por clip: no arrastrar la inercia o la posición de la animación anterior.
            var clone = UnityEngine.Object.Instantiate(prefab);
            try { clips.Add(Bake(clone, folder, spec, knight, heavy)); }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }
        return clips;
    }

    private static AnimationClip Bake(GameObject clone, string folder,
        (Pose pose, string name, float seconds, bool loop) spec, bool knight, bool heavy)
    {
        var actor = FindPoseDriver(clone);
        Invoke(actor, "Bind", knight);
        Transform rig = actor.transform;
        var tracked = new List<Transform> { rig };
        foreach (string bone in Joints)
        {
            Transform child = rig.Find(bone);
            if (child) tracked.Add(child);
        }

        const int frameRate = 30;
        int frames = Mathf.CeilToInt(spec.seconds * frameRate);
        float dt = spec.seconds / frames;
        float speed = spec.pose == Pose.Walk ? (knight ? 3.2f : 2.4f) :
            spec.pose == Pose.Run ? (knight ? 6.1f : 4.5f) : 0f;
        for (int i = 0; i < 32; i++) Invoke(actor, "StepPose", speed, 1f / frameRate);
        if (spec.pose == Pose.Attack) Invoke(actor, "Swing");
        if (spec.pose == Pose.Hurt) Invoke(actor, "Recoil");
        if (spec.pose == Pose.Death) Invoke(actor, "Fall", heavy);
        var curves = new AnimationCurve[tracked.Count, Channels.Length];
        var first = new (Vector3 position, Quaternion rotation)[tracked.Count];
        for (int i = 0; i < tracked.Count; i++)
        for (int j = 0; j < Channels.Length; j++) curves[i, j] = new AnimationCurve();

        for (int frame = 0; frame <= frames; frame++)
        {
            float t = (float)frame / frames;
            if (spec.pose == Pose.Death)
            {
                if (frame > 0) Invoke(actor, "StepFall", dt);
            }
            else
            {
                if (spec.pose == Pose.Jump)
                {
                    SetField(actor, "airborne", t > .04f && t < .92f);
                    SetField(actor, "airVertical", Mathf.Lerp(5.9f, -5.9f, t));
                }
                float turn = spec.pose == Pose.Turn ? Mathf.SmoothStep(0f, 180f, t / .53f) : 0f;
                if (spec.pose == Pose.Turn) Invoke(actor, "ReadTurn", turn, dt);
                if (frame > 0) Invoke(actor, "StepPose", speed, dt);
                if (spec.pose == Pose.Turn) rig.localRotation = Quaternion.Euler(0f, turn, 0f) * rig.localRotation;
                if (spec.pose == Pose.Idle) rig.localPosition += Vector3.up * (.01f * Mathf.Sin(Mathf.PI * 2f * t));
                if (spec.pose == Pose.Jump) rig.localPosition += Vector3.up * (2.65f * t * (1f - t));
                if (spec.pose == Pose.Dodge) Invoke(actor, "PoseDodge", t, 1f, 0f);
                if (spec.pose == Pose.Backstep) Invoke(actor, "PoseDodge", t, 0f, -1f);
                if (spec.pose == Pose.Shield) Invoke(actor, "PoseShield", Mathf.Clamp01(t * 1.5f), 0f);
                if (spec.pose == Pose.ShieldHit) Invoke(actor, "PoseShield", 1f, Mathf.Max(0f, .22f - dt * frame));
            }

            for (int i = 0; i < tracked.Count; i++)
            {
                Vector3 p = tracked[i].localPosition;
                Quaternion q = tracked[i].localRotation;
                if (frame == 0) first[i] = (p, q);
                if (spec.loop && frame == frames) (p, q) = first[i];
                float[] values = { p.x, p.y, p.z, q.x, q.y, q.z, q.w };
                for (int c = 0; c < values.Length; c++) curves[i, c].AddKey(frame * dt, values[c]);
            }
        }

        string asset = $"{folder}/{spec.name}.anim";
        AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(asset);
        if (!clip)
        {
            clip = new AnimationClip { name = spec.name };
            AssetDatabase.CreateAsset(clip, asset);
        }
        clip.ClearCurves();
        clip.frameRate = frameRate;
        for (int i = 0; i < tracked.Count; i++)
        {
            string bonePath = AnimationUtility.CalculateTransformPath(tracked[i], clone.transform);
            for (int c = 0; c < Channels.Length; c++)
            {
                var curve = curves[i, c];
                for (int k = 0; k < curve.length; k++)
                {
                    AnimationUtility.SetKeyLeftTangentMode(curve, k, AnimationUtility.TangentMode.Linear);
                    AnimationUtility.SetKeyRightTangentMode(curve, k, AnimationUtility.TangentMode.Linear);
                }
                clip.SetCurve(bonePath, typeof(Transform), Channels[c], curve);
            }
        }
        clip.EnsureQuaternionContinuity();
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = spec.loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        EditorUtility.SetDirty(clip);
        return clip;
    }

    private static AnimatorController CreateAnimatorController(string folder, string name, List<AnimationClip> clips)
    {
        string path = $"{folder}/{name}.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        var machine = controller.layers[0].stateMachine;
        foreach (var transition in machine.anyStateTransitions) machine.RemoveAnyStateTransition(transition);
        foreach (var state in machine.states) machine.RemoveState(state.state);
        controller.parameters = Array.Empty<AnimatorControllerParameter>();
        for (int i = 0; i < clips.Count; i++)
        {
            var clip = clips[i];
            var state = machine.AddState(clip.name, new Vector3(245f + 222f * (i / 6), 53f + (i % 6) * 55f));
            state.motion = clip;
            if (i == 0) machine.defaultState = state;
            controller.AddParameter(clip.name, AnimatorControllerParameterType.Trigger);
            var entry = machine.AddAnyStateTransition(state);
            entry.hasExitTime = false;
            entry.canTransitionToSelf = false;
            entry.duration = .08f;
            entry.AddCondition(AnimatorConditionMode.If, 0f, clip.name);

            if (i <= 2 || clip.name == "Muerte" || clip.name == "Guardia de escudo") continue;
            var exit = state.AddTransition(machine.defaultState);
            exit.hasExitTime = true;
            exit.exitTime = .99f;
            exit.duration = .09f;
        }
        EditorUtility.SetDirty(controller);
        return controller;
    }

    private static float Period(float speed) => 1f / Mathf.Lerp(.95f, 2.22f, Mathf.InverseLerp(.2f, 6.1f, speed));

    private static MonoBehaviour FindPoseDriver(GameObject actor) =>
        actor.GetComponentsInChildren<MonoBehaviour>(true).Single(b => b && b.GetType().Name == "ForestWalkCycle");

    private static void Invoke(MonoBehaviour actor, string name, params object[] values) =>
        actor.GetType().GetMethod(name, Methods).Invoke(actor, values);
    private static void SetField(MonoBehaviour actor, string name, object value) =>
        actor.GetType().GetField(name, Methods).SetValue(actor, value);

    private static void EnsureAssetFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int split = path.LastIndexOf('/');
        string parent = path.Substring(0, split);
        EnsureAssetFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
    }
}

