using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEditor;
using System.Linq;
public static class BuildRifleActions
{
 public static string Run()
 {
  var paths=new[]{"HumanM@AssaultRifle_Aim01_Shoot01","HumanM@AssaultRifle_Reload01"};
  var assets=new RifleActionMotion[2];
  for(int k=0;k<2;k++){
   var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"));
   var a=root.GetComponentInChildren<Animator>();a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();
   var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/AssaultRifle/"+paths[k]+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
   var graph=PlayableGraph.Create("Rifle action extraction");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var playable=AnimationClipPlayable.Create(graph,clip);var output=AnimationPlayableOutput.Create(graph,"pose",a);output.SetSourcePlayable(playable);graph.Play();
   string path="Assets/Animations/"+(k==0?"RifleShootMotion":"RifleReloadMotion")+".asset";
   var motion=AssetDatabase.LoadAssetAtPath<RifleActionMotion>(path);if(!motion){motion=ScriptableObject.CreateInstance<RifleActionMotion>();AssetDatabase.CreateAsset(motion,path);}motion.sourceClip=clip;motion.avatar=a.avatar;
   int count=Mathf.CeilToInt(clip.length*60)+1;motion.samples=new RifleActionMotion.Sample[count];
   for(int i=0;i<count;i++){playable.SetTime(clip.length*i/(count-1));graph.Evaluate(.0001f);var r=a.GetBoneTransform(HumanBodyBones.RightHand);var l=a.GetBoneTransform(HumanBodyBones.LeftHand);var e=a.GetBoneTransform(HumanBodyBones.LeftLowerArm);motion.samples[i]=new RifleActionMotion.Sample{right=root.transform.InverseTransformPoint(r.position),left=root.transform.InverseTransformPoint(l.position),leftElbow=root.transform.InverseTransformPoint(e.position),rightRotation=Quaternion.Inverse(root.transform.rotation)*r.rotation,leftRotation=Quaternion.Inverse(root.transform.rotation)*l.rotation};}
   EditorUtility.SetDirty(motion);assets[k]=motion;graph.Destroy();Object.DestroyImmediate(root);
  }
  var prefab=PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");var actions=prefab.GetComponent<PlayerRifleAnimation>();if(!actions)actions=prefab.AddComponent<PlayerRifleAnimation>();actions.weapon=prefab.GetComponent<PlayerWeapon>();actions.shooting=assets[0];actions.reloading=assets[1];PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/Prefabs/Player.prefab");PrefabUtility.UnloadPrefabContents(prefab);AssetDatabase.SaveAssets();return "Saved retargeted arm tracks and action component; locomotion controller unchanged";
 }
}
