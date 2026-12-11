using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEditor;
public static class EnemyHitClipProbe
{
 public static string Run()
 {
  var rows=new List<object>();
  foreach(string name in new[]{"HumanM@Damage01","HumanM@Damage02"})
  {
   var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"));root.transform.SetPositionAndRotation(new Vector3(0,0,-35),Quaternion.identity);
   var a=root.GetComponentInChildren<Animator>();a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();
   var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/"+name+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
   var g=PlayableGraph.Create();g.SetTimeUpdateMode(DirectorUpdateMode.Manual);var cp=AnimationClipPlayable.Create(g,clip);var output=AnimationPlayableOutput.Create(g,"pose",a);output.SetSourcePlayable(cp);g.Play();
   var bones=new[]{HumanBodyBones.Chest,HumanBodyBones.Neck,HumanBodyBones.Head};var ts=bones.Select(a.GetBoneTransform).ToArray();Quaternion[] start=null;
   var samples=new List<object>();float max=0;int peak=0;
   int count=Mathf.RoundToInt(clip.length*60)+1;
   for(int i=0;i<count;i++)
   {
    cp.SetTime(clip.length*i/(count-1));g.Evaluate(0);
    if(i==0)start=ts.Select(t=>t.localRotation).ToArray();
    var angles=ts.Select((t,j)=>Quaternion.Angle(start[j],t.localRotation)).ToArray();
    if(angles.Sum()>max){max=angles.Sum();peak=i;}
    samples.Add(new {time=clip.length*i/(count-1),angles});
   }
   var co=new GameObject("Hit clip inspection temporary");var cam=co.AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=32;cam.nearClipPlane=.02f;cam.transform.position=root.transform.position+new Vector3(1.6f,1.8f,2.5f);cam.transform.LookAt(root.transform.position+new Vector3(0,1.25f,.25f));
   foreach(int frame in new[]{0,peak}){cp.SetTime(clip.length*frame/(count-1));g.Evaluate(0);Capture(cam,name+"_"+frame);}
   rows.Add(new{name,clip.length,clip.isHumanMotion,avatarValid=a.avatar.isValid,bones=bones.Select(b=>b.ToString()).ToArray(),peakFrame=peak,samples});
   g.Destroy();UnityEngine.Object.DestroyImmediate(co);UnityEngine.Object.DestroyImmediate(root);
  }
  System.IO.File.WriteAllText("Logs/EnemyHit/ClipProbe.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));return "Sampled Damage01 and Damage02 on the enemy Avatar";
 }
 static void Capture(Camera cam,string name)
 {
  var rt=new RenderTexture(900,900,24);var tex=new Texture2D(900,900,TextureFormat.RGB24,false);var old=RenderTexture.active;
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,900,900),0,0);tex.Apply();System.IO.File.WriteAllBytes("Logs/EnemyHit/"+name+".png",tex.EncodeToPNG());}
  finally{RenderTexture.active=old;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
 }
}
