using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
public static class C1BlendProbe
{
 static readonly float[] Angles={-180,-157.51f,-157.49f,-135,-130,-125,-120,-112.51f,-112.49f,-105,-100,-95,-90,-45,0,45,90,95,100,105,112.49f,112.51f,120,125,130,135,157.49f,157.51f,180};
 public static string Run(string selectedMode){
  var source=UnityEngine.Object.FindAnyObjectByType<PlayerLocomotionAnimation>().animator;
  var trees=AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/PlayerLocomotion.controller").OfType<BlendTree>().ToArray();
  var original=trees.Select(t=>t.blendType).ToArray();
  var csv=new List<string>{"mode,state,angle,error_deg,slip_mps,hipYaw25,weights"};
  try { foreach(var mode in new[]{selectedMode}) {
   var go=UnityEngine.Object.Instantiate(source.gameObject);go.transform.SetParent(null);go.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);
   var a=go.GetComponent<Animator>();a.applyRootMotion=false;a.speed=1;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
   try{foreach(var state in new[]{"Walk","Run"})foreach(var deg in Angles){
    float speed=state=="Walk"?4:6.5f;float parameter=mode=="Sector"?Mathf.Round(deg/45)*45:deg;
    var dir=Quaternion.Euler(0,deg,0)*Vector3.forward;var input=Quaternion.Euler(0,parameter,0)*Vector3.forward;
    a.SetFloat("Speed",speed);a.SetFloat("MoveX",input.x);a.SetFloat("MoveZ",input.z);a.SetFloat("WalkRate",1);a.SetFloat("RunRate",1);a.Play(state,0,0);a.Update(0);
    float period=a.GetCurrentAnimatorStateInfo(0).length;for(int k=0;k<240;k++)a.Update(period/120);
    var p=new Vector3[2,121];float hip=0;
    string weights=string.Join(";",a.GetCurrentAnimatorClipInfo(0).Where(c=>c.weight>.0001f).Select(c=>c.clip.name+":"+c.weight.ToString("F4")));
    for(int k=0;k<=120;k++){p[0,k]=a.transform.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.LeftFoot).position);p[1,k]=a.transform.InverseTransformPoint(a.GetBoneTransform(HumanBodyBones.RightFoot).position);if(k==30)hip=a.GetBoneTransform(HumanBodyBones.Hips).eulerAngles.y;a.Update(period/120);}
    double error=0,slip=0;int n=0;
    for(int f=0;f<2;f++){float min=Enumerable.Range(0,120).Min(k=>p[f,k].y);for(int k=1;k<120;k++){var v=Vector3.ProjectOnPlane((p[f,k+1]-p[f,k-1])/(2*period/120),Vector3.up);if(p[f,k].y>min+.035f||Vector3.Dot(v,dir)>=0)continue;error+=Vector3.Angle(-v,dir);slip+=(v+dir*speed).magnitude;n++;}}
    csv.Add($"{mode},{state},{deg},{error/Math.Max(1,n)},{slip/Math.Max(1,n)},{hip},{weights}");
   }}finally{UnityEngine.Object.DestroyImmediate(go);}
  }}finally{for(int i=0;i<trees.Length;i++){trees[i].blendType=original[i];EditorUtility.SetDirty(trees[i]);}AssetDatabase.SaveAssets();}
  File.WriteAllLines("Logs/C1/Blend_"+selectedMode+".csv",csv);return "rows="+(csv.Count-1);
 }
}
