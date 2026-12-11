using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(310)]
public sealed class EnemyPistolAnimationCombat : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    readonly Dictionary<string,List<float>> errors = new Dictionary<string,List<float>>();
    readonly List<double> shotTimes = new List<double>();
    StageManager stage;
    EnemyAI ai;
    EnemyPistolPose pose;
    GameObject wall;
    bool observing = true;
    float shotMax, tracerMax, directionMax, oldMin=999, oldMax, postShotDrift;
    int shotSamples;
    public static string Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
        var go=new GameObject("Muzzle verification temporary");DontDestroyOnLoad(go);go.AddComponent<EnemyPistolAnimationCombat>();return "Started";
    }
    void Check(string name,bool ok,string detail="")
    {
        results.Add((ok?"PASS ":"FAIL ")+name+" "+detail);
        System.IO.File.WriteAllLines("Logs/EnemyPistolAnimation/CombatPlayMode.txt",results);
    }
    void Sample(string label,float metres)
    {
        if(!errors.TryGetValue(label,out var list))errors[label]=list=new List<float>();list.Add(metres*100);
    }
    void LateUpdate()
    {
        if(!observing||stage==null)return;
        foreach(var h in stage.enemies)
        {
            if(h==null)continue;
            var a=h.GetComponent<EnemyAI>();var p=h.GetComponent<EnemyPistolPose>();
            float d=Vector3.Distance(a.muzzle.position,p.visualMuzzle.position);
            string gait=p.animator.GetCurrentAnimatorStateInfo(0).IsName("Run")?"Run":p.animator.GetCurrentAnimatorStateInfo(0).IsName("Walk")?"Walk":"Idle";
            Sample(gait,d);Sample(a.State.ToString(),d);
            if(a.State==EnemyAI.AIState.Patrol&&h.GetComponent<NavMeshAgent>().desiredVelocity.sqrMagnitude>.01f&&Vector3.Angle(h.transform.forward,h.GetComponent<NavMeshAgent>().desiredVelocity)>3)Sample("Patrol turn",d);
            float old=Vector3.Distance(a.legacyMuzzle.position,p.visualMuzzle.position);oldMin=Mathf.Min(oldMin,old);oldMax=Mathf.Max(oldMax,old);
            if(a.LastShotFrame==Time.frameCount)
            {
                Sample("Actual shot after all LateUpdate",Vector3.Distance(a.LastShotOrigin,p.visualMuzzle.position));
                if(a.tracer.enabled)postShotDrift=Mathf.Max(postShotDrift,Vector3.Distance(a.tracer.GetPosition(0),p.visualMuzzle.position));
            }
            else if(a.tracer.enabled)postShotDrift=Mathf.Max(postShotDrift,Vector3.Distance(a.tracer.GetPosition(0),p.visualMuzzle.position));
        }
    }
    void Subscribe(EnemyAI a)
    {
        a.ShotFired+=t=>{
            shotTimes.Add(t);shotSamples++;
            var p=a.GetComponent<EnemyPistolPose>();
            shotMax=Mathf.Max(shotMax,Vector3.Distance(a.LastShotOrigin,p.visualMuzzle.position));
            Sample("Shot event",Vector3.Distance(a.LastShotOrigin,p.visualMuzzle.position));
            if(a.tracer.enabled)
            {
                tracerMax=Mathf.Max(tracerMax,Vector3.Distance(a.tracer.GetPosition(0),a.LastShotOrigin));
                var delta=a.tracer.GetPosition(1)-a.tracer.GetPosition(0);
                if(delta.sqrMagnitude>.000001f)directionMax=Mathf.Max(directionMax,Vector3.Angle(delta,a.LastShotDirection));
            }
        };
    }
    void MovePlayer(Vector3 p)
    {
        var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();
    }
    void Place(float distance,float rotation=0)
    {
        foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;
        var nav=ai.GetComponent<NavMeshAgent>();if(!nav.enabled)nav.enabled=true;
        nav.Warp(new Vector3(-28,.05f,-35));ai.transform.rotation=Quaternion.Euler(0,rotation,0);
        MovePlayer(new Vector3(-28,.05f,-35+distance));
        ai.enabled=true;Physics.SyncTransforms();
    }
    IEnumerator Until(Func<bool> predicate,float seconds)
    {
        float end=Time.realtimeSinceStartup+seconds;
        while(!predicate()&&Time.realtimeSinceStartup<end)yield return null;
    }
    GameObject Box(Vector3 position,Vector3 size)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name="Muzzle cover fixture temporary";g.transform.position=position;g.transform.localScale=size;Physics.SyncTransforms();return g;
    }
    IEnumerator Single(string label,float distance,float rotation=0)
    {
        Place(distance,rotation);int before=ai.TotalShots;float hp=stage.player.CurrentHealth;int reactions=ai.GetComponent<EnemyPistolAnimation>().AnimationStarts;
        yield return Until(()=>ai.TotalShots>before,3);
        yield return new WaitForEndOfFrame();
        Check(label,ai.TotalShots==before+1&&stage.player.CurrentHealth==hp-10&&ai.GetComponent<EnemyPistolAnimation>().AnimationStarts==reactions+1,$"rootDistance={Vector3.Distance(ai.transform.position,stage.player.transform.position):F6}, HP={hp}->{stage.player.CurrentHealth}");
        ai.enabled=false;
    }
    IEnumerator Cover(string name,int kind,float distance=6)
    {
        Place(distance);int before=ai.TotalShots;float hp=stage.player.CurrentHealth;int reactions=ai.GetComponent<EnemyPistolAnimation>().AnimationStarts;
        var inject=ai.gameObject.AddComponent<PistolAnimationCoverInjection>();inject.kind=kind;
        yield return Until(()=>ai.TotalShots>before,3);
        yield return new WaitForEndOfFrame();
        bool fired=ai.TotalShots>before;
        bool isolated=kind==0?inject.newBlocked:kind==1?!inject.newBlocked&&inject.legacyAllowed:kind==2?inject.newBlocked&&inject.legacyAllowed:!inject.newBlocked&&!inject.legacyAllowed;
        Check(name,fired&&stage.player.CurrentHealth==hp&&isolated&&ai.GetComponent<EnemyPistolAnimation>().AnimationStarts==reactions+(kind==1?1:0), $"shotAttempt={fired}, HP={hp}->{stage.player.CurrentHealth}, isolatedGate={isolated}, fixture={inject.detail}");
        ai.enabled=false;Destroy(inject.wall);Destroy(inject);yield return null;
    }
    IEnumerator Start()
    {
        stage=FindAnyObjectByType<StageManager>();
        ai=stage.enemies.First(h=>h.name=="Enemy_A1").GetComponent<EnemyAI>();pose=ai.GetComponent<EnemyPistolPose>();Subscribe(ai);
        MovePlayer(new Vector3(0,.05f,-42));
        Check("Seven aligned prefab instances",stage.enemies.Length==7&&stage.enemies.All(h=>h.GetComponent<EnemyAI>().muzzle==h.GetComponent<EnemyPistolPose>().visualMuzzle&&h.GetComponent<EnemyAI>().legacyMuzzle==h.transform.Find("Muzzle")&&h.GetComponents<EnemyShotAfterPose>().Length==1));
        Check("Unchanged stats, colliders, Animator",stage.enemies.All(h=>{var s=h.stats;return s.attackRange==8&&s.attackInterval==1&&s.attackDamage==10&&s.maxHealth==100&&s.patrolRadius==5&&s.fieldOfView==50&&s.moveSpeed==3&&s.patrolSpeed==1.5f&&s.detectionRange==15&&h.GetComponentsInChildren<Collider>(true).Length==1&&h.GetComponentsInChildren<Animator>().Length==1;}));
        var starts=stage.enemies.Select(h=>h.transform.position).ToArray();
        yield return new WaitForSeconds(6);
        Check("All seven patrol with NavMesh",stage.enemies.Select((h,i)=>Vector3.Distance(h.transform.position,starts[i])>.1f&&h.GetComponent<NavMeshAgent>().isOnNavMesh).All(x=>x));
        Place(14);
        yield return Until(()=>ai.State==EnemyAI.AIState.Chase&&pose.animator.GetCurrentAnimatorStateInfo(0).IsName("Run"),5);
        Check("Detection and actual Run chase",ai.Target==stage.player&&ai.State==EnemyAI.AIState.Chase&&pose.animator.GetCurrentAnimatorStateInfo(0).IsName("Run"));
        yield return Until(()=>ai.State==EnemyAI.AIState.Attack,6);
        yield return new WaitForEndOfFrame();Sample("Before first shot",Vector3.Distance(ai.muzzle.position,pose.visualMuzzle.position));
        int initial=ai.TotalShots;float initialHP=stage.player.CurrentHealth;shotTimes.Clear();
        yield return Until(()=>ai.TotalShots>=initial+3,5);
        yield return new WaitForEndOfFrame();
        var intervals=shotTimes.Zip(shotTimes.Skip(1),(x,y)=>y-x).ToArray();
        Check("Three natural attacks: cadence and damage",ai.TotalShots==initial+3&&stage.player.CurrentHealth==initialHP-30&&intervals.Length==2&&intervals.All(x=>x>=.999&&x<1.1),$"intervals={string.Join(",",intervals.Select(x=>x.ToString("F6")))}, HP={initialHP}->{stage.player.CurrentHealth}");
        yield return new WaitForSeconds(.12f);
        Check("Tracer hides after 0.06-second lifetime",!ai.tracer.enabled);
        ai.enabled=false;
        yield return Single("Close range 1m: own body and pistol do not block",1);
        yield return Single("Close range 0.85m contact preserves old hit",.85f);
        yield return Single("Close range 0.90m contact preserves old hit",.90f);
        yield return Single("Close range 0.95m near-contact preserves old hit",.95f);
        yield return Single("8m root range boundary",8);
        yield return Single("Turning immediately before attack",6,20);
        // Range gate is tested with the real Update but navigation disabled so it cannot walk into range.
        Place(8.05f);var agent=ai.GetComponent<NavMeshAgent>();agent.isStopped=true;
        int atRange=ai.TotalShots;float hpRange=stage.player.CurrentHealth;
        var hold=ai.gameObject.AddComponent<PistolAnimationRangeHold>();hold.position=ai.transform.position;
        yield return new WaitForSeconds(1.3f);
        Check("Outside 8m cannot shoot or recoil",ai.TotalShots==atRange&&stage.player.CurrentHealth==hpRange&&!ai.GetComponent<EnemyPistolAnimation>().IsRecoiling,$"distance={Vector3.Distance(ai.transform.position,stage.player.transform.position):F6}");
        ai.enabled=false;Destroy(hold);yield return null;
        yield return Cover("Muzzle embedded in wall blocks damage",0);
        yield return Cover("Wall directly ahead of muzzle blocks damage",1);
        yield return Cover("Body-to-muzzle obstruction blocks protruding barrel",2);
        yield return Cover("Legacy-only cover remains safe",3);
        yield return Cover("Player contact does not bypass overlapping wall",0,.9f);
        Place(6);float hpWall=stage.player.CurrentHealth;int shotsWall=ai.TotalShots;
        wall=Box(ai.transform.position+new Vector3(0,1.5f,3),new Vector3(4,3,.2f));
        yield return new WaitForSeconds(1.4f);
        Check("Player behind wall: existing LOS prevents attacks",stage.player.CurrentHealth==hpWall&&ai.TotalShots==shotsWall);
        ai.enabled=false;Destroy(wall);yield return null;
        // Lethal damage must be delivered by the actual aligned enemy shot.
        Place(6);stage.player.TakeDamage(stage.player.CurrentHealth-10,stage.player.transform.position,Vector3.forward);
        yield return Until(()=>stage.State==StageManager.StageState.PlayerDead,3);
        Check("Lethal enemy shot enters GAME OVER and hides every tracer immediately",stage.player.IsDead&&stage.State==StageManager.StageState.PlayerDead&&stage.enemies.All(h=>!h.GetComponent<EnemyAI>().tracer.enabled));
        int lethalShots=ai.TotalShots;
        yield return new WaitForSeconds(2);
        Check("C-2: zero tracers or extra attacks 2 seconds after GAME OVER",stage.enemies.All(h=>!h.GetComponent<EnemyAI>().tracer.enabled)&&ai.TotalShots==lethalShots);
        stage.RestartStage();yield return Until(()=>FindAnyObjectByType<StageManager>()!=stage,8);yield return null;
        stage=FindAnyObjectByType<StageManager>();
        Check("Restart restores 7 models, sockets, finalizers, HP and AI",stage.State==StageManager.StageState.Fighting&&stage.RemainingEnemies==7&&stage.enemies.All(h=>h.CurrentHealth==100&&h.GetComponent<EnemyAI>().enabled&&h.GetComponents<EnemyShotAfterPose>().Length==1&&h.GetComponent<EnemyAI>().muzzle==h.GetComponent<EnemyPistolPose>().visualMuzzle));
        ai=stage.enemies.First(h=>h.name=="Enemy_A1").GetComponent<EnemyAI>();pose=ai.GetComponent<EnemyPistolPose>();Subscribe(ai);
        yield return Single("Restart actual attack and tracer restore",6);
        Sample("Restart",Vector3.Distance(ai.muzzle.position,pose.visualMuzzle.position));
        // Cancel a scheduled shot in the same frame, between AI Update and its finalizer.
        Place(6);float deathHP=stage.player.CurrentHealth;int deathShots=ai.TotalShots;
        var cancel=ai.gameObject.AddComponent<PistolAnimationCoverInjection>();cancel.kind=4;
        yield return Until(()=>ai.GetComponent<EnemyHealth>().IsDead,3);
        yield return new WaitForSeconds(1.2f);
        Check("Death cancels same-frame pending shot and hides tracer",ai.GetComponent<EnemyHealth>().IsDead&&ai.TotalShots==deathShots&&stage.player.CurrentHealth==deathHP&&!ai.tracer.enabled&&ai.State==EnemyAI.AIState.Dead&&stage.RemainingEnemies==6);
        Sample("Death",Vector3.Distance(ai.muzzle.position,pose.visualMuzzle.position));
        Destroy(cancel);
        foreach(var h in stage.enemies)if(!h.IsDead)h.TakeDamage(1000,h.transform.position,Vector3.forward);
        Check("Existing all-dead goal gate",stage.IsGoalReady&&stage.RemainingEnemies==0);
        stage.RequestGoalEntry(stage.goal,stage.player);yield return new WaitForEndOfFrame();yield return null;
        Check("Existing clear condition",stage.IsCleared);
        Check("Same-frame final muzzle and actual ray origin",shotSamples>=10&&shotMax==0,$"samples={shotSamples}, maxCm={shotMax*100:F8}");
        Check("Tracer origin and ray direction agree",tracerMax==0&&directionMax<.05f,$"originMaxCm={tracerMax*100:F8}, angleMaxDeg={directionMax:F8}");
        Check("Idle Walk Run and turns sampled",new[]{"Idle","Walk","Run","Patrol turn","Chase","Before first shot","Actual shot after all LateUpdate","Restart","Death"}.All(k=>errors.ContainsKey(k)));
        Check("All origin samples within 2cm",errors.Values.SelectMany(x=>x).All(x=>x<=2));
        System.IO.File.WriteAllText("Logs/EnemyPistolAnimation/CombatMetrics.json",Newtonsoft.Json.JsonConvert.SerializeObject(new {states=errors.Select(p=>new {state=p.Key,count=p.Value.Count,maxCm=p.Value.Max(),meanCm=p.Value.Average()}),shotSamples,shotMaxCm=shotMax*100,tracerMaxCm=tracerMax*100,directionMaxDegrees=directionMax,oldMinCm=oldMin*100,oldMaxCm=oldMax*100,postShotDriftCm=postShotDrift*100},Newtonsoft.Json.Formatting.Indented));
        observing=false;Check("Completed",true);
    }
}

