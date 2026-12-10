using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
public static class C1NewAssetTrial
{
 public static string ApplyRuntimeOnly(){
  if(!Application.isPlaying)throw new Exception("Play Mode required");
  var a=UnityEngine.Object.FindAnyObjectByType<PlayerLocomotionAnimation>().animator;
  var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/PlayerLocomotion.controller");
  var clips=AssetDatabase.FindAssets("t:AnimationClip",new[]{"Assets/Burak Uzun/BasicCharacterAnimations/Character Animations"}).Select(AssetDatabase.GUIDToAssetPath).Distinct().SelectMany(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()).Where(c=>!c.name.StartsWith("__preview__")).ToArray();
  var replacement=new AnimatorOverrideController(controller);
  var mappings=new List<KeyValuePair<AnimationClip,AnimationClip>>();replacement.GetOverrides(mappings);
  var log=new List<string>{"old,new,path"};
  for(int i=0;i<mappings.Count;i++){
   var old=mappings[i].Key;string name;
   if(old.name=="HumanM@Idle01")name="Rig|Idle_InPlace";
   else {var parts=old.name.Split('_');var gait=parts[0].Contains("Walk")?"Walk":"Run";var direction=parts[1].Replace("ForwardRight","Forward_Right").Replace("ForwardLeft","Forward_Left").Replace("BackwardRight","Backward_Right").Replace("BackwardLeft","Backward_Left");name="Rig|"+gait+"_"+direction+"_InPlace";}
   var next=clips.Single(c=>c.name==name);mappings[i]=new KeyValuePair<AnimationClip,AnimationClip>(old,next);log.Add(old.name+","+next.name+","+AssetDatabase.GetAssetPath(next));
  }
  replacement.ApplyOverrides(mappings);a.runtimeAnimatorController=replacement;a.Rebind();a.Update(0);
  File.WriteAllLines("Logs/C1NewAsset/RuntimeTrialMappings.csv",log);return "Runtime-only replacement: "+mappings.Count+" clips; no saved asset modified";
 }
}
