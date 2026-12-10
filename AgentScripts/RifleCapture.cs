using UnityEngine;
using System.IO;
public static class RifleCapture
{
 public static string Run(string name, float azimuth)
 {
  var p=Object.FindAnyObjectByType<PlayerRiflePose>();
  var go=new GameObject("temporary rifle inspection camera");var c=go.AddComponent<Camera>();
  var focus=p.transform.TransformPoint(new Vector3(0,1.12f,.13f));
  c.transform.position=focus+p.transform.TransformDirection(Quaternion.Euler(0,azimuth,0)*new Vector3(0,.25f,2.0f));c.transform.LookAt(focus);
  c.fieldOfView=38;c.nearClipPlane=.03f;c.clearFlags=CameraClearFlags.SolidColor;c.backgroundColor=new Color(.22f,.25f,.29f);
  var rt=new RenderTexture(900,900,24);c.targetTexture=rt;c.Render();
  var prev=RenderTexture.active;RenderTexture.active=rt;var t=new Texture2D(900,900,TextureFormat.RGB24,false);t.ReadPixels(new Rect(0,0,900,900),0,0);t.Apply();
  File.WriteAllBytes("Logs/Rifle/"+name+".png",t.EncodeToPNG());RenderTexture.active=prev;c.targetTexture=null;
  Object.DestroyImmediate(t);Object.DestroyImmediate(rt);Object.DestroyImmediate(go);return name;
 }
}
