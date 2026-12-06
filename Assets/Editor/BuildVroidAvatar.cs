#if UNITY_EDITOR
using UnityEngine; using UnityEditor; using System.Collections.Generic; using System.Linq;
public static class BuildVroidAvatar {
    const string ModelPath = "Assets/Resources/Models/Anime/Base_Male.glb";
    const string AvatarPath = "Assets/Resources/Models/Anime/Base_Male_Avatar.asset";
    static readonly string[,] Map = new string[,] {
        {"Hips","J_Bip_C_Hips"},{"Spine","J_Bip_C_Spine"},{"Chest","J_Bip_C_Chest"},{"UpperChest","J_Bip_C_UpperChest"},
        {"Neck","J_Bip_C_Neck"},{"Head","J_Bip_C_Head"},
        {"LeftShoulder","J_Bip_L_Shoulder"},{"LeftUpperArm","J_Bip_L_UpperArm"},{"LeftLowerArm","J_Bip_L_LowerArm"},{"LeftHand","J_Bip_L_Hand"},
        {"RightShoulder","J_Bip_R_Shoulder"},{"RightUpperArm","J_Bip_R_UpperArm"},{"RightLowerArm","J_Bip_R_LowerArm"},{"RightHand","J_Bip_R_Hand"},
        {"LeftUpperLeg","J_Bip_L_UpperLeg"},{"LeftLowerLeg","J_Bip_L_LowerLeg"},{"LeftFoot","J_Bip_L_Foot"},{"LeftToes","J_Bip_L_ToeBase"},
        {"RightUpperLeg","J_Bip_R_UpperLeg"},{"RightLowerLeg","J_Bip_R_LowerLeg"},{"RightFoot","J_Bip_R_Foot"},{"RightToes","J_Bip_R_ToeBase"}
    };
    public static void Run() {
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (asset == null) { Debug.Log("VA NO MODEL"); EditorApplication.Exit(1); return; }
        var inst = Object.Instantiate(asset);
        inst.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // VRM0 models face -Z; Unity humanoid expects +Z, otherwise left/right arms map mirrored (arms fly up)
        var trs = inst.GetComponentsInChildren<Transform>(true);
        Debug.Log("VA transforms=" + trs.Length + " sample=" + string.Join(",", trs.Take(14).Select(t => t.name).ToArray()));
        var names = new HashSet<string>(trs.Select(t => t.name));
        var hb = new List<HumanBone>();
        for (int i = 0; i < Map.GetLength(0); i++) {
            string human = Map[i, 0], vrm = Map[i, 1];
            if (!names.Contains(vrm)) { Debug.Log("VA MISSING " + vrm); continue; }
            hb.Add(new HumanBone { boneName = vrm, humanName = human, limit = new HumanLimit { useDefaultValues = true } });
        }
        var skel = trs.Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray();
        var hd = new HumanDescription { human = hb.ToArray(), skeleton = skel, upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f, armStretch = .05f, legStretch = .05f, feetSpacing = 0f, hasTranslationDoF = false };
        var av = AvatarBuilder.BuildHumanAvatar(inst, hd);
        Debug.Log("VA bones=" + hb.Count + " valid=" + (av != null && av.isValid) + " human=" + (av != null && av.isHuman));
        if (av != null && av.isValid && av.isHuman) {
            AssetDatabase.DeleteAsset(AvatarPath);
            AssetDatabase.CreateAsset(av, AvatarPath);
            AssetDatabase.SaveAssets();
            Debug.Log("VA SAVED " + AvatarPath);
        }
        Object.DestroyImmediate(inst);
        EditorApplication.Exit(0);
    }
}
#endif
