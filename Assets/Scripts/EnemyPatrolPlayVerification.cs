#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

public sealed class EnemyPatrolPlayVerification : MonoBehaviour
{
    private readonly List<string> results = new List<string>();
    private readonly List<GameObject> temporary = new List<GameObject>();
    private readonly List<EnemyStats> statsCopies = new List<EnemyStats>();
    private PlayerMovement player;
    private GameObject authored;
    private bool complete;
    private void Check(string name, bool passed, string detail = "") => results.Add($"{(passed ? "PASS" : "FAIL")} {name}: {detail}");
    private float Distance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a-b,Vector3.up).magnitude;
    private IEnumerator Wait(float seconds) { var end=Time.time+seconds; while(Time.time<end) yield return null; }
    private void MovePlayer(Vector3 position)
    {
        var cc=player.GetComponent<CharacterController>(); cc.enabled=false; player.transform.position=position; cc.enabled=true; Physics.SyncTransforms();
    }
    private EnemyAI Spawn(string name, Vector3 position)
    {
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab");
        var go=Instantiate(prefab,position,Quaternion.identity); go.name=name; temporary.Add(go);
        var health=go.GetComponent<EnemyHealth>(); var stats=Instantiate(health.stats); statsCopies.Add(stats); health.stats=stats;
        var ai=go.GetComponent<EnemyAI>(); ai.player=player.GetComponent<PlayerHealth>(); stats.attackDamage=0;
        return ai;
    }
    private GameObject Box(string name, Vector3 position, Vector3 scale, Transform parent=null)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.position=position; go.transform.localScale=scale;
        if(parent!=null) go.transform.SetParent(parent,true); else temporary.Add(go);
        return go;
    }
    private IEnumerator Start()
    {
        player=FindAnyObjectByType<PlayerMovement>(); authored=GameObject.Find("Stage01_Enemies");
        MovePlayer(new Vector3(0,.3f,-42));
        var enemies=authored.GetComponentsInChildren<EnemyAI>();
        Check("Authored stats 50deg 15m 5m 1.5mps 1sec",enemies.Length==3 && enemies[0].Stats.fieldOfView==50 && enemies[0].Stats.detectionRange==15 && enemies[0].Stats.patrolRadius==5 && enemies[0].Stats.patrolSpeed==1.5f && enemies[0].Stats.patrolWait==1);
        var maxRadius=0f; var maxSpeed=0f; var pathInside=true; var waitOk=true;
        var arrivals=new int[enemies.Length]; var selected=new int[enemies.Length];
        var waitStart=new float[enemies.Length]; var waitPosition=new Vector3[enemies.Length];
        var measuredWaits=0;
        for(int i=0;i<enemies.Length;i++) arrivals[i]=enemies[i].PatrolArrivals;
        var end=Time.time+18;
        while(Time.time<end)
        {
            for(int i=0;i<enemies.Length;i++)
            {
                var ai=enemies[i]; var agent=ai.GetComponent<NavMeshAgent>();
                maxRadius=Mathf.Max(maxRadius,Distance(ai.transform.position,ai.PatrolCenter)); maxSpeed=Mathf.Max(maxSpeed,agent.velocity.magnitude);
                if(agent.hasPath)
                    foreach(var corner in agent.path.corners) pathInside &= Distance(corner,ai.PatrolCenter)<=5.01f;
                if(ai.PatrolArrivals>arrivals[i])
                {
                    arrivals[i]=ai.PatrolArrivals; waitStart[i]=Time.time; waitPosition[i]=ai.transform.position; selected[i]=ai.PatrolPathSelections;
                }
                if(waitStart[i]>0)
                {
                    if(ai.PatrolPathSelections>selected[i]) {waitOk &= Time.time-waitStart[i]>=.98f; measuredWaits++; waitStart[i]=0;}
                    else waitOk &= Distance(ai.transform.position,waitPosition[i])<.08f;
                }
            }
            yield return null;
        }
        Check("All authored enemies patrol within 5m",maxRadius<=5.01f && System.Array.TrueForAll(enemies,e=>e.PatrolArrivals>0),$"maxRadius={maxRadius:F3}");
        Check("Patrol speed and paths remain bounded",maxSpeed<=1.55f && maxSpeed>1 && pathInside,$"maxSpeed={maxSpeed:F3}");
        Check("Arrivals wait one second before next leg",waitOk && measuredWaits>=3,$"measured={measuredWaits}");
        authored.SetActive(false);
        var home=new Vector3(-28,.05f,-35);
        var aiTest=Spawn("Patrol vision verification",home);
        aiTest.Stats.patrolSpeed=0; aiTest.Stats.moveSpeed=0; aiTest.Stats.rotationSpeed=0;
        var display=aiTest.GetComponent<EnemyVisionDisplay>();
        for(int side=-1;side<=1;side+=2)
        {
            MovePlayer(home+(Quaternion.Euler(0,side*25,0)*Vector3.forward)*10);
            yield return Wait(.2f);
            Check($"Boundary {side*25}deg included",aiTest.HasLineOfSight);
            MovePlayer(home+(Quaternion.Euler(0,side*25.2f,0)*Vector3.forward)*10);
            yield return Wait(.2f);
            Check($"Outside {side*25.2f}deg excluded",!aiTest.HasLineOfSight);
        }
        MovePlayer(home+Vector3.forward*14.9f); yield return Wait(.2f);
        Check("Inside 15m detected",aiTest.HasLineOfSight);
        MovePlayer(home+Vector3.forward*15.1f); yield return Wait(.2f);
        Check("Outside 15m excluded",!aiTest.HasLineOfSight);
        MovePlayer(home-Vector3.forward*6); yield return Wait(.2f);
        Check("Rear player excluded",!aiTest.HasLineOfSight);
        MovePlayer(home+Vector3.forward*6); yield return Wait(.2f);
        Check("Front player detected and sector red",aiTest.HasLineOfSight && display.DisplayColor.g<.3f);
        var wall=Box("Patrol vision wall",home+new Vector3(0,2,3),new Vector3(5,4,.4f)); Physics.SyncTransforms();
        yield return Wait(.2f);
        Check("Wall blocks sight and sector becomes yellow",!aiTest.HasLineOfSight && display.DisplayColor.g>.7f);
        wall.SetActive(false); Physics.SyncTransforms();
        var mesh=display.DisplayMesh.vertices;
        Check("Mesh uses total 50deg",Mathf.Abs(Vector3.Angle(Vector3.ProjectOnPlane(mesh[1],Vector3.up),Vector3.ProjectOnPlane(mesh[mesh.Length-1],Vector3.up))-50)<.1f);
        aiTest.transform.rotation=Quaternion.Euler(0,90,0); yield return Wait(.2f);
        var center=display.DisplayMesh.vertices[display.segments/2+1];
        Check("Mesh follows actual enemy rotation",Vector3.Angle(display.DisplayRenderer.transform.TransformDirection(Vector3.ProjectOnPlane(center,Vector3.up)),Vector3.right)<.1f);
        aiTest.gameObject.SetActive(false);
        MovePlayer(new Vector3(0,.3f,-42));
        var hunter=Spawn("Patrol interruption verification",home); hunter.Stats.rotationSpeed=0;
        yield return Wait(.4f);
        var choices=hunter.PatrolPathSelections;
        MovePlayer(hunter.transform.position+hunter.transform.forward*12);
        yield return Wait(.2f);
        Check("Moving patrol immediately switches to Chase",hunter.State==EnemyAI.AIState.Chase && hunter.Target!=null && hunter.PatrolPathSelections==choices && hunter.GetComponent<NavMeshAgent>().speed==3);
        hunter.Stats.rotationSpeed=360;
        end=Time.time+5;
        while(Distance(hunter.transform.position,home)<6 && Time.time<end)
        {
            MovePlayer(hunter.transform.position+Vector3.forward*12);
            yield return null;
        }
        Check("Chase may leave patrol zone",Distance(hunter.transform.position,home)>5);
        MovePlayer(new Vector3(0,.3f,-42));
        yield return Wait(.25f);
        Check("Loss keeps existing last-position chase",!hunter.HasLineOfSight && hunter.Target!=null && hunter.State==EnemyAI.AIState.Chase);
        end=Time.time+15;
        while(hunter.State!=EnemyAI.AIState.Return && Time.time<end) yield return null;
        Check("Arrival and search expiry switch to Return",hunter.State==EnemyAI.AIState.Return && hunter.Target==null);
        choices=hunter.PatrolPathSelections;
        end=Time.time+20;
        while((hunter.State!=EnemyAI.AIState.Patrol || hunter.PatrolPathSelections==choices) && Time.time<end) yield return null;
        Check("Returns to original center then resumes patrol",hunter.State==EnemyAI.AIState.Patrol && hunter.PatrolPathSelections>choices && Distance(hunter.transform.position,home)<.5f && hunter.PatrolCenter==home);
        hunter.GetComponent<NavMeshAgent>().Warp(home+Vector3.right*7);
        yield return Wait(.15f);
        Check("Externally displaced idle enemy returns safely",hunter.State==EnemyAI.AIState.Return && hunter.PatrolCenter==home);
        hunter.gameObject.SetActive(false);

        var islandRoot=new GameObject("Patrol disconnected islands"); temporary.Add(islandRoot);
        Box("Tiny island",new Vector3(500,-.5f,500),new Vector3(1.8f,1,1.8f),islandRoot.transform);
        Box("Disconnected candidate island",new Vector3(503.6f,-.5f,500),new Vector3(1.8f,1,1.8f),islandRoot.transform);
        Physics.SyncTransforms();
        var surface=islandRoot.AddComponent<NavMeshSurface>(); surface.collectObjects=CollectObjects.Children;
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders; surface.overrideVoxelSize=true; surface.voxelSize=.05f; surface.minRegionArea=0;
        surface.BuildNavMesh();
        var boxed=Spawn("Patrol no complete path verification",new Vector3(500,.05f,500));
        yield return Wait(2.3f);
        var isolatedPath=new NavMeshPath();
        var completePath=NavMesh.CalculatePath(new Vector3(500,.05f,500),new Vector3(503.6f,.05f,500),NavMesh.AllAreas,isolatedPath) && isolatedPath.status==NavMeshPathStatus.PathComplete;
        Check("Disconnected destinations rejected with bounded retries",boxed.GetComponent<NavMeshAgent>().isOnNavMesh && !completePath && boxed.PatrolPathSelections==0 && boxed.LastPatrolSearchAttempts==8 && boxed.State==EnemyAI.AIState.Patrol,$"attempts={boxed.LastPatrolSearchAttempts}, paths={boxed.PatrolPathSelections}");
        var off=Spawn("Patrol offmesh verification",new Vector3(1000,0,1000)); yield return Wait(1.2f);
        Check("Offmesh spawn waits without errors",!off.GetComponent<NavMeshAgent>().enabled && off.State==EnemyAI.AIState.Patrol);
        MovePlayer(new Vector3(25,.05f,-40));
        var crowdCenter=new Vector3(-5,.05f,-32);
        var a=Spawn("Patrol overlapping A",crowdCenter); var b=Spawn("Patrol overlapping B",crowdCenter);
        end=Time.time+7; var crowdMax=0f; var separateGoals=false;
        while(Time.time<end)
        {
            crowdMax=Mathf.Max(crowdMax,Distance(a.transform.position,crowdCenter),Distance(b.transform.position,crowdCenter));
            separateGoals |= a.PatrolPathSelections>0 && b.PatrolPathSelections>0 && Distance(a.PatrolDestination,b.PatrolDestination)>.3f;
            yield return null;
        }
        Check("Overlapping enemies patrol independently",separateGoals && crowdMax<=5.05f && Distance(a.transform.position,b.transform.position)>.4f,$"maxRadius={crowdMax:F2}, separation={Distance(a.transform.position,b.transform.position):F2}");
        a.GetComponent<EnemyHealth>().TakeDamage(100,a.transform.position,Vector3.forward);
        var deathPosition=a.transform.position; choices=a.PatrolPathSelections;
        yield return Wait(1.2f);
        Check("Death stops patrol and hides vision",a.State==EnemyAI.AIState.Dead && a.PatrolPathSelections==choices && Distance(deathPosition,a.transform.position)<.001f && !a.GetComponent<EnemyVisionDisplay>().IsVisible && !a.GetComponent<NavMeshAgent>().enabled);
        Check("Other enemy continues after peer death",b.State==EnemyAI.AIState.Patrol && !b.GetComponent<EnemyHealth>().IsDead);
        complete=true;
        System.IO.File.WriteAllLines("Logs/EnemyPatrolVerification.txt",results); Debug.Log(string.Join("\n",results));
        Cleanup();
    }
    private void Cleanup()
    {
        foreach(var go in temporary) if(go!=null) Destroy(go); temporary.Clear();
        foreach(var stats in statsCopies) if(stats!=null) Destroy(stats); statsCopies.Clear();
        if(authored!=null) authored.SetActive(true);
    }
    private void OnDestroy()
    {
        if(!complete && results.Count>0) {results.Add("BLOCKED Interrupted patrol verification.");System.IO.File.WriteAllLines("Logs/EnemyPatrolVerification.txt",results);}
        Cleanup();
    }
}
#endif
