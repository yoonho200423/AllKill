using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;

public sealed class EnemyPistolVerification : MonoBehaviour
{
    readonly List<string> results=new List<string>();
    readonly List<GameObject> temporary=new List<GameObject>();
    StageManager stage;
    public static string Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Requires Play Mode.");
        new GameObject("Enemy pistol verification temporary").AddComponent<EnemyPistolVerification>();return "Started";
    }
    void Check(string label,bool ok,string detail="")
    {
        results.Add((ok?"PASS ":"FAIL ")+label+" "+detail);
        System.IO.File.WriteAllLines("Logs/EnemyPistol/PlayMode.txt",results);
    }
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    IEnumerator Until(Func<bool> f,float seconds){float end=Time.realtimeSinceStartup+seconds;while(!f()&&Time.realtimeSinceStartup<end)yield return null;}
    void MovePlayer(Vector3 p){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    Quaternion[] Legs(Animator a)=>new[]{HumanBodyBones.Hips,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}.Select(b=>a.GetBoneTransform(b).localRotation).ToArray();
    Quaternion[] Arms(Animator a)=>new[]{HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand}.Select(b=>a.GetBoneTransform(b).localRotation).ToArray();
    Vector3[] Mesh(GameObject g){var m=new Mesh();g.GetComponentInChildren<SkinnedMeshRenderer>().BakeMesh(m);var v=m.vertices;Destroy(m);return v;}
    void Capture(Camera cam,string name)
    {
        var rt=new RenderTexture(1280,900,24);var image=new Texture2D(1280,900,TextureFormat.RGB24,false);var old=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;image.ReadPixels(new Rect(0,0,1280,900),0,0);image.Apply();System.IO.File.WriteAllBytes("Logs/EnemyPistol/"+name+".png",image.EncodeToPNG());}
        finally{RenderTexture.active=old;cam.targetTexture=null;rt.Release();Destroy(rt);Destroy(image);}
    }
    IEnumerator Start()
    {
        stage=FindAnyObjectByType<StageManager>();
        Check("Seven pistols on right-hand sockets",stage.enemies.Length==7&&stage.enemies.All(h=>{var p=h.GetComponent<EnemyPistolPose>();return p!=null&&p.weaponSocket.parent==p.animator.GetBoneTransform(HumanBodyBones.RightHand)&&p.weaponSocket.Find("PistolModel")!=null&&h.GetComponents<EnemyPistolPose>().Length==1;}));
        Check("One Animator and unchanged collider count",stage.enemies.All(h=>h.GetComponentsInChildren<Animator>().Length==1&&h.GetComponentsInChildren<Collider>(true).Length==1&&h.GetComponent<EnemyPistolPose>().weaponSocket.GetComponentsInChildren<Collider>(true).Length==0));
        Check("Gameplay muzzle and visual muzzle separate",stage.enemies.All(h=>h.GetComponent<EnemyAI>().muzzle==h.transform.Find("Muzzle")&&h.GetComponent<EnemyAI>().muzzle.localPosition==new Vector3(0,1.3f,.5f)&&h.GetComponent<EnemyPistolPose>().visualMuzzle!=h.GetComponent<EnemyAI>().muzzle));
        MovePlayer(new Vector3(0,.05f,-42));
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab");
        var held=Instantiate(prefab,new Vector3(0,.05f,-35),Quaternion.identity);temporary.Add(held);
        var plain=Instantiate(prefab,new Vector3(0,.05f,-35),Quaternion.identity);temporary.Add(plain);
        foreach(var g in new[]{held,plain})
        {
            g.GetComponent<EnemyAI>().enabled=false;g.GetComponent<EnemyVisionDisplay>().enabled=false;g.GetComponent<EnemyLocomotionAnimation>().enabled=false;
            foreach(var col in g.GetComponentsInChildren<Collider>())col.enabled=false;
            var a=g.GetComponentInChildren<Animator>();a.enabled=true;a.speed=1;
        }
        plain.GetComponent<EnemyPistolPose>().enabled=false;
        foreach(var r in plain.GetComponentsInChildren<Renderer>())r.enabled=false;
        var posed=held.GetComponent<EnemyPistolPose>();var ah=posed.animator;var ap=plain.GetComponentInChildren<Animator>();
        var cameraObject=new GameObject("Pistol pose inspection camera temporary");temporary.Add(cameraObject);var cam=cameraObject.AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=32;cam.nearClipPlane=.02f;
        cam.transform.position=held.transform.position+new Vector3(1.6f,1.65f,2.2f);cam.transform.LookAt(held.transform.position+new Vector3(0,1.3f,.25f));
        var summary=new List<object>();
        foreach(var gait in new[]{"Idle","Walk","Run"})
        {
            int index=gait=="Idle"?0:gait=="Walk"?1:2;
            foreach(var a in new[]{ah,ap}){a.SetInteger("Gait",index);a.SetFloat("WalkRate",.747f);a.SetFloat("RunRate",.747f);a.Play(gait,0,0);a.Update(0);}
            yield return Wait(.12f);
            var originalLegs=Legs(ah);var originalMesh=Mesh(held);
            float maxR=0,maxL=0,maxWrist=0,maxBarrel=0,maxLegDifference=0,minMuzzle=99,maxMuzzle=0,maxDirection=0;
            int maxChanged=0;float legMotion=0,armDifference=0;
            float end=Time.realtimeSinceStartup+2.9f;int frame=0;
            while(Time.realtimeSinceStartup<end)
            {
                yield return new WaitForEndOfFrame();
                maxR=Mathf.Max(maxR,posed.RightReachError);maxL=Mathf.Max(maxL,posed.LeftReachError);
                maxWrist=Mathf.Max(maxWrist,posed.RightWristBend,posed.LeftWristBend);
                maxBarrel=Mathf.Max(maxBarrel,Vector3.Angle(posed.visualMuzzle.forward,held.transform.forward));
                maxLegDifference=Mathf.Max(maxLegDifference,Legs(ah).Zip(Legs(ap),Quaternion.Angle).Max());
                legMotion=Mathf.Max(legMotion,Legs(ah).Zip(originalLegs,Quaternion.Angle).Max());
                armDifference=Mathf.Max(armDifference,Arms(ah).Zip(Arms(ap),Quaternion.Angle).Max());
                float d=Vector3.Distance(held.GetComponent<EnemyAI>().muzzle.position,posed.visualMuzzle.position);minMuzzle=Mathf.Min(minMuzzle,d);maxMuzzle=Mathf.Max(maxMuzzle,d);
                maxDirection=Mathf.Max(maxDirection,Vector3.Angle(held.GetComponent<EnemyAI>().muzzle.forward,posed.visualMuzzle.forward));
                if(frame%15==0)maxChanged=Mathf.Max(maxChanged,Mesh(held).Zip(originalMesh,(x,y)=>(x-y).sqrMagnitude>.000001f).Count(x=>x));
                if(frame==0||frame==20)Capture(cam,gait+"_"+frame);
                frame++;
            }
            Check(gait+" two-hand reach and bounded wrists",maxR<.015f&&maxL<.015f&&maxWrist<45.1f,$"rightError={maxR:F5}, leftError={maxL:F5}, wrist={maxWrist:F3}");
            Check(gait+" forward pistol",maxBarrel<10,$"maxDegrees={maxBarrel:F3}");
            Check(gait+" actual pose and mesh deformation",armDifference>10&&maxChanged>100,$"armPoseDifference={armDifference:F3}, changedVertices={maxChanged}");
            Check(gait+" lower-body unchanged by grip",maxLegDifference<.1f&&(gait=="Idle"||legMotion>5),$"comparison={maxLegDifference:F5}, legMotion={legMotion:F3}");
            summary.Add(new{gait,maxR,maxL,maxWrist,maxBarrel,maxLegDifference,legMotion,minMuzzle,maxMuzzle,maxDirection});
        }
        System.IO.File.WriteAllText("Logs/EnemyPistol/PoseMetrics.json",Newtonsoft.Json.JsonConvert.SerializeObject(summary,Newtonsoft.Json.Formatting.Indented));
        foreach(var g in temporary)Destroy(g);temporary.Clear();yield return null;

        float navDelta=0,attachError=0,maxTurnWrist=0;var walkSeen=new HashSet<string>();var idleSeen=new HashSet<string>();
        float deadline=Time.realtimeSinceStartup+10;
        while(Time.realtimeSinceStartup<deadline)
        {
            yield return new WaitForEndOfFrame();
            foreach(var h in stage.enemies)
            {
                var p=h.GetComponent<EnemyPistolPose>();var a=p.animator;var n=h.GetComponent<NavMeshAgent>();
                if(a.GetCurrentAnimatorStateInfo(0).IsName("Walk"))walkSeen.Add(h.name);if(a.GetCurrentAnimatorStateInfo(0).IsName("Idle"))idleSeen.Add(h.name);
                navDelta=Mathf.Max(navDelta,Vector3.Distance(n.nextPosition,h.transform.position));attachError=Mathf.Max(attachError,p.RightReachError,p.LeftReachError);maxTurnWrist=Mathf.Max(maxTurnWrist,p.RightWristBend,p.LeftWristBend);
            }
        }
        Check("Seven live patrol and idle grips",walkSeen.Count==7&&idleSeen.Count==7,$"walk={walkSeen.Count},idle={idleSeen.Count}");
        Check("NavMesh turns preserve attachments and movement",navDelta<.001f&&attachError<.015f&&maxTurnWrist<45.1f,$"navDelta={navDelta:F6},reachError={attachError:F6},wrist={maxTurnWrist:F3}");
        var enemy=stage.enemies.First(h=>h.name=="Enemy_A1");foreach(var e in stage.enemies.Where(h=>h!=enemy))e.GetComponent<EnemyAI>().enabled=false;
        var ai=enemy.GetComponent<EnemyAI>();var agent=enemy.GetComponent<NavMeshAgent>();var pose=enemy.GetComponent<EnemyPistolPose>();
        agent.Warp(new Vector3(-28,.05f,-35));enemy.transform.rotation=Quaternion.identity;MovePlayer(new Vector3(-28,.05f,-21));
        yield return Until(()=>ai.State==EnemyAI.AIState.Chase&&enemy.GetComponent<EnemyLocomotionAnimation>().Gait==2,5);
        yield return Wait(.15f);
        Check("Actual detection Run with stable grip",ai.Target==stage.player&&pose.animator.GetCurrentAnimatorStateInfo(0).IsName("Run")&&pose.RightReachError<.015f&&pose.LeftReachError<.015f);
        yield return Until(()=>ai.State==EnemyAI.AIState.Attack,5);
        var times=new List<double>();bool tracerOrigin=true;float originDistance=0,shotDirectionAngle=0;
        ai.ShotFired+=t=>{times.Add(t);tracerOrigin &= Vector3.Distance(ai.tracer.GetPosition(0),ai.muzzle.position)<.0001f;originDistance=Vector3.Distance(ai.muzzle.position,pose.visualMuzzle.position);shotDirectionAngle=Vector3.Angle((stage.player.AimPosition-ai.muzzle.position).normalized,pose.visualMuzzle.forward);};
        float hp=stage.player.CurrentHealth;yield return Until(()=>times.Count>=3,5);yield return new WaitForEndOfFrame();
        Check("Existing 1 second 10 damage attacks",times.Count==3&&stage.player.CurrentHealth==hp-30&&times.Zip(times.Skip(1),(x,y)=>y-x).All(d=>d>=.999&&d<1.2),$"shots={times.Count},hp={hp}->{stage.player.CurrentHealth},times={string.Join(",",times)}");
        Check("Tracer starts at old muzzle",tracerOrigin&&originDistance>.05f,$"visualDistance={originDistance:F5},shotDirectionAngle={shotDirectionAngle:F3}");
        System.IO.File.WriteAllText("Logs/EnemyPistol/ShotMuzzle.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{originDistance,shotDirectionAngle,tracerOrigin},Newtonsoft.Json.Formatting.Indented));
        bool activeTracer=ai.tracer.enabled;
        var deadArms=Arms(pose.animator);var pistolPosition=pose.weaponSocket.position;int shots=ai.TotalShots;
        enemy.TakeDamage(1000,enemy.transform.position,Vector3.forward);
        yield return Wait(1.2f);
        Check("Death stops attack and C2 tracer without moving corpse grip",activeTracer&&!ai.tracer.enabled&&ai.TotalShots==shots&&ai.State==EnemyAI.AIState.Dead&&!pose.animator.enabled&&Arms(pose.animator).Zip(deadArms,Quaternion.Angle).Max()<.001f&&Vector3.Distance(pistolPosition,pose.weaponSocket.position)<.00001f&&pose.weaponSocket.gameObject.activeInHierarchy);
        Check("Completed",true);
    }
    void OnDestroy(){foreach(var g in temporary)if(g!=null)Destroy(g);}
}
