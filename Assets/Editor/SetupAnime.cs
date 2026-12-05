using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.Linq;

// One-time setup for anime fighters: switch Maid + Casual donors to Humanoid rigs so the
// Quaternius clips retarget onto the Maid avatar, then bake a tiny Idle/Walk controller.
public static class SetupAnime {
    public static void Run() {
        var maidPath = "Assets/Resources/Models/Anime/Maid.fbx";
        var mi = AssetImporter.GetAtPath(maidPath) as ModelImporter;
        if (mi == null) { Debug.Log("SETUP Maid: NO IMPORTER"); EditorApplication.Exit(1); return; }
        mi.animationType = ModelImporterAnimationType.Human;
        mi.SaveAndReimport();

        // Casual rigs fail humanoid auto-mapping (LeftFoot): keep them Generic (legacy fallback path intact).
        string[] casual = { "Casual_Male", "Casual_Female", "Casual2_Male", "Casual2_Female", "Casual3_Male", "Casual3_Female", "Casual_Bald" };
        foreach (var n in casual) {
            var p = "Assets/Resources/Models/Characters/" + n + ".fbx";
            var imp = AssetImporter.GetAtPath(p) as ModelImporter;
            if (imp == null) continue;
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.SaveAndReimport();
        }

        // Donor: Quaternius Universal Animation Library (CC0) as the humanoid clip source.
        var donorPath = "Assets/Resources/Models/Donor/UAL1.fbx";
        var di = AssetImporter.GetAtPath(donorPath) as ModelImporter;
        if (di == null) { Debug.Log("SETUP Donor: NO IMPORTER at " + donorPath); EditorApplication.Exit(1); return; }
        di.animationType = ModelImporterAnimationType.Human;
        di.SaveAndReimport();
        var donor = AssetDatabase.LoadAssetAtPath<GameObject>(donorPath);
        var danim = donor != null ? donor.GetComponentInChildren<Animator>() : null;
        Debug.Log("SETUP Donor avatar=" + (danim != null && danim.avatar != null ? (danim.avatar.isValid ? "VALID" : "INVALID") : "NONE"));

        var maid = AssetDatabase.LoadAssetAtPath<GameObject>(maidPath);
        if (maid == null) { Debug.Log("SETUP Maid: LOAD FAILED"); EditorApplication.Exit(1); return; }
        var anim = maid.GetComponentInChildren<Animator>();
        Debug.Log("SETUP Maid avatar=" + (anim != null && anim.avatar != null ? (anim.avatar.isValid ? "VALID" : "INVALID") : "NONE"));
        var b = new Bounds(Vector3.zero, Vector3.one); bool init = false;
        foreach (var r in maid.GetComponentsInChildren<SkinnedMeshRenderer>()) {
            if (r.sharedMesh == null) continue;
            if (!init) { b = r.sharedMesh.bounds; init = true; } else b.Encapsulate(r.sharedMesh.bounds);
            foreach (var m in r.sharedMaterials) Debug.Log("SETUP MaidMat " + r.name + ": " + m.name + " tex=" + (m.mainTexture != null ? m.mainTexture.name : "NULL"));
        }
        Debug.Log("SETUP Maid size=" + b.size);

        var clips = AssetDatabase.LoadAllAssetsAtPath(donorPath).OfType<AnimationClip>().ToArray();
        AnimationClip idle = null, walk = null;
        foreach (var c in clips) {
            if (c.name.StartsWith("__preview__")) continue;
            Debug.Log("SETUP clip " + c.name + " human=" + c.humanMotion);
            if (c.name == "Armature|Idle_Loop") idle = c;
            else if (c.name == "Armature|Walk_Loop") walk = c;
        }
        if (idle == null || walk == null) foreach (var c in clips) {
            if (c.name.StartsWith("__preview__")) continue;
            var cn = c.name.ToLowerInvariant();
            if (idle == null && cn.Contains("idle")) idle = c;
            else if (walk == null && cn.Contains("walk")) walk = c;
        }
        if (idle == null) { Debug.Log("SETUP ERROR: no idle clip found"); EditorApplication.Exit(1); return; }
        if (walk == null) walk = idle;

        var ctrlPath = "Assets/Resources/Models/Anime/FighterAnims.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
        var sm = ctrl.layers[0].stateMachine;
        var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
        var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
        sm.defaultState = sIdle;
        var t1 = sIdle.AddTransition(sWalk); t1.hasExitTime = false; t1.duration = .25f; t1.AddCondition(AnimatorConditionMode.Greater, .8f, "Speed");
        var t2 = sWalk.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = .25f; t2.AddCondition(AnimatorConditionMode.Less, .8f, "Speed");
        AssetDatabase.SaveAssets();
        Debug.Log("SETUP DONE controller at " + ctrlPath);
        EditorApplication.Exit(0);
    }
}
