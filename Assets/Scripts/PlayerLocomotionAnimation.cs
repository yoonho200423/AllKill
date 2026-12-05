using UnityEngine;

// Presentation only: never writes the player/model transforms or movement inputs.
[DefaultExecutionOrder(100), DisallowMultipleComponent]
public sealed class PlayerLocomotionAnimation : MonoBehaviour
{
    public Animator animator;
    PlayerMovement movement;
    PlayerHealth health;
    Vector3 previousPosition;
    static readonly int Speed = Animator.StringToHash("Speed");
    static readonly int MoveX = Animator.StringToHash("MoveX");
    static readonly int MoveZ = Animator.StringToHash("MoveZ");
    static readonly int WalkRate = Animator.StringToHash("WalkRate");
    static readonly int RunRate = Animator.StringToHash("RunRate");
    public Vector3 LocalVelocity { get; private set; }

    void Awake()
    {
        movement=GetComponent<PlayerMovement>(); health=GetComponent<PlayerHealth>();
        if(animator==null)animator=GetComponentInChildren<Animator>();
        if(animator!=null)animator.applyRootMotion=false;
    }
    void OnEnable()
    {
        previousPosition=transform.position;
        if(health!=null)health.died.AddListener(Freeze);
        if(animator!=null)animator.speed=1;
    }
    void Update()
    {
        var displacement=Vector3.ProjectOnPlane(transform.position-previousPosition,Vector3.up);
        previousPosition=transform.position;
        if(animator==null||animator.runtimeAnimatorController==null)return;
        if(movement==null||!movement.isActiveAndEnabled||(health!=null&&health.IsDead)){Freeze();return;}
        animator.speed=1;
        var velocity=Time.deltaTime>0?displacement/Time.deltaTime:Vector3.zero;
        // Ignore teleports; visible cadence must follow the movement system's speed.
        velocity=Vector3.ClampMagnitude(velocity,movement.HorizontalSpeed);
        LocalVelocity=transform.InverseTransformDirection(velocity);
        var speed=velocity.magnitude;
        var direction=speed>.05f?LocalVelocity/speed:Vector3.zero;
        animator.SetFloat(Speed,speed);
        animator.SetFloat(MoveX,direction.x);
        animator.SetFloat(MoveZ,direction.z);
        animator.SetFloat(WalkRate,Mathf.Max(.05f,speed/4f));
        animator.SetFloat(RunRate,Mathf.Max(.05f,speed/6.5f));
    }
    void Freeze(){LocalVelocity=Vector3.zero;if(animator!=null)animator.speed=0;}
    void OnDisable(){if(health!=null)health.died.RemoveListener(Freeze);Freeze();}
}
