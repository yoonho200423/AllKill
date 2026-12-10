using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Animations;
using UnityEditor;
using System.Linq;
using System.IO;
public static class InspectRifleClips
{
 public static string Run(){var root=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"));var a=root.GetComponentInChildren<Animator>();a.cullingMode=AnimatorCullingMode.AlwaysAnimate;a.Rebind();var spine=a.GetBoneTransform(HumanBodyBones.Spine);var ru=a.GetBoneTransform(HumanBodyBones.RightUpperArm);var lu=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);var chain=spine.GetComponentsInChildren<Transform>().Where(t=>t!=spine&&!t.IsChildOf(ru)&&!t.IsChildOf(lu)).ToArray();var rots=chain.Select(t=>t.localRotation).ToArray();var sr=Quaternion.Inverse(root.transform.rotation)*spine.rotation;var lines=new System.Collections.Generic.List<string>();
 foreach(var name in new[]{"HumanM@AssaultRifle_Aim01","HumanM@AssaultRifle_Aim01_Shoot01","HumanM@AssaultRifle_Reload01"}){
 var path="Assets/Kevin Iglesias/Human Animations/Animations/Male/Combat/AssaultRifle/"+name+".fbx";var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview"));var g=PlayableGraph.Create();g.SetTimeUpdateMode(DirectorUpdateMode.Manual);var cp=AnimationClipPlayable.Create(g,clip);var output=AnimationPlayableOutput.Create(g,"sample",a);output.SetSourcePlayable(cp);g.Play();
 foreach(float t in new[]{0f,.1f,.25f,.5f,.75f,1f}){cp.SetTime(clip.length*t);g.Evaluate(.0001f);var r=a.GetBoneTransform(HumanBodyBones.RightHand);var l=a.GetBoneTransform(HumanBodyBones.LeftHand);lines.Add(name+" t="+t+" right="+root.transform.InverseTransformPoint(r.position).ToString("F4")+" left="+root.transform.InverseTransformPoint(l.position).ToString("F4")+" relative="+root.transform.InverseTransformVector(l.position-r.position).ToString("F4")+" rrot="+(Quaternion.Inverse(root.transform.rotation)*r.rotation).eulerAngles.ToString("F3")+" lrot="+(Quaternion.Inverse(root.transform.rotation)*l.rotation).eulerAngles.ToString("F3"));}g.Destroy();}
 Object.DestroyImmediate(root);File.WriteAllLines("Logs/RifleAnimation/ClipSamples.txt",lines);return string.Join("\n",lines);}
}
