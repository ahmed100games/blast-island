#if UNITY_EDITOR
using UnityEngine; using UnityEditor; using UnityEditor.Animations;
public static class CheckCtrl {
    public static void Run() {
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Resources/Models/Anime/FighterAnims.controller");
        Debug.Log("CK ctrl=" + (ctrl != null) + " layers=" + (ctrl != null ? ctrl.layers.Length : -1));
        if (ctrl != null) {
            foreach (var st in ctrl.layers[0].stateMachine.states) {
                var m = st.state.motion as AnimationClip;
                Debug.Log("CK state " + st.state.name + " motion=" + (m != null ? m.name + " len=" + m.length.ToString("F2") + " human=" + m.humanMotion + " curves=" + AnimationUtility.GetCurveBindings(m).Length : "NULL"));
            }
            foreach (var p in ctrl.parameters) Debug.Log("CK param " + p.name + " " + p.type);
        }
        var go = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Models/Characters/Casual_Male.fbx");
        var a = go != null ? go.GetComponentInChildren<Animator>() : null;
        Debug.Log("CK model animator=" + (a != null ? a.gameObject.name : "NONE") + " avatar=" + (a != null && a.avatar != null ? (a.avatar.isValid ? "VALID" : "INVALID") + " human=" + a.avatar.isHuman : "NONE"));
        if (go != null) {
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Debug.Log("CK skinned=" + smr.Length + " rootBone=" + (smr.Length > 0 && smr[0].rootBone != null ? smr[0].rootBone.name : "null"));
        }
        EditorApplication.Exit(0);
    }
}
#endif
