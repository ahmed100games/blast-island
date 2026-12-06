// Blast Island - build the animated-fighter controller from the four retargeted clips.
// CLI: Unity -batchmode -quit -projectPath . -executeMethod SetupFighter.Run -logFile /tmp/setup-fighter.log
// The 68 MB Quaternius library cannot be imported in this project (the editor box has 2 GB and the import is
// killed), so the four clips were extracted as standalone humanoid .anim assets in a donor project and copied
// in at Assets/Resources/Models/Anime/Clips. The Casual rigs import as Humanoid with a valid avatar here, so
// the clips retarget onto them at runtime.
#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Linq;

public static class SetupFighter {
    const string ClipDir = "Assets/Resources/Models/Anime/Clips";
    const string CtrlPath = "Assets/Resources/Models/Anime/FighterAnims.controller";
    static readonly string[] Casual = { "Casual_Male", "Casual_Female", "Casual2_Male", "Casual2_Female", "Casual3_Male", "Casual3_Female", "Casual_Bald" };

    public static void Run() {
        foreach (var n in Casual) {
            var p = "Assets/Resources/Models/Characters/" + n + ".fbx";
            var imp = AssetImporter.GetAtPath(p) as ModelImporter;
            if (imp == null) { Debug.Log("SF " + n + " no importer"); continue; }
            imp.animationType = ModelImporterAnimationType.Human;
            imp.SaveAndReimport();
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
            var a = go != null ? go.GetComponentInChildren<Animator>() : null;
            Debug.Log("SF RIG " + n + " avatar=" + (a != null && a.avatar != null ? (a.avatar.isValid ? "VALID" : "INVALID") : "NONE"));
        }

        var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + "/Idle_Loop.anim");
        var walk = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + "/Walk_Loop.anim");
        var sprint = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + "/Sprint_Loop.anim");
        var thrw = AssetDatabase.LoadAssetAtPath<AnimationClip>(ClipDir + "/Punch_Cross.anim");
        Debug.Log("SF CLIPS idle=" + (idle != null ? idle.length.ToString("F2") : "NULL") + " walk=" + (walk != null ? walk.length.ToString("F2") : "NULL")
            + " sprint=" + (sprint != null ? sprint.length.ToString("F2") : "NULL") + " throw=" + (thrw != null ? thrw.length.ToString("F2") : "NULL"));
        if (idle == null || walk == null) { Debug.Log("SF FATAL clips missing"); EditorApplication.Exit(1); return; }
        if (sprint == null) sprint = walk;
        if (thrw == null) thrw = idle;

        AssetDatabase.DeleteAsset(CtrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(CtrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        ctrl.AddParameter("Throw", AnimatorControllerParameterType.Trigger);
        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
        var sSprint = sm.AddState("Sprint"); sSprint.motion = sprint;
        var sThrow = sm.AddState("Throw"); sThrow.motion = thrw;
        sm.defaultState = sIdle;
        var iw = sIdle.AddTransition(sWalk); iw.hasExitTime = false; iw.duration = .2f; iw.AddCondition(AnimatorConditionMode.Greater, .7f, "Speed");
        var wi = sWalk.AddTransition(sIdle); wi.hasExitTime = false; wi.duration = .2f; wi.AddCondition(AnimatorConditionMode.Less, .7f, "Speed");
        var ws = sWalk.AddTransition(sSprint); ws.hasExitTime = false; ws.duration = .2f; ws.AddCondition(AnimatorConditionMode.Greater, 4.6f, "Speed");
        var sw = sSprint.AddTransition(sWalk); sw.hasExitTime = false; sw.duration = .2f; sw.AddCondition(AnimatorConditionMode.Less, 4.6f, "Speed");
        var si = sSprint.AddTransition(sIdle); si.hasExitTime = false; si.duration = .2f; si.AddCondition(AnimatorConditionMode.Less, .7f, "Speed");
        foreach (var from in new[] { sIdle, sWalk, sSprint }) {
            var t = from.AddTransition(sThrow); t.hasExitTime = false; t.duration = .08f; t.AddCondition(AnimatorConditionMode.If, 0, "Throw");
        }
        var thIdle = sThrow.AddTransition(sIdle); thIdle.hasExitTime = true; thIdle.exitTime = .85f; thIdle.duration = .15f;
        AssetDatabase.SaveAssets();
        Debug.Log("SF DONE controller=" + CtrlPath);
        EditorApplication.Exit(0);
    }
}
#endif
