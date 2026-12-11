using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEditor;
public static class EnemyPistolClipProbe
{
 public static string Run()
 {
  var rows=new List<object>();
  foreach(string name in new[]{"HumanM@Gun_Aim01_Shoot01","HumanM@Gun_Aim02_Shoot01"})
  {
   var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"));
   root.name="Clip probe temporary";root.transform.position=new Vector3(0,0,-35);root.transform.rotation=Quaternion.identity;
   var a=root.GetComponentInChildren<Animator>();a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();
   var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/Gun/"+name+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
   var g=PlayableGraph.Create("Pistol clip inspection");g.SetTimeUpdateMode(DirectorUpdateMode.Manual);var cp=AnimationClipPlayable.Create(g,clip);var output=AnimationPlayableOutput.Create(g,"pose",a);output.SetSourcePlayable(cp);g.Play();
   var r=a.GetBoneTransform(HumanBodyBones.RightHand);var l=a.GetBoneTransform(HumanBodyBones.LeftHand);var chest=a.GetBoneTransform(HumanBodyBones.Chest);
   var samples=new List<object>();Vector3 start=Vector3.zero;Quaternion rot=Quaternion.identity;float max=0;int peak=0;
   for(int i=0;i<=48;i++)
   {
    cp.SetTime(clip.length*i/48);g.Evaluate(0);
    var pos=root.transform.InverseTransformPoint(r.position)-root.transform.InverseTransformPoint(chest.position);
    if(i==0){start=pos;rot=Quaternion.Inverse(root.transform.rotation)*r.rotation;}
    var delta=pos-start;float angle=Quaternion.Angle(rot,Quaternion.Inverse(root.transform.rotation)*r.rotation);
    if(delta.magnitude>max){max=delta.magnitude;peak=i;}
    samples.Add(new {time=clip.length*i/48,rightChest=new[]{pos.x,pos.y,pos.z},delta=new[]{delta.x,delta.y,delta.z},wristAngle=angle,handsDistance=Vector3.Distance(r.position,l.position)});
   }
   var co=new GameObject("Clip inspection camera temporary");var cam=co.AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=32;cam.nearClipPlane=.02f;cam.transform.position=root.transform.position+new Vector3(1.6f,1.8f,2.5f);cam.transform.LookAt(root.transform.position+new Vector3(0,1.25f,.25f));
   foreach(int frame in new[]{0,peak}){cp.SetTime(clip.length*frame/48);g.Evaluate(0);Capture(cam,name+"_"+frame);}
   rows.Add(new{name,clip.length,clip.isHumanMotion,avatarValid=a.avatar.isValid,avatarHuman=a.avatar.isHuman,maxDisplacement=max,peakFrame=peak,samples});
   g.Destroy();UnityEngine.Object.DestroyImmediate(co);UnityEngine.Object.DestroyImmediate(root);
  }
  System.IO.File.WriteAllText("Logs/EnemyPistolAnimation/ClipProbe.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));return "Sampled both 0.8-second clips at 60Hz on enemy Avatar; saved posed captures";
 }
 static void Capture(Camera cam,string name)
 {
  var rt=new RenderTexture(900,900,24);var tex=new Texture2D(900,900,TextureFormat.RGB24,false);var old=RenderTexture.active;
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,900,900),0,0);tex.Apply();System.IO.File.WriteAllBytes("Logs/EnemyPistolAnimation/"+name+".png",tex.EncodeToPNG());}
  finally{RenderTexture.active=old;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
 }
}
