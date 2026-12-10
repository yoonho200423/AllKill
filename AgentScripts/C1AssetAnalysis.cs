using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEditor;
using UnityEditor.Animations;
public static class C1AssetAnalysis
{
 public static string Run() {
  var source=UnityEngine.Object.FindAnyObjectByType<PlayerLocomotionAnimation>().animator;
  var go=UnityEngine.Object.Instantiate(source.gameObject);go.transform.SetParent(null);go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
  var a=go.GetComponent<Animator>();a.runtimeAnimatorController=null;a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
  var inventory=new List<string>{"path,clip,length,human,loop,hasRootCurves,rootCurves,rootYaw25,hipsYaw25,leftMinPhase,rightMinPhase,leftMaxPhase,rightMaxPhase"};
  var paths=AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).Distinct().Where(p=>p.IndexOf("Idle",StringComparison.OrdinalIgnoreCase)>=0||p.IndexOf("Walk",StringComparison.OrdinalIgnoreCase)>=0||p.IndexOf("Run",StringComparison.OrdinalIgnoreCase)>=0).OrderBy(p=>p);
  try {foreach(var path in paths)foreach(var c in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__"))) {
   var graph=PlayableGraph.Create("C1 asset analysis");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var clip=AnimationClipPlayable.Create(graph,c);clip.SetApplyFootIK(false);AnimationPlayableOutput.Create(graph,"pose",a).SetSourcePlayable(clip);graph.Play();
   var heights=new float[2,120];float hips=0,root=0;
   for(int k=0;k<120;k++){clip.SetTime(c.length*k/120);graph.Evaluate(0);heights[0,k]=a.GetBoneTransform(HumanBodyBones.LeftFoot).position.y;heights[1,k]=a.GetBoneTransform(HumanBodyBones.RightFoot).position.y;if(k==30){hips=a.GetBoneTransform(HumanBodyBones.Hips).eulerAngles.y;root=a.rootRotation.eulerAngles.y;}}
   var binding=AnimationUtility.GetCurveBindings(c).Where(b=>b.propertyName.Contains("RootQ")||b.propertyName.Contains("RootT")).Select(b=>b.propertyName);
   inventory.Add($"{path},{c.name},{c.length},{c.isHumanMotion},{c.isLooping},{c.hasRootCurves},{string.Join(";",binding)},{root},{hips},{Extreme(heights,0,false)},{Extreme(heights,1,false)},{Extreme(heights,0,true)},{Extreme(heights,1,true)}");graph.Destroy();
  }}finally{UnityEngine.Object.DestroyImmediate(go);}
  File.WriteAllLines("Logs/C1/AssetInventory.csv",inventory);
  var trees=AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/PlayerLocomotion.controller").OfType<BlendTree>();
  var structure=trees.Select(t=>t.name+" "+t.blendType+"\n"+string.Join("\n",t.children.Select(c=>$"{c.motion.name} position={c.position} rate={c.timeScale} offset={c.cycleOffset}")));
  File.WriteAllLines("Logs/C1/TreeStructure.txt",structure);return "clips="+(inventory.Count-1);
 }
 static float Extreme(float[,] h,int foot,bool max)=>Enumerable.Range(0,120).OrderBy(k=>max?-h[foot,k]:h[foot,k]).First()/120f;
}
