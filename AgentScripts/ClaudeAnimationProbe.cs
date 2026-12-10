using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEditor;
using UnityEditor.Animations;

public static class ClaudeAnimationProbe
{
    const int N=120;
    public static string Run(string label)
    {
        if(!Application.isPlaying) throw new Exception("Play Mode required");
        var source=UnityEngine.Object.FindAnyObjectByType<PlayerLocomotionAnimation>().animator;
        var go=UnityEngine.Object.Instantiate(source.gameObject);
        go.name="Temporary gait measurement"; go.transform.SetParent(null);go.transform.position=Vector3.zero;go.transform.rotation=Quaternion.identity;
        var a=go.GetComponent<Animator>();a.applyRootMotion=false;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
        var trees=AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/PlayerLocomotion.controller").OfType<BlendTree>().ToArray();
        var csv=new List<string>{"state,angle,period_s,direction_error_deg,stance_slip_mps,stance_samples"};
        var phase=new List<string>{"state,clip,phase,left_height,right_height,left_x,left_z,right_x,right_z,hips_yaw"};
        try {
            foreach(var tree in trees) {
                foreach(var ch in tree.children) {
                    var clip=(AnimationClip)ch.motion;
                    a.runtimeAnimatorController=null;
                    var graph=PlayableGraph.Create("Clip contact probe");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var p=AnimationClipPlayable.Create(graph,clip);p.SetApplyFootIK(false);
                    AnimationPlayableOutput.Create(graph,"pose",a).SetSourcePlayable(p);graph.Play();
                    for(int k=0;k<N;k++){p.SetTime(clip.length*k/N);graph.Evaluate(0);phase.Add($"{tree.name},{clip.name},{k/(float)N},{Foot(a,0).y},{Foot(a,1).y},{Foot(a,0).x},{Foot(a,0).z},{Foot(a,1).x},{Foot(a,1).z},{a.GetBoneTransform(HumanBodyBones.Hips).eulerAngles.y}");}
                    graph.Destroy();
                }
                a.runtimeAnimatorController=source.runtimeAnimatorController;a.Rebind();a.Update(0);
                string state=tree.name.StartsWith("Walk")?"Walk":"Run";float speed=state=="Walk"?4:6.5f;
                foreach(float deg in new float[]{-135,-130,-125,-120,-105,-100,-95,-90,90,95,100,105,120,125,130,135}) {
                    var dir=new Vector3(Mathf.Sin(deg*Mathf.Deg2Rad),0,Mathf.Cos(deg*Mathf.Deg2Rad));
                    a.SetFloat("Speed",speed);a.SetFloat("MoveX",dir.x);a.SetFloat("MoveZ",dir.z);a.SetFloat("WalkRate",1);a.SetFloat("RunRate",1);
                    a.speed=1;a.Play(state,0,0);a.Update(0);
                    float period=a.GetCurrentAnimatorStateInfo(0).length;
                    for(int k=0;k<N*2;k++)a.Update(period/N);
                    var pos=new Vector3[2,N+1];
                    for(int k=0;k<=N;k++){for(int f=0;f<2;f++)pos[f,k]=Foot(a,f);a.Update(period/N);}
                    double err=0,slip=0;int count=0;
                    for(int f=0;f<2;f++) {
                        float min=Enumerable.Range(0,N).Min(k=>pos[f,k].y);
                        for(int k=1;k<N;k++) {
                            var v=Vector3.ProjectOnPlane((pos[f,k+1]-pos[f,k-1])/(2*period/N),Vector3.up);
                            if(pos[f,k].y>min+.035f||Vector3.Dot(v,dir)>=0)continue;
                            err+=Vector3.Angle(-v,dir);slip+=(v+dir*speed).magnitude;count++;
                        }
                    }
                    csv.Add($"{state},{deg},{period},{err/Math.Max(1,count)},{slip/Math.Max(1,count)},{count}");
                }
            }
            File.WriteAllLines("Logs/ClaudeGait_"+label+".csv",csv);File.WriteAllLines("Logs/ClaudePhase_"+label+".csv",phase);
            return string.Join("\n",csv);
        } finally {UnityEngine.Object.DestroyImmediate(go);}
    }
    static Vector3 Foot(Animator a,int f)=>a.transform.InverseTransformPoint(a.GetBoneTransform(f==0?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot).position);
}
