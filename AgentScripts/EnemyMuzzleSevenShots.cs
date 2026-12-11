using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(310)]
public sealed class EnemyMuzzleSevenShots:MonoBehaviour
{
    EnemyAI watched;
    float frameError = -1;
    int measuredFrame = -1;
    void LateUpdate()
    {
        if(watched!=null&&watched.LastShotFrame==Time.frameCount)
        {
            frameError=Vector3.Distance(watched.LastShotOrigin,watched.GetComponent<EnemyPistolPose>().visualMuzzle.position);
            measuredFrame=Time.frameCount;
        }
    }
    public static string Run(){var g=new GameObject("Seven muzzle shots temporary");DontDestroyOnLoad(g);g.AddComponent<EnemyMuzzleSevenShots>();return "Started";}
    void Capture(Camera cam)
    {
        var rt=new RenderTexture(1280,900,24);var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);var old=RenderTexture.active;
        try{cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();System.IO.File.WriteAllBytes("Logs/EnemyMuzzle/ActualShot.png",tex.EncodeToPNG());}
        finally{RenderTexture.active=old;cam.targetTexture=null;rt.Release();Destroy(rt);Destroy(tex);}
    }
    IEnumerator Start()
    {
        var stage=FindAnyObjectByType<StageManager>();
        if(stage.IsCleared||stage.State==StageManager.StageState.PlayerDead)
        {
            var old=stage;stage.RestartStage();while((stage=FindAnyObjectByType<StageManager>())==old)yield return null;yield return null;
        }
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        var results=new List<object>();
        var cameraObject=new GameObject("Muzzle inspection camera temporary");var cam=cameraObject.AddComponent<Camera>();cam.enabled=false;cam.fieldOfView=32;cam.nearClipPlane=.02f;
        int index=0;
        foreach(var h in stage.enemies)
        {
            var ai=h.GetComponent<EnemyAI>();var pose=h.GetComponent<EnemyPistolPose>();var nav=h.GetComponent<NavMeshAgent>();var original=h.transform.position;var originalRotation=h.transform.rotation;
            if(!nav.enabled)nav.enabled=true;nav.Warp(new Vector3(-28,.05f,-35));h.transform.rotation=Quaternion.identity;
            var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();
            cam.transform.position=h.transform.position+new Vector3(1.4f,1.7f,2.2f);cam.transform.LookAt(h.transform.position+new Vector3(0,1.25f,.35f));
            float hp=stage.player.CurrentHealth;int before=ai.TotalShots;bool captured=false;float eventError=-1,tracerError=-1;
            watched=ai;frameError=-1;measuredFrame=-1;
            Action<double> shot=t=>{eventError=Vector3.Distance(ai.LastShotOrigin,pose.visualMuzzle.position);tracerError=Vector3.Distance(ai.tracer.GetPosition(0),pose.visualMuzzle.position);if(index==0){Capture(cam);captured=true;}};
            ai.ShotFired+=shot;ai.enabled=true;
            float deadline=Time.realtimeSinceStartup+4;while(ai.TotalShots==before&&Time.realtimeSinceStartup<deadline)yield return null;
            yield return new WaitForEndOfFrame();
            results.Add(new{name=h.name,pass=ai.TotalShots==before+1&&stage.player.CurrentHealth==hp-10&&eventError==0&&tracerError==0&&frameError==0&&measuredFrame==ai.LastShotFrame,shots=ai.TotalShots-before,damage=hp-stage.player.CurrentHealth,eventErrorCm=eventError*100,tracerErrorCm=tracerError*100,finalPoseErrorCm=frameError*100,measuredFrame,shotFrame=ai.LastShotFrame,captured});
            ai.enabled=false;ai.ShotFired-=shot;nav.Warp(original);h.transform.rotation=originalRotation;index++;
        }
        Destroy(cameraObject);
        System.IO.File.WriteAllText("Logs/EnemyMuzzle/SevenShots.json",Newtonsoft.Json.JsonConvert.SerializeObject(results,Newtonsoft.Json.Formatting.Indented));
    }
}
