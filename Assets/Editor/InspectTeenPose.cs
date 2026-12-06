#if UNITY_EDITOR
using UnityEngine; using UnityEditor; using System.IO;
public static class InspectTeenPose {
public static void Run(){
string p="Assets/Resources/Models/Anime/Teen.fbx";
var mi=(ModelImporter)AssetImporter.GetAtPath(p);
Directory.CreateDirectory("Assets/Resources/Models/Anime/TeenTextures");
Debug.Log("TP EXTRACT="+mi.ExtractTextures("Assets/Resources/Models/Anime/TeenTextures"));
AssetDatabase.Refresh();
var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(p));
var a=g.GetComponentInChildren<Animator>();
Debug.Log("TP ROOT "+g.transform.localRotation.eulerAngles+" scale="+g.transform.localScale);
a.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Resources/Models/Anime/FighterAnims.controller");
a.applyRootMotion=false; a.Rebind(); a.Play("Idle",0,.2f); a.Update(0);
foreach(var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()){
var m=new Mesh(); r.BakeMesh(m); Debug.Log("TP MESH "+m.bounds+" world="+r.bounds+" tr="+r.transform.position+" rot="+r.transform.rotation.eulerAngles+" scale="+r.transform.lossyScale);
foreach(var mat in r.sharedMaterials)Debug.Log("TP MAT "+mat.name+" tex="+(mat.mainTexture==null?"none":mat.mainTexture.name));
}
foreach(var bone in new[]{HumanBodyBones.Head,HumanBodyBones.Hips,HumanBodyBones.LeftFoot}){var t=a.GetBoneTransform(bone);Debug.Log("TP BONE "+bone+" "+t.position);}
EditorApplication.Exit(0);
}}
#endif
