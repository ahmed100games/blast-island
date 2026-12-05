using UnityEngine;
using UnityEditor;

public static class MeasureModels {
    public static void Run() {
        string[] names = { "PineTree_1", "NormalTree_1", "BirchTree_1", "DeadTree_1", "PalmTree_1", "Rock_1", "Rock_3", "Bush_Large", "Grass_Large", "Flower_1_Clump" };
        foreach (var n in names) {
            var go = Resources.Load<GameObject>("Models/Nature/" + n);
            if (go == null) { Debug.Log("MEASURE " + n + ": NULL"); continue; }
            var b = new Bounds(Vector3.zero, Vector3.one);
            bool init = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) {
                if (mf.sharedMesh == null) continue;
                if (!init) { b = mf.sharedMesh.bounds; init = true; } else b.Encapsulate(mf.sharedMesh.bounds);
            }
            var matNames = new System.Collections.Generic.List<string>();
            foreach (var r in go.GetComponentsInChildren<Renderer>()) foreach (var m in r.sharedMaterials) if (m != null) matNames.Add(m.name);
            Debug.Log("MEASURE " + n + ": size=" + b.size + " center=" + b.center + " mats=" + string.Join("|", matNames.ToArray()));
        }
        string[] chars = { "Casual_Male", "Casual_Female" };
        foreach (var n in chars) {
            var go = Resources.Load<GameObject>("Models/Characters/" + n);
            if (go == null) { Debug.Log("MEASURE " + n + ": NULL"); continue; }
            var b = new Bounds(Vector3.zero, Vector3.one);
            bool init = false;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) {
                if (r.sharedMesh == null) continue;
                if (!init) { b = r.sharedMesh.bounds; init = true; } else b.Encapsulate(r.sharedMesh.bounds);
            }
            var clipNames = new System.Collections.Generic.List<string>();
            foreach (var c in AnimationUtility.GetAnimationClips(go)) clipNames.Add(c.name);
            Debug.Log("MEASURE " + n + ": size=" + b.size + " center=" + b.center + " skinned=" + go.GetComponentsInChildren<SkinnedMeshRenderer>().Length + " clips=" + string.Join(",", clipNames.ToArray()));
        }
        EditorApplication.Exit(0);
    }
}
