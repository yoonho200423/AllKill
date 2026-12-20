using UnityEngine;
using UnityEngine.AI;

/// <summary>Read-only post-pose foot contact detection, gated by real grounded travel.</summary>
[DefaultExecutionOrder(500), DisallowMultipleComponent]
public sealed class CharacterFootstepAudio : MonoBehaviour
{
    public Animator animator;
    public AudioSource source;
    public AudioClip[] clips = System.Array.Empty<AudioClip>();
    [Range(0, 1)] public float volume = .45f;
    public bool spatial;
    [Min(.01f)] public float minDistance = 2, maxDistance = 15;
    [Min(.001f)] public float liftHeight = .055f, contactBand = .025f;
    [Min(.01f)] public float minimumSpeed = .1f, minimumStepTravel = .18f, minimumInterval = .16f;
    public int StepCount { get; private set; }
    public int LastFoot { get; private set; } = -1;
    public int LastStepFrame { get; private set; } = -1;
    public double LastStepTime { get; private set; }
    public float ActualSpeed { get; private set; }
    public float LastContactHeight { get; private set; }
    public int LastClipIndex { get; private set; } = -1;
    PlayerHealth player; EnemyHealth enemy; PlayerMovement movement;
    NavMeshAgent agent; CharacterController controller; StageManager stage;
    readonly Transform[] feet = new Transform[2];
    readonly float[] low = new float[2], previousHeight = new float[2];
    readonly bool[] lifted = new bool[2];
    Vector3 previousPosition; float travel; double nextStep; int clipIndex;

    void Awake()
    {
        player=GetComponent<PlayerHealth>(); enemy=GetComponent<EnemyHealth>();
        movement=GetComponent<PlayerMovement>(); controller=GetComponent<CharacterController>(); agent=GetComponent<NavMeshAgent>();
        stage=FindAnyObjectByType<StageManager>();
        if(animator==null)animator=GetComponentInChildren<Animator>();
        if(animator!=null&&animator.isHuman){feet[0]=animator.GetBoneTransform(HumanBodyBones.LeftFoot);feet[1]=animator.GetBoneTransform(HumanBodyBones.RightFoot);}
        // Separate serialized voice per character; never touches weapon or impact sources.
        if(source!=null){source.playOnAwake=false;source.loop=false;source.pitch=1;source.dopplerLevel=0;source.spatialBlend=spatial?1:0;source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=minDistance;source.maxDistance=maxDistance;source.volume=volume;}
        clipIndex=(int)((uint)GetEntityId().GetHashCode() % (uint)Mathf.Max(1,clips.Length));
    }
    void OnEnable(){previousPosition=transform.position;for(int i=0;i<2;i++)low[i]=float.PositiveInfinity;travel=0;nextStep=0;}
    void Quiet(){ActualSpeed=0;travel=0;lifted[0]=lifted[1]=false;if(source!=null&&source.isPlaying)source.Stop();}
    void LateUpdate()
    {
        Vector3 delta=Vector3.ProjectOnPlane(transform.position-previousPosition,Vector3.up);previousPosition=transform.position;
        float dt=Time.deltaTime;
        if(dt<=0||source==null||clips.Length==0||feet[0]==null||feet[1]==null||animator==null||!animator.enabled||
           (stage!=null&&!stage.IsPlaying)||(player!=null&&player.IsDead)||(enemy!=null&&enemy.IsDead)) {Quiet();return;}
        ActualSpeed=delta.magnitude/dt;
        bool grounded;
        if(controller!=null){grounded=controller.enabled&&controller.isGrounded&&movement!=null&&movement.isActiveAndEnabled;ActualSpeed=Mathf.Min(ActualSpeed,movement!=null?movement.HorizontalSpeed:0);}
        else {grounded=agent!=null&&agent.enabled&&agent.isOnNavMesh&&!agent.isStopped&&!agent.pathPending;ActualSpeed=grounded?Mathf.Min(ActualSpeed,Vector3.ProjectOnPlane(agent.velocity,Vector3.up).magnitude):0;}
        // Discard warps, stationary animation, blocked movement and airborne poses.
        if(!grounded||ActualSpeed<minimumSpeed||delta.magnitude>Mathf.Max(1,ActualSpeed*dt*2)){Quiet();return;}
        travel+=delta.magnitude;
        for(int i=0;i<2;i++) {
            float h=transform.InverseTransformPoint(feet[i].position).y;
            low[i]=Mathf.Min(low[i]+dt*.002f,h);
            if(h>low[i]+liftHeight)lifted[i]=true;
            bool contact=lifted[i]&&h<=low[i]+contactBand&&h<=previousHeight[i];
            previousHeight[i]=h;
            if(!contact)continue;
            lifted[i]=false;
            if(travel<minimumStepTravel||Time.timeAsDouble<nextStep)continue;
            int index=clipIndex;clipIndex=(clipIndex+1)%clips.Length;
            if(clips[index]==null)continue;
            source.volume=volume;GameSoundSettings.Register(source);source.PlayOneShot(clips[index]);
            travel=0;nextStep=Time.timeAsDouble+minimumInterval;StepCount++;LastFoot=i;LastClipIndex=index;
            LastStepFrame=Time.frameCount;LastStepTime=Time.timeAsDouble;LastContactHeight=h-low[i];
        }
    }
    void OnDisable(){Quiet();}
}
