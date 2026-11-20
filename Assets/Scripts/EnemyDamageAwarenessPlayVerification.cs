#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class EnemyDamageAwarenessPlayVerification : MonoBehaviour
{
    private readonly List<string> results = new List<string>();
    private readonly List<GameObject> temporary = new List<GameObject>();
    private readonly List<EnemyStats> copies = new List<EnemyStats>();
    private PlayerMovement movement;
    private PlayerHealth player;
    private PlayerWeapon weapon;
    private GameObject authored;
    private Mouse mouse;
    private Keyboard keyboard;
    private bool finished;
    private void Check(string label, bool ok, string detail = "") => results.Add($"{(ok ? "PASS" : "FAIL")} {label}: {detail}");
    private IEnumerator Wait(float time) { var end=Time.time+time; while(Time.time<end) yield return null; }
    private void Move(Vector3 position)
    {
        var cc=player.GetComponent<CharacterController>();
        cc.enabled=false; player.transform.position=position; cc.enabled=true; Physics.SyncTransforms();
    }
    private EnemyAI Spawn(Vector3 position)
    {
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab");
        var go=Instantiate(prefab,position,Quaternion.identity); temporary.Add(go);
        var ai=go.GetComponent<EnemyAI>(); ai.player=player;
        var stats=Instantiate(ai.Stats); copies.Add(stats); go.GetComponent<EnemyHealth>().stats=stats;
        stats.patrolSpeed=0; stats.moveSpeed=0; stats.rotationSpeed=0;
        return ai;
    }
    private void Hit(EnemyAI ai, float damage=10, Transform attacker=null, Vector3? snapshot=null)
    {
        ai.GetComponent<EnemyHealth>().TakeDamage(new DamageInfo(attacker!=null?attacker:player.transform,damage,ai.transform.position+Vector3.up,Vector3.forward,snapshot??player.transform.position));
    }
    private void Pointer(Vector2 point,bool fire=false)
    {
        var state=new MouseState {position=point};
        if(fire) state=state.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(mouse,state);
    }
    private IEnumerator FireAt(EnemyAI ai)
    {
        yield return Wait(.35f);
        var camera=movement.cameraRig.GetComponent<Camera>();
        var point=(Vector2)camera.WorldToScreenPoint(ai.GetComponentInChildren<Collider>().bounds.center);
        if(movement.cameraRig.CursorReleased) {Pointer(point,true);yield return Wait(.05f);Pointer(point);yield return Wait(.1f);}
        Pointer(point);yield return Wait(.6f);
        Pointer(point,true);yield return Wait(.06f);Pointer(point);yield return Wait(.08f);
    }
    private IEnumerator Start()
    {
        movement=FindAnyObjectByType<PlayerMovement>(); player=movement.GetComponent<PlayerHealth>(); weapon=movement.GetComponent<PlayerWeapon>();
        authored=GameObject.Find("Stage01_Enemies"); authored.SetActive(false);
        mouse=InputSystem.AddDevice<Mouse>();keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        Move(new Vector3(-28,.05f,-40));
        var enemy=Spawn(new Vector3(-28,.05f,-30));
        var peer=Spawn(new Vector3(-24,.05f,-30));
        enemy.Stats.patrolSpeed=1.5f;
        yield return Wait(.4f);
        Check("Ordinary patrol starts without rear detection",enemy.State==EnemyAI.AIState.Patrol && enemy.PatrolPathSelections>0 && enemy.Target==null);
        enemy.Stats.patrolSpeed=0;
        var agent=enemy.GetComponent<NavMeshAgent>(); agent.ResetPath();agent.Warp(new Vector3(-28,.05f,-30));
        enemy.transform.rotation=Quaternion.identity;Physics.SyncTransforms();
        DamageInfo received=default; var events=0;
        enemy.GetComponent<EnemyHealth>().SurvivedDamage += info=>{received=info;events++;};
        var shots=weapon.TotalShots;
        yield return FireAt(enemy);
        Check("Real rear PlayerWeapon hit applies exactly 10 via child collider",weapon.TotalShots==shots+1 && enemy.GetComponent<EnemyHealth>().CurrentHealth==90 && weapon.LastShot.collider!=null && weapon.LastShot.collider.transform.IsChildOf(enemy.transform),$"shots={weapon.TotalShots-shots}, hp={enemy.GetComponent<EnemyHealth>().CurrentHealth}");
        Check("Damage metadata carries player amount hit point and shot position",events==1 && received.Attacker==player.transform && received.Amount==10 && received.Point==weapon.LastShot.end && Vector3.Distance(received.AttackerPosition,player.transform.position)<.1f);
        Check("Rear hit immediately interrupts Patrol into Chase",enemy.State==EnemyAI.AIState.Chase && enemy.Target==player && !enemy.HasLineOfSight && enemy.IsDamageAlerted);
        Check("Chase uses NavMesh destination at hit snapshot",agent.hasPath && Vector3.Distance(agent.destination,received.AttackerPosition)<.3f);
        var display=enemy.GetComponent<EnemyVisionDisplay>();
        Check("Hit awareness shows red without changing 50 degree 15m geometry",display.IsVisible && display.DisplayColor.g<.2f && enemy.Stats.fieldOfView==50 && enemy.Stats.detectionRange==15);
        Check("Other enemy receives no shared alert",peer.Target==null && !peer.IsDamageAlerted);
        var remembered=enemy.LastKnownPosition;
        Move(new Vector3(-25,.05f,-41));
        yield return Wait(.3f);
        Check("Occluded/outside-FOV player movement does not update memory",enemy.LastKnownPosition==remembered && !enemy.HasLineOfSight);
        var transitions=0;enemy.stateChanged.AddListener(()=>transitions++);
        Hit(enemy,10,snapshot:new Vector3(-27,.05f,-42));Hit(enemy,10,snapshot:new Vector3(-26,.05f,-42));
        Check("Repeated Chase hits update snapshot without duplicate state changes",transitions==0 && enemy.LastKnownPosition==new Vector3(-26,.05f,-42) && enemy.GetComponent<EnemyHealth>().CurrentHealth==70);
        Move(new Vector3(-28,.05f,-20));yield return Wait(.25f);
        Check("Normal vision reacquisition refreshes last known location",enemy.HasLineOfSight && Vector3.Distance(enemy.LastKnownPosition,player.transform.position)<.1f);
        Move(new Vector3(-28,.05f,-24));yield return Wait(.25f);
        var attackTransitions=transitions;
        Hit(enemy);
        Check("Visible in-range Attack remains Attack without state reset",enemy.State==EnemyAI.AIState.Attack && transitions==attackTransitions);

        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);temporary.Add(wall);
        wall.transform.position=new Vector3(-28,2,-27);wall.transform.localScale=new Vector3(8,4,.5f);Physics.SyncTransforms();
        Hit(enemy);
        Check("Hit behind cover enters Chase and records snapshot without granting LOS",enemy.State==EnemyAI.AIState.Chase && !enemy.HasLineOfSight);
        var hp=player.CurrentHealth;var attacks=enemy.TotalShots;remembered=enemy.LastKnownPosition;
        Move(new Vector3(-27,.05f,-24));
        yield return Wait(1.2f);
        Check("Cover prevents retaliation and live wall tracking",enemy.TotalShots==attacks && player.CurrentHealth==hp && enemy.LastKnownPosition==remembered);
        yield return Wait(2.1f);
        Check("Immobile pursuit exits through stuck safety timeout",enemy.Target==null && !enemy.IsDamageAlerted && (enemy.State==EnemyAI.AIState.Return || enemy.State==EnemyAI.AIState.Patrol));
        wall.SetActive(false);
        agent.Warp(new Vector3(-21,.05f,-30));Move(new Vector3(-28,.05f,-44));yield return Wait(.2f);
        Check("Displaced idle enemy enters Return",enemy.State==EnemyAI.AIState.Return);
        Hit(enemy);
        Check("Return hit immediately switches to Chase",enemy.State==EnemyAI.AIState.Chase && enemy.IsDamageAlerted);
        enemy.gameObject.SetActive(false);peer.gameObject.SetActive(false);

        var far=Spawn(new Vector3(-28,.05f,-24));yield return Wait(.2f);
        Check("Outside 15m remains undetected",!far.InDetectionRange && far.Target==null);
        shots=weapon.TotalShots;yield return FireAt(far);
        Check("Real hit beyond 15m triggers Chase",weapon.TotalShots==shots+1 && far.GetComponent<EnemyHealth>().CurrentHealth==90 && far.State==EnemyAI.AIState.Chase && far.IsDamageAlerted && Vector3.Distance(far.transform.position,player.transform.position)>15,$"hp={far.GetComponent<EnemyHealth>().CurrentHealth}, state={far.State}");
        var deaths=0;far.GetComponent<EnemyHealth>().died.AddListener(()=>deaths++);
        Hit(far,100);Hit(far,100);yield return null;
        Check("Lethal and post-death damage stop navigation and vision exactly once",deaths==1 && far.State==EnemyAI.AIState.Dead && far.Target==null && !far.IsDamageAlerted && !far.GetComponent<NavMeshAgent>().enabled && !far.GetComponent<EnemyVisionDisplay>().IsVisible);
        var lethal=Spawn(new Vector3(-24,.05f,-24));var chases=0;
        lethal.stateChanged.AddListener(()=>{if(lethal.State==EnemyAI.AIState.Chase)chases++;});
        Hit(lethal,100);
        Check("One-hit kill never starts Chase",lethal.State==EnemyAI.AIState.Dead && chases==0);

        var unknown=Spawn(new Vector3(-20,.05f,-24));yield return Wait(.2f);
        var unknownHealth=unknown.GetComponent<EnemyHealth>();
        unknownHealth.TakeDamage(10,Vector3.zero,Vector3.forward);
        var environment=new GameObject("Non-player source");temporary.Add(environment);
        Hit(unknown,10,environment.transform);
        Check("Legacy and non-player damage reduce health without player awareness",unknownHealth.CurrentHealth==80 && unknown.Target==null);
        unknownHealth.TakeDamage(new DamageInfo(null,10,Vector3.zero,Vector3.forward,player.transform.position));
        Hit(unknown,0);Hit(unknown,-1);Hit(unknown,float.NaN);
        Check("Null source and invalid amounts do not alert",unknownHealth.CurrentHealth==70 && unknown.Target==null);
        player.enabled=false;Hit(unknown);yield return Wait(.15f);
        Check("Inactive attacker cannot grant awareness",unknown.Target==null);
        player.enabled=true;Hit(unknown);player.enabled=false;yield return Wait(.15f);
        Check("Deactivating acquired player clears awareness",unknown.Target==null && !unknown.IsDamageAlerted);
        player.enabled=true;
        var offmesh=Spawn(new Vector3(1000,0,1000));Hit(offmesh);yield return Wait(.3f);
        Check("Offmesh hit remembers source safely without enabled agent",offmesh.State==EnemyAI.AIState.Chase && offmesh.IsDamageAlerted && !offmesh.GetComponent<NavMeshAgent>().enabled);
        var noPath=Spawn(new Vector3(-16,.05f,-24));Hit(noPath,snapshot:new Vector3(1000,0,1000));yield return Wait(.3f);
        Check("Unreachable snapshot safely stops NavMesh agent",noPath.Target==player && noPath.GetComponent<NavMeshAgent>().isStopped);
        player.TakeDamage(1000,player.transform.position,Vector3.zero);Hit(unknown);yield return Wait(.2f);
        Check("Dead attacker ignored and existing targets cleared",unknown.Target==null && noPath.Target==null && offmesh.Target==null);
        finished=true;
        System.IO.File.WriteAllLines("Logs/EnemyDamageAwarenessVerification.txt",results);
        Debug.Log(string.Join("\n",results));Cleanup();
    }
    private void Cleanup()
    {
        if(mouse!=null){InputSystem.RemoveDevice(mouse);mouse=null;}
        if(keyboard!=null){InputSystem.RemoveDevice(keyboard);keyboard=null;}
        foreach(var go in temporary)if(go!=null)Destroy(go);temporary.Clear();
        foreach(var stats in copies)if(stats!=null)Destroy(stats);copies.Clear();
        if(authored!=null)authored.SetActive(true);
    }
    private void OnDestroy()
    {
        if(!finished && results.Count>0){results.Add("BLOCKED Verification interrupted.");System.IO.File.WriteAllLines("Logs/EnemyDamageAwarenessVerification.txt",results);}
        Cleanup();
    }
}
#endif
