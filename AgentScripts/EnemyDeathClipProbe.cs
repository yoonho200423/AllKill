using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEditor;
public static class EnemyDeathClipProbe
{
 public static string Run()
 {
  var rows=new List<object>();
  foreach(string name in new[]{"HumanM@Death01","HumanM@Death02","HumanM@Death03"})
  {
   var root=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"));root.transform.SetPositionAndRotation(new Vector3(-28,.05f,-35),Quaternion.identity);
   var a=root.GetComponentInChildren<Animator>();a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();
   var clip=AssetDatabase.LoadAllAssetsAtPath("Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/"+name+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));
   var g=PlayableGraph.Create();g.SetTimeUpdateMode(DirectorUpdateMode.Manual);var cp=AnimationClipPlayable.Create(g,clip);var output=AnimationPlayableOutput.Create(g,"pose",a);output.SetSourcePlayable(cp);g.Play();
   var renderer=root.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=new Mesh();var pistol=root.GetComponent<EnemyPistolPose>().weaponSocket.GetComponentsInChildren<MeshFilter>();
   var co=new GameObject("Death clip inspection temporary");var cam=co.AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=42;cam.nearClipPlane=.02f;cam.transform.position=root.transform.position+new Vector3(2.6f,2.8f,3.6f);cam.transform.LookAt(root.transform.position+new Vector3(0,.65f,-.25f));
   var samples=new List<object>();
   for(int i=0;i<=30;i++)
   {
    cp.SetTime(clip.length*i/30);g.Evaluate(0);renderer.BakeMesh(mesh);
    float bodyMin=mesh.vertices.Min(v=>renderer.transform.TransformPoint(v).y),gunMin=pistol.Min(f=>f.sharedMesh.vertices.Min(v=>f.transform.TransformPoint(v).y));
    samples.Add(new{time=clip.length*i/30,bodyMin,gunMin,headY=a.GetBoneTransform(HumanBodyBones.Head).position.y,hipsY=a.GetBoneTransform(HumanBodyBones.Hips).position.y});
    if(i==0||i==15||i==30)Capture(cam,name+"_"+i);
   }
   rows.Add(new{name,clip.length,clip.isHumanMotion,samples});g.Destroy();UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(co);UnityEngine.Object.DestroyImmediate(root);
  }
  System.IO.File.WriteAllText("Logs/EnemyDeath/ClipProbe.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));return "Sampled three death clips, body and attached pistol floor bounds";
 }
 static void Capture(Camera cam,string name)
 {
  var rt=new RenderTexture(1000,800,24);var tex=new Texture2D(1000,800,TextureFormat.RGB24,false);var old=RenderTexture.active;
  try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1000,800),0,0);tex.Apply();System.IO.File.WriteAllBytes("Logs/EnemyDeath/"+name+".png",tex.EncodeToPNG());}
  finally{RenderTexture.active=old;cam.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
 }
}
