#if UNITY_EDITOR
using UnityEngine; using UnityEditor;
public static class CheckTeen {
    public static void Run() {
        var p = "Assets/Resources/Models/Anime/Teen.fbx";
        var mi = AssetImporter.GetAtPath(p) as ModelImporter;
        if (mi == null) { Debug.Log("CT no importer"); EditorApplication.Exit(1); return; }
        mi.animationType = ModelImporterAnimationType.Human; mi.SaveAndReimport();
        var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
        var a = go != null ? go.GetComponentInChildren<Animator>() : null;
        Debug.Log("CT avatar=" + (a != null && a.avatar != null ? (a.avatar.isValid ? "VALID" : "INVALID") + " human=" + a.avatar.isHuman : "NONE"));
        if (go != null) {
            var smr = go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var b = new Bounds(Vector3.zero, Vector3.one); bool init = false;
            foreach (var r in smr) { if (r.sharedMesh == null) continue; if (!init) { b = r.sharedMesh.bounds; init = true; } else b.Encapsulate(r.sharedMesh.bounds); }
            Debug.Log("CT skinned=" + smr.Length + " size=" + b.size + " mats=" + (smr.Length > 0 ? string.Join(",", System.Array.ConvertAll(smr[0].sharedMaterials, m => m != null ? m.name : "null")) : ""));
        }
        EditorApplication.Exit(0);
    }
}
#endif
