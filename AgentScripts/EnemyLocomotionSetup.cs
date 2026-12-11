using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

public static class EnemyLocomotionSetup
{
    public static string Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Requires Edit Mode.");
        const string controllerPath = "Assets/Animations/EnemyLocomotion.controller";
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null) throw new InvalidOperationException("Controller already exists.");
        string basePath = "Assets/Kevin Iglesias/Human Animations/Animations/Male/";
        string[] paths = {basePath + "Idles/HumanM@Idle01.fbx", basePath + "Movement/Walk/HumanM@Walk01_Forward.fbx", basePath + "Movement/Run/HumanM@Run01_Forward.fbx"};
        var clips = paths.Select(p => AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"))).ToArray();
        if (clips.Any(c => !c.isHumanMotion || !c.isLooping)) throw new InvalidOperationException("Requires looping Humanoid clips.");
        var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        controller.AddParameter("Gait", AnimatorControllerParameterType.Int);
        controller.AddParameter("WalkRate", AnimatorControllerParameterType.Float);
        controller.AddParameter("RunRate", AnimatorControllerParameterType.Float);
        var machine = controller.layers[0].stateMachine;
        var names = new[] {"Idle", "Walk", "Run"};
        var states = names.Select((name, i) => machine.AddState(name, new Vector3(240 + i*220, 80))).ToArray();
        for (int i = 0; i < states.Length; i++)
        {
            states[i].motion = clips[i]; states[i].writeDefaultValues = false; states[i].iKOnFeet = true;
            if (i > 0) { states[i].speedParameter = names[i] + "Rate"; states[i].speedParameterActive = true; }
            for (int j = 0; j < states.Length; j++)
            {
                if (i == j) continue;
                var transition = states[i].AddTransition(states[j]);
                transition.hasExitTime = false; transition.hasFixedDuration = true; transition.duration = .1f;
                transition.interruptionSource = TransitionInterruptionSource.Destination;
                transition.orderedInterruption = false;
                transition.AddCondition(AnimatorConditionMode.Equals, j, "Gait");
            }
        }
        machine.defaultState = states[0];
        const string prefabPath = "Assets/Prefabs/BasicRangedEnemy.prefab";
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var animators = root.GetComponentsInChildren<Animator>(true);
            if (animators.Length != 1 || !animators[0].isHuman || !animators[0].avatar.isValid) throw new InvalidOperationException("Requires exactly one valid imported Humanoid Animator.");
            var a = animators[0];
            a.runtimeAnimatorController = controller; a.applyRootMotion = false;
            a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            a.keepAnimatorStateOnDisable = true; a.writeDefaultValuesOnDisable = false;
            var bridge = root.AddComponent<EnemyLocomotionAnimation>(); bridge.animator = a;
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Kevin Iglesias/Human Animations/Models/HumanM_Model.fbx").GetComponent<Animator>();
            float scaleRatio = a.humanScale * a.transform.lossyScale.x / source.humanScale;
            float[] reference = new float[2];
            for (int i = 0; i < 2; i++)
            {
                string gait = names[i+1];
                var rm = AssetDatabase.LoadAllAssetsAtPath(basePath + "Movement/" + gait + "/RootMotion/HumanM@" + gait + "01_Forward [RM].fbx").OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"));
                reference[i] = rm.averageSpeed.magnitude * scaleRatio;
            }
            bridge.walkReferenceSpeed = reference[0]; bridge.runReferenceSpeed = reference[1];
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            AssetDatabase.SaveAssets();
            return $"Three states, 0.1s transitions, root motion OFF, one imported Animator on CharacterModel/EnemyModel. Reference speed Walk={reference[0]:F5}, Run={reference[1]:F5}";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
