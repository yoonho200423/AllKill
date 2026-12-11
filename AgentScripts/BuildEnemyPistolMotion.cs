using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEditor;
using System.Linq;
public static class BuildEnemyPistolMotion
{
 public static string Run()
 {
  var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"));
  root.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
  var a=root.GetComponentInChildren<Animator>();a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();
  var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Gun/HumanM@Gun_Aim02_Shoot01.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
  var graph=PlayableGraph.Create("Enemy pistol extraction");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var cp=AnimationClipPlayable.Create(graph,clip);var output=AnimationPlayableOutput.Create(graph,"pose",a);output.SetSourcePlayable(cp);graph.Play();
  var motion=ScriptableObject.CreateInstance<EnemyPistolMotion>();motion.sourceClip=clip;motion.avatar=a.avatar;motion.duration=clip.length;
  int count=49;motion.samples=new EnemyPistolMotion.Sample[count];
  Vector3 firstHand=Vector3.zero,firstR=Vector3.zero,firstL=Vector3.zero;Quaternion firstRotation=Quaternion.identity;
  for(int i=0;i<count;i++)
  {
   cp.SetTime(clip.length*i/(count-1));graph.Evaluate(0);
   var chest=a.GetBoneTransform(HumanBodyBones.Chest);var r=a.GetBoneTransform(HumanBodyBones.RightHand);
   var hand=root.transform.InverseTransformVector(r.position-chest.position);
   var re=root.transform.InverseTransformVector(a.GetBoneTransform(HumanBodyBones.RightLowerArm).position-chest.position);
   var le=root.transform.InverseTransformVector(a.GetBoneTransform(HumanBodyBones.LeftLowerArm).position-chest.position);
   var rot=Quaternion.Inverse(root.transform.rotation)*r.rotation;
   if(i==0){firstHand=hand;firstR=re;firstL=le;firstRotation=rot;}
   motion.samples[i]=new EnemyPistolMotion.Sample{hand=hand-firstHand,rightElbow=re-firstR,leftElbow=le-firstL,rotation=rot*Quaternion.Inverse(firstRotation)};
  }
  graph.Destroy();Object.DestroyImmediate(root);
  AssetDatabase.CreateAsset(motion,"Assets/Animations/EnemyPistolShootMotion.asset");
  var prefab=PrefabUtility.LoadPrefabContents("Assets/Prefabs/BasicRangedEnemy.prefab");
  try{var animation=prefab.AddComponent<EnemyPistolAnimation>();animation.shooting=motion;PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/Prefabs/BasicRangedEnemy.prefab");}
  finally{PrefabUtility.UnloadPrefabContents(prefab);}
  AssetDatabase.SaveAssets();return "Saved 49 retargeted 0.8s clip samples; added reaction component; locomotion controller unchanged";
 }
}
