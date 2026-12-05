using UnityEditor;
using UnityEngine;
namespace BlastIsland {
    public static class DumpMats {
        public static void Dump() {
            foreach (var n in new[] { "Casual_Male", "Casual_Female", "Casual_Bald" }) {
                var go = Resources.Load<GameObject>("Models/Characters/" + n);
                if (go == null) { Debug.Log("DUMP " + n + " NULL"); continue; }
                foreach (var r in go.GetComponentsInChildren<Renderer>(true)) {
                    var names = new System.Collections.Generic.List<string>();
                    foreach (var m in r.sharedMaterials) names.Add(m != null ? m.name : "<null>");
                    Debug.Log("DUMP " + n + " | renderer=" + r.name + " | mats=[" + string.Join(",", names) + "]");
                }
            }
        }
    }
}
