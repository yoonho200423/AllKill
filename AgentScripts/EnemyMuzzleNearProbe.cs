using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

public sealed class EnemyMuzzleNearProbe:MonoBehaviour
{
    public static string Run(){new GameObject("Near muzzle probe temporary").AddComponent<EnemyMuzzleNearProbe>();return "Started";}
    IEnumerator Start()
    {
        var stage=FindAnyObjectByType<StageManager>();var ai=stage.enemies.First(h=>h.name=="Enemy_A1").GetComponent<EnemyAI>();
        ai.enabled=false;
        ai.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(new Vector3(-28,.05f,-35));ai.transform.rotation=Quaternion.identity;
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var oldMethod=typeof(EnemyAI).GetMethod("LegacyShotAllowed",flags);var blockedMethod=typeof(EnemyAI).GetMethod("OriginBlocked",flags);
        var rows=new List<object>();
        foreach(float d in new[]{.7f,.75f,.8f,.85f,.9f,.95f,1f,1.1f,1.2f})
        {
            var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=ai.transform.position+Vector3.forward*d;cc.enabled=true;Physics.SyncTransforms();
            yield return new WaitForEndOfFrame();
            bool oldAllowed=(bool)oldMethod.Invoke(ai,null),newBlocked=(bool)blockedMethod.Invoke(ai,new object[]{ai.muzzle.position,true});
            bool contact=(bool)typeof(EnemyAI).GetMethod("TargetTouchesOrigin",flags).Invoke(ai,new object[]{ai.muzzle.position});
            var hits=Physics.RaycastAll(ai.muzzle.position,(stage.player.AimPosition-ai.muzzle.position).normalized,8,ai.Stats.obstructionMask,QueryTriggerInteraction.Ignore).Where(h=>!h.transform.IsChildOf(ai.transform)).OrderBy(h=>h.distance).ToArray();
            bool newHit=hits.Length>0&&hits[0].collider.GetComponentInParent<PlayerHealth>()==stage.player;
            rows.Add(new{distance=d,oldAllowed,newBlocked,newHit,contact,compatible=!oldAllowed||(!newBlocked&&(newHit||contact))});
        }
        System.IO.File.WriteAllText("Logs/EnemyMuzzle/NearProbe.json",Newtonsoft.Json.JsonConvert.SerializeObject(rows,Newtonsoft.Json.Formatting.Indented));
    }
}
