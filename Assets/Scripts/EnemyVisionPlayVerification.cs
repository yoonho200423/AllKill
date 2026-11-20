#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class EnemyVisionPlayVerification : MonoBehaviour
{
    private readonly List<string> results = new List<string>();
    private PlayerMovement player;
    private EnemyAI enemy;
    private EnemyVisionDisplay display;
    private EnemyStats stats;
    private GameObject authoredEnemies, wall, trigger, childPlayer, ownCollider;
    private Mouse mouse;
    private bool complete;
    private Vector3 home = new Vector3(-28, .05f, -35);
    private void Check(string name, bool ok, string detail = "") => results.Add($"{(ok ? "PASS" : "FAIL")} {name}: {detail}");
    private IEnumerator Wait(float seconds) { var end=Time.time+seconds; while(Time.time<end) yield return null; }
    private void Move(Vector3 position)
    {
        var cc=player.GetComponent<CharacterController>(); cc.enabled=false; player.transform.position=position; cc.enabled=true; Physics.SyncTransforms();
    }
    private Vector3 Direction(float degrees) => Quaternion.Euler(0,degrees,0)*Vector3.forward;
    private GameObject Box(string name, Vector3 position, Vector3 scale)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.position=position; go.transform.localScale=scale; Physics.SyncTransforms(); return go;
    }
    private IEnumerator Capture(string path)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(path);
        yield return new WaitForEndOfFrame();
        yield return Wait(.1f);
    }
    private IEnumerator Start()
    {
        Check("Production TestTargets removed",FindObjectsByType<TargetHealth>().Length==0);
        Check("Player and seven real enemies retained",FindObjectsByType<PlayerMovement>().Length==1 && FindObjectsByType<EnemyAI>().Length==7);
        player=FindAnyObjectByType<PlayerMovement>();
        authoredEnemies=GameObject.Find("Stage01_Enemies"); authoredEnemies.SetActive(false);
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab");
        enemy=Instantiate(prefab,home,Quaternion.identity).GetComponent<EnemyAI>();
        stats=Instantiate(enemy.Stats); enemy.GetComponent<EnemyHealth>().stats=stats;
        stats.patrolRadius=0; stats.patrolSpeed=0; stats.moveSpeed=0; stats.rotationSpeed=0; stats.attackDamage=0;
        enemy.player=player.GetComponent<PlayerHealth>(); display=enemy.GetComponent<EnemyVisionDisplay>();
        Move(home-Vector3.forward*5); yield return Wait(.25f);
        Check("Behind player not detected",enemy.InDetectionRange && !enemy.InViewAngle && !enemy.HasLineOfSight && enemy.Target==null);
        Check("Patrol sector yellow and visible",display.IsVisible && display.DisplayColor.g>.7f && display.DisplayColor.r>.9f);
        Check("Sector has no physics or navigation components",display.DisplayRenderer.GetComponents<Collider>().Length==0 && display.DisplayRenderer.GetComponent<NavMeshObstacle>()==null && display.DisplayRenderer.gameObject.layer==2);
        Move(home+Vector3.forward*16); yield return Wait(.2f);
        Check("Outside 15m not detected",!enemy.InDetectionRange && !enemy.HasLineOfSight);
        Move(home+Direction(26)*10); yield return Wait(.2f);
        Check("Outside half-angle not detected",!enemy.InViewAngle && !enemy.HasLineOfSight);
        Move(home+Direction(24)*10); yield return Wait(.2f);
        Check("Inside half-angle detected",enemy.InViewAngle && enemy.HasLineOfSight);
        Move(home+Direction(25)*10); yield return Wait(.2f);
        Check("25 degree boundary included",enemy.HasLineOfSight);
        Move(home+Vector3.forward*6); yield return Wait(.2f);
        Check("Front detected and red",enemy.HasLineOfSight && display.DisplayColor.r>.9f && display.DisplayColor.g<.3f);
        wall=Box("Vision test wall",home+new Vector3(0,2,3),new Vector3(5,4,.4f));
        yield return Wait(.2f);
        var centerVertex=display.DisplayMesh.vertices[display.segments/2+1];
        Check("Wall blocks detection and clips footprint",!enemy.HasLineOfSight && centerVertex.z<3, $"extent={centerVertex.z:F2}");
        Check("Occluded memory is yellow",enemy.Target!=null && display.DisplayColor.g>.7f);
        wall.SetActive(false); Physics.SyncTransforms();
        trigger=Box("Vision trigger",home+new Vector3(0,1.2f,3),Vector3.one);
        trigger.GetComponent<Collider>().isTrigger=true;
        yield return Wait(.2f);
        Check("Triggers ignored",enemy.HasLineOfSight);
        trigger.SetActive(false);
        ownCollider=Box("Vision own child",home+new Vector3(0,1.2f,1),Vector3.one*.5f);
        ownCollider.transform.SetParent(enemy.transform,true);
        yield return Wait(.2f);
        Check("Own child collider ignored",enemy.HasLineOfSight);
        ownCollider.SetActive(false);
        childPlayer=new GameObject("Player child collider verification"); childPlayer.transform.SetParent(player.transform,false);
        childPlayer.transform.localPosition=Vector3.up;
        childPlayer.AddComponent<BoxCollider>().size=Vector3.one*.6f;
        player.GetComponent<CharacterController>().enabled=false; Physics.SyncTransforms();
        yield return Wait(.2f);
        Check("Player child collider recognized",enemy.HasLineOfSight);
        player.GetComponent<CharacterController>().enabled=true; childPlayer.SetActive(false);
        stats.fieldOfView=60; stats.detectionRange=10;
        Move(home+Direction(35)*8); yield return Wait(.2f);
        var vertices=display.DisplayMesh.vertices;
        float maxRadius=0; foreach(var v in vertices) maxRadius=Mathf.Max(maxRadius,new Vector2(v.x,v.z).magnitude);
        Check("Live stats change detection and mesh",!enemy.InViewAngle && Mathf.Abs(maxRadius-10)<.05f && Mathf.Abs(Vector3.Angle(Vector3.forward,Vector3.ProjectOnPlane(vertices[1],Vector3.up))-30)<.1f);
        stats.fieldOfView=50; stats.detectionRange=15;
        enemy.transform.rotation=Quaternion.Euler(0,90,0);
        Move(home+Vector3.right*6); yield return Wait(.2f);
        centerVertex=display.DisplayMesh.vertices[display.segments/2+1];
        var centerDirection=display.DisplayRenderer.transform.TransformDirection(centerVertex-Vector3.up*display.groundOffset);
        Check("Rotated enemy rotates sector and detection",enemy.HasLineOfSight && Vector3.Angle(centerDirection,Vector3.right)<.1f);
        enemy.GetComponent<NavMeshAgent>().Warp(home+Vector3.forward);
        yield return Wait(.2f);
        Check("Sector follows translation",Vector3.Distance(display.DisplayRenderer.transform.position,enemy.transform.position)<.001f);
        display.showVision=false; yield return null; yield return null;
        Check("Inspector visibility switch",!display.IsVisible);
        display.showVision=true; display.opacity=.4f; yield return null; yield return null;
        Check("Inspector opacity switch",display.IsVisible && Mathf.Approximately(display.DisplayColor.a,.4f));
        display.opacity=.25f;
        enemy.GetComponent<NavMeshAgent>().Warp(home); enemy.transform.rotation=Quaternion.identity;
        Move(home+Vector3.forward*6); yield return Wait(.2f);
        var shots=enemy.TotalShots;
        Move(home-Vector3.forward*5); yield return Wait(.2f);
        Check("Losing cone preserves last-position memory",!enemy.HasLineOfSight && enemy.Target!=null && enemy.State==EnemyAI.AIState.Chase);
        yield return Wait(1.1f);
        Check("No attacks outside cone",enemy.TotalShots==shots);
        yield return Wait(2.1f);
        Check("Immobile pursuit safety timeout clears target",enemy.Target==null && (enemy.State==EnemyAI.AIState.Patrol || enemy.State==EnemyAI.AIState.Return));
        stats.moveSpeed=3; stats.rotationSpeed=360;
        Move(home+Vector3.forward*12);
        var start=enemy.transform.position; yield return Wait(.6f);
        Check("Cone acquisition chases with NavMesh",enemy.State==EnemyAI.AIState.Chase && Vector3.Distance(start,enemy.transform.position)>.5f);
        Move(enemy.transform.position+Vector3.forward*6); stats.attackDamage=10;
        var hp=enemy.player.CurrentHealth;
        yield return Wait(1.4f);
        Check("Cone acquisition attacks and damages",enemy.State==EnemyAI.AIState.Attack && enemy.GetComponent<NavMeshAgent>().isStopped && enemy.player.CurrentHealth==hp-10);
        stats.patrolRadius=0; stats.patrolSpeed=0; stats.moveSpeed=0; stats.rotationSpeed=0; stats.attackDamage=0;
        enemy.GetComponent<NavMeshAgent>().Warp(home); enemy.transform.rotation=Quaternion.identity;
        Move(home+Vector3.forward*6); yield return Wait(.2f);
        System.IO.Directory.CreateDirectory("Screenshots");
        yield return Capture("Screenshots/AllKill_EnemyVision_Top_Detected.png");
        Move(home-Vector3.forward*3); yield return Wait(.2f);
        yield return Capture("Screenshots/AllKill_EnemyVision_Top_Idle.png");
        mouse=InputSystem.AddDevice<Mouse>();
        if(player.cameraRig.CursorReleased)
        {
            InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
            yield return Wait(.05f); InputSystem.QueueStateEvent(mouse,new MouseState()); yield return Wait(.05f);
        }
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right)); yield return Wait(.1f);
        InputSystem.QueueStateEvent(mouse,new MouseState()); yield return Wait(.1f);
        Check("Sector renderer remains enabled in shoulder view",player.cameraRig.IsShoulderView && display.IsVisible);
        yield return Capture("Screenshots/AllKill_EnemyVision_Shoulder.png");
        enemy.GetComponent<EnemyHealth>().TakeDamage(100,home,Vector3.forward);
        yield return null; yield return null;
        Check("Death hides sector",enemy.State==EnemyAI.AIState.Dead && !display.IsVisible);
        complete=true; System.IO.File.WriteAllLines("Logs/EnemyVisionVerification.txt",results); Debug.Log(string.Join("\n",results));
        Cleanup();
    }
    private void Cleanup()
    {
        if(mouse!=null) {InputSystem.RemoveDevice(mouse);mouse=null;}
        if(enemy!=null) Destroy(enemy.gameObject);
        if(stats!=null) Destroy(stats);
        if(wall!=null) Destroy(wall);
        if(trigger!=null) Destroy(trigger);
        if(childPlayer!=null) Destroy(childPlayer);
        if(authoredEnemies!=null) authoredEnemies.SetActive(true);
    }
    private void OnDestroy()
    {
        if(!complete && results.Count>0) {results.Add("BLOCKED Interrupted verification.");System.IO.File.WriteAllLines("Logs/EnemyVisionVerification.txt",results);}
        Cleanup();
    }
}
#endif
