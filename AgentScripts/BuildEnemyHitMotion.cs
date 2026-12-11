using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEditor;
using System.Linq;
public static class BuildEnemyHitMotion
{
 public static string Run()
 {
  var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"));
  var a=root.GetComponentInChildren<Animator>();a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();
  var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/HumanM@Damage01.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
  var graph=PlayableGraph.Create();graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var cp=AnimationClipPlayable.Create(graph,clip);var output=AnimationPlayableOutput.Create(graph,"pose",a);output.SetSourcePlayable(cp);graph.Play();
  var motion=ScriptableObject.CreateInstance<EnemyHitMotion>();motion.sourceClip=clip;motion.avatar=a.avatar;motion.duration=clip.length;motion.samples=new EnemyHitMotion.Sample[39];
  var bones=new[]{HumanBodyBones.Chest,HumanBodyBones.Neck,HumanBodyBones.Head}.Select(a.GetBoneTransform).ToArray();Quaternion[] first=null;
  for(int i=0;i<motion.samples.Length;i++)
  {
   cp.SetTime(clip.length*i/(motion.samples.Length-1));graph.Evaluate(0);
   if(i==0)first=bones.Select(t=>t.localRotation).ToArray();
   motion.samples[i]=new EnemyHitMotion.Sample{chest=Quaternion.Inverse(first[0])*bones[0].localRotation,neck=Quaternion.Inverse(first[1])*bones[1].localRotation,head=Quaternion.Inverse(first[2])*bones[2].localRotation};
  }
  graph.Destroy();Object.DestroyImmediate(root);
  AssetDatabase.CreateAsset(motion,"Assets/Animations/EnemyHitMotion.asset");
  var prefab=PrefabUtility.LoadPrefabContents("Assets/Prefabs/BasicRangedEnemy.prefab");
  try{var hit=prefab.AddComponent<EnemyHitAnimation>();hit.animator=prefab.GetComponent<EnemyPistolPose>().animator;hit.motion=motion;PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/Prefabs/BasicRangedEnemy.prefab");}
  finally{PrefabUtility.UnloadPrefabContents(prefab);}
  AssetDatabase.SaveAssets();return "Created 39 Damage01 samples and added one hit component to the enemy prefab";
 }
}
