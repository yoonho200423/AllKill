using UnityEngine;
using UnityEngine.Events;

/// <summary>Death-only presentation. Sources survive AI/collider shutdown and result screens.</summary>
[DefaultExecutionOrder(450), DisallowMultipleComponent]
public sealed class CharacterDeathAudio : MonoBehaviour
{
    public AudioClip voiceClip, bodyImpactClip;
    public AudioSource voiceSource, bodyImpactSource;
    [Range(0,1)] public float voiceVolume=.65f, bodyImpactVolume=.45f;
    public bool spatialVoice=true;
    [Min(.01f)] public float minDistance=2, maxDistance=20;
    [Header("Measured HumanM@Death02 torso contact")]
    public EnemyDeathAnimation deathAnimation;
    public AnimationClip contactTimingClip;
    [Range(0,1), Tooltip("Measured torso first contact at ~0.204-0.207s; 0.31 of the 0.666667s clip. Recalibrate if replacing the animation.")]
    public float contactNormalizedTime=.31f;
    public Transform bodyContactBone;
    public UnityEvent bodyContact=new UnityEvent();
    public int VoicePlays { get; private set; }
    public int BodyImpactPlays { get; private set; }
    public int DeathFrame { get; private set; }=-1;
    public int BodyImpactFrame { get; private set; }=-1;
    public double DeathTime { get; private set; }
    public double BodyImpactTime { get; private set; }
    public Vector3 LastBodyContact { get; private set; }
    PlayerHealth player;EnemyHealth enemy;bool handled,pendingContact;float groundY;
    readonly RaycastHit[] groundHits=new RaycastHit[32];
    void Awake(){player=GetComponent<PlayerHealth>();enemy=GetComponent<EnemyHealth>();if(deathAnimation==null)deathAnimation=GetComponent<EnemyDeathAnimation>();Configure(voiceSource,voiceVolume,spatialVoice);Configure(bodyImpactSource,bodyImpactVolume,true);}
    void Configure(AudioSource source,float volume,bool spatial){if(source==null)return;source.playOnAwake=false;source.loop=false;source.volume=volume;source.spatialBlend=spatial?1:0;source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=Mathf.Max(.01f,minDistance);source.maxDistance=Mathf.Max(source.minDistance+.01f,maxDistance);source.pitch=1;source.dopplerLevel=0;}
    void OnEnable(){if(player!=null)player.died.AddListener(OnDeath);if(enemy!=null)enemy.died.AddListener(OnDeath);}
    void OnDisable(){if(player!=null)player.died.RemoveListener(OnDeath);if(enemy!=null)enemy.died.RemoveListener(OnDeath);pendingContact=false;}
    void OnDeath()
    {
        if(handled||!(player!=null?player.IsDead:enemy!=null&&enemy.IsDead))return;
        handled=true;DeathFrame=Time.frameCount;DeathTime=Time.timeAsDouble;
        if(voiceSource!=null&&voiceClip!=null){Configure(voiceSource,voiceVolume,spatialVoice);GameSoundSettings.Register(voiceSource);voiceSource.PlayOneShot(voiceClip);VoicePlays++;}
        pendingContact=enemy!=null&&deathAnimation!=null&&bodyImpactSource!=null&&bodyImpactClip!=null&&contactTimingClip!=null;
        if(!pendingContact)return;
        // Same ground selection as existing death presentation; this never decides bullet damage.
        groundY=transform.position.y-.05f;float best=float.NegativeInfinity;
        int count=Physics.RaycastNonAlloc(transform.position+Vector3.up*.5f,Vector3.down,groundHits,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<count;i++){var hit=groundHits[i];if(hit.normal.y<.5f||hit.point.y>transform.position.y+.15f||hit.collider.GetComponentInParent<EnemyHealth>()!=null||hit.collider.GetComponentInParent<PlayerHealth>()!=null)continue;best=Mathf.Max(best,hit.point.y);}
        if(!float.IsNegativeInfinity(best))groundY=best;
    }
    void LateUpdate()
    {
        if(!pendingContact)return;
        // A cancelled/changed animation never causes a delayed false impact or a second attempt.
        if(deathAnimation==null||!deathAnimation.isActiveAndEnabled||!deathAnimation.CanPlay||deathAnimation.deathClip!=contactTimingClip){pendingContact=false;return;}
        if(!deathAnimation.Started||Time.timeAsDouble-DeathTime<contactTimingClip.length*Mathf.Clamp01(contactNormalizedTime))return;
        pendingContact=false;
        Vector3 position=bodyContactBone!=null?bodyContactBone.position:transform.position;position.y=groundY;
        LastBodyContact=position;BodyImpactFrame=Time.frameCount;BodyImpactTime=Time.timeAsDouble;
        Configure(bodyImpactSource,bodyImpactVolume,true);bodyImpactSource.transform.position=position;
        bodyContact.Invoke();GameSoundSettings.Register(bodyImpactSource);bodyImpactSource.PlayOneShot(bodyImpactClip);BodyImpactPlays++;
    }
}
