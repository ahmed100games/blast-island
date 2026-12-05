using UnityEngine;
using UnityEditor;

public static class InspectChars {
    public static void Run() {
        string[] names = { "Casual_Male", "Casual_Female", "Casual2_Male", "Casual2_Female", "Casual3_Male", "Casual3_Female", "Casual_Bald" };
        foreach (var n in names) {
            string path = "Assets/Resources/Models/Characters/" + n + ".fbx";
            var imp = AssetImporter.GetAtPath(path) as ModelImporter;
            if (imp == null) { Debug.Log("CHARINSPECT " + n + ": no importer at " + path); continue; }
            var subclips = imp.clipAnimations;
            string sub = "";
            foreach (var c in subclips) sub += c.name + "(" + c.firstFrame + "-" + c.lastFrame + ") ";
            Debug.Log("CHARINSPECT " + n + ": animType=" + imp.animationType + " clips=" + sub + " srcTake=" + imp.importedTakeInfos.Length);
        }
        var objs = AssetDatabase.LoadAllAssetsAtPath("Assets/Resources/Models/Characters/Casual_Male.fbx");
        foreach (var o in objs) Debug.Log("CHARASSET Casual_Male: " + o.GetType().Name + " " + o.name);
        EditorApplication.Exit(0);
    }
}
