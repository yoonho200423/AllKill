using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[DefaultExecutionOrder(600)]
public sealed class DeathContactProbe:MonoBehaviour
{
    EnemyHealth enemy;EnemyDeathAnimation death;SkinnedMeshRenderer skin;Mesh baked;int[] torso;double start;List<string> rows=new List<string>();bool record;
    public static string Run(){new GameObject("Temporary death contact probe").AddComponent<DeathContactProbe>();return "Started";}
    IEnumerator Start(){
        var stage=FindAnyObjectByType<StageManager>();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;enemy=stage.enemies[0];death=enemy.GetComponent<EnemyDeathAnimation>();skin=enemy.GetComponentInChildren<SkinnedMeshRenderer>();baked=new Mesh();
        yield return new WaitForSecondsRealtime(.3f);skin.BakeMesh(baked);var v=baked.vertices;torso=Enumerable.Range(0,v.Length).Where(i=>{var p=enemy.transform.InverseTransformPoint(skin.transform.TransformPoint(v[i]));return p.y>.65f&&p.y<1.4f&&Mathf.Abs(p.x)<.22f;}).ToArray();
        rows.Add("time,phase,hipsY,chestY,headY,leftShoulderY,rightShoulderY,torsoMinY,bodyClearance,gunClearance,lift");start=Time.timeAsDouble;record=true;enemy.TakeDamage(1000,enemy.transform.position,Vector3.forward);yield return new WaitForSecondsRealtime(.85f);record=false;File.WriteAllLines("DeathAudioEvidence/ContactFrames.csv",rows);File.WriteAllText("DeathAudioEvidence/ContactMeta.txt","Clip="+death.deathClip.name+" length="+death.deathClip.length+" torsoVertices="+torso.Length+" origin="+enemy.transform.position);Destroy(baked);Destroy(gameObject);
    }
    float Y(HumanBodyBones bone){var t=death.animator.GetBoneTransform(bone);return t?t.position.y-(enemy.transform.position.y-.05f):float.NaN;}
    void LateUpdate(){if(!record)return;skin.BakeMesh(baked);var v=baked.vertices;float min=float.PositiveInfinity;foreach(var i in torso)min=Mathf.Min(min,skin.transform.TransformPoint(v[i]).y-(enemy.transform.position.y-.05f));double t=Time.timeAsDouble-start;rows.Add(t+","+t/death.deathClip.length+","+Y(HumanBodyBones.Hips)+","+Y(HumanBodyBones.Chest)+","+Y(HumanBodyBones.Head)+","+Y(HumanBodyBones.LeftShoulder)+","+Y(HumanBodyBones.RightShoulder)+","+min+","+death.BodyClearance+","+death.GunClearance+","+death.VisualLift);}
}