[DefaultExecutionOrder(250)]
public sealed class PistolAnimationCoverInjection:MonoBehaviour
{
    public int kind;public GameObject wall;public string detail;public bool newBlocked,legacyAllowed;
    void LateUpdate()
    {
        var ai=GetComponent<EnemyAI>();
        if((int)typeof(EnemyAI).GetField("pendingShotFrame",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(ai)!=Time.frameCount)return;
        enabled=false;
        if(kind==4){GetComponent<EnemyHealth>().TakeDamage(1000,transform.position,Vector3.forward);return;}
        var origin=ai.muzzle.position;var direction=(ai.Target.AimPosition-origin).normalized;
        var anchor=transform.position+Vector3.up*1.2f;
        Vector3 pos=kind==0?origin:kind==1?origin+direction*.12f:kind==2?Vector3.Lerp(anchor,origin,.7f):ai.legacyMuzzle.position;
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Late muzzle cover fixture temporary";wall.transform.position=pos;wall.transform.localScale=Vector3.one*(kind==0?.06f:.035f);
        Physics.SyncTransforms();
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        newBlocked=(bool)typeof(EnemyAI).GetMethod("OriginBlocked",flags).Invoke(ai,new object[]{origin,true});
        legacyAllowed=(bool)typeof(EnemyAI).GetMethod("LegacyShotAllowed",flags).Invoke(ai,null);
        detail=$"kind={kind},newBlocked={newBlocked},legacyAllowed={legacyAllowed},pos={pos:F6},muzzle={origin:F6}";
    }
}
[DefaultExecutionOrder(200)]
public sealed class PistolAnimationRangeHold:MonoBehaviour
{
    public Vector3 position;
    void Update(){GetComponent<NavMeshAgent>().Warp(position);}
}
