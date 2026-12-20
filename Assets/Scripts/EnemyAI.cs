using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

[DisallowMultipleComponent, RequireComponent(typeof(NavMeshAgent), typeof(EnemyHealth))]
public sealed class EnemyAI : MonoBehaviour
{
    public enum AIState { Patrol = 0, Chase = 1, Attack = 2, Dead = 3, Return = 4 }
    public Transform muzzle;
    public Transform legacyMuzzle;
    public LineRenderer tracer;
    public PlayerHealth player;
    public UnityEvent attackPerformed = new UnityEvent();
    public UnityEvent stateChanged = new UnityEvent();
    public AIState State { get; private set; } = AIState.Patrol;
    public PlayerHealth Target { get; private set; }
    public bool InDetectionRange { get; private set; }
    public bool InViewAngle { get; private set; }
    public bool HasLineOfSight { get; private set; }
    public bool IsDamageAlerted { get; private set; }
    public Vector3 LastKnownPosition { get; private set; }
    public int TotalShots { get; private set; }
    public Vector3 LastShotOrigin { get; private set; }
    public Vector3 LastShotDirection { get; private set; }
    public int LastShotFrame { get; private set; } = -1;
    public event Action<double> ShotFired;
    // Unlike ShotFired (which also records blocked attempts), this is a discharged shot.
    public event Action<double> ShotDischarged;
    public event Action<double> FinishingShotDischarged;
    public PlayerWeapon.ShotRecord LastShot { get; private set; }
    public event Action AttackStopped;
    public EnemyStats Stats => health != null ? health.stats : GetComponent<EnemyHealth>().stats;
    private EnemyHealth health;
    private NavMeshAgent agent;
    private readonly RaycastHit[] hits = new RaycastHit[32];
    private readonly Collider[] overlaps = new Collider[16];
    private float nextSense, nextPath, nextBind, tracerEnd;
    private float pursuitStarted, searchStarted = -1, returnStarted, returnCooldown;
    private int chaseFailures, returnAttempts, bindFailures;
    public bool IsSearching => Target != null && searchStarted >= 0;
    public float SearchStartedAt => searchStarted;
    private const float MaxPursuitSeconds = 60;
    private double nextShot;
    private int pendingShotFrame = -1;
    private EnemyShotAfterPose shotAfterPose;
    private bool remembers;
    public Vector3 PatrolCenter { get; private set; }
    public Vector3 PatrolDestination { get; private set; }
    public int PatrolArrivals { get; private set; }
    public int PatrolPathSelections { get; private set; }
    public int LastPatrolSearchAttempts { get; private set; }
    public bool IsPatrolWaiting => State == AIState.Patrol && !patrolMoving && Time.time < nextPatrol;
    public float PatrolWaitUntil => nextPatrol;
    private NavMeshPath roamingPath;
    private readonly Vector3[] pathCorners = new Vector3[64];
    private System.Random patrolRandom;
    private bool patrolMoving, returning, returnMoving;
    private float nextPatrol, nextReturn, progressTime;
    private Vector3 progressPosition;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        shotAfterPose = GetComponent<EnemyShotAfterPose>();
        agent = GetComponent<NavMeshAgent>();
        agent.updateRotation = false;
        roamingPath = new NavMeshPath();
        PatrolCenter = transform.position;
        patrolRandom = new System.Random(GetEntityId().GetHashCode());
        nextSense = Time.time + .1f;
    }
    private void OnEnable()
    {
        health.died.AddListener(Die);
        health.SurvivedDamage += RecognizeAttacker;
        patrolMoving = returnMoving = false;
        nextPatrol = nextReturn = Time.time;
    }
    private void OnDisable()
    {
        pendingShotFrame = -1;
        AttackStopped?.Invoke();
        health.died.RemoveListener(Die);
        health.SurvivedDamage -= RecognizeAttacker;
        StopMoving();
        if (tracer != null) tracer.enabled = false;
    }
    private bool BindAgent()
    {
        if (agent.enabled && agent.isOnNavMesh) return true;
        if (Time.time < nextBind) return false;
        nextBind = Time.time + (++bindFailures >= 3 ? 10 : 1);
        agent.enabled = false;
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(transform.position, out var hit, Stats.spawnSampleRadius, filter)) return false;
        transform.position = hit.position;
        agent.enabled = true;
        bindFailures = 0;
        return agent.isOnNavMesh;
    }
    private void Update()
    {
        if (PauseMenu.IsPaused) return;
        if (tracer != null && Time.time >= tracerEnd) tracer.enabled = false;
        if (health.IsDead) { Die(); return; }
        if (Stats == null) { StopMoving(); return; }

        if (Time.time >= nextSense)
        {
            nextSense = Time.time + Mathf.Max(.05f, Stats.senseInterval);
            Sense();
        }
        if (Target != null && (!Target.isActiveAndEnabled || Target.IsDead)) ClearTarget();
        if (Target != null && !HasLineOfSight && Time.time - pursuitStarted >= MaxPursuitSeconds) ClearTarget();
        if (!BindAgent())
        {
            if (returning && Time.time - returnStarted > 3 * RetryDelay) SuspendReturn();
            ChangeState(Target != null ? AIState.Chase : returning ? AIState.Return : AIState.Patrol);
            return;
        }
        if (Target == null) { UpdateRoaming(); return; }
        agent.speed = Mathf.Max(0, Stats.moveSpeed);

        var distance = Vector3.Distance(transform.position, Target.transform.position);
        if (HasLineOfSight && WithinViewAngle(Target.transform.position) && distance <= Stats.attackRange)
        {
            StopMoving();
            if (State != AIState.Attack) nextShot = Math.Max(nextShot, Time.timeAsDouble + Mathf.Max(.05f, Stats.attackInterval));
            ChangeState(AIState.Attack);
            Face(Target.AimPosition);
            // Recheck visibility at shot time, independent of the sensing cadence.
            var planar = Vector3.ProjectOnPlane(Target.AimPosition - transform.position, Vector3.up);
            if (Vector3.Angle(transform.forward, planar) <= Stats.fireAlignment && Time.timeAsDouble >= nextShot)
            {
                nextShot = Time.timeAsDouble + Mathf.Max(.05f, Stats.attackInterval);
                pendingShotFrame = Time.frameCount;
            }
        }
        else
        {
            ChangeState(AIState.Chase);
            if (!HasLineOfSight && searchStarted >= 0)
            {
                StopMoving();
                if (Time.time - searchStarted >= Mathf.Max(0, Stats.memoryDuration)) ClearTarget();
                return;
            }
            if (Time.time >= nextPath) UpdateChasePath();
            if (Target == null) return;
            if (IsSearching) return;
            if (!HasLineOfSight && agent.hasPath && ReachedDestination())
            {
                searchStarted = Time.time;
                StopMoving();
                return;
            }
            if (!HasLineOfSight && IsStuck()) { ClearTarget(); return; }
            if (agent.desiredVelocity.sqrMagnitude > .001f) Face(transform.position + agent.desiredVelocity);
        }
    }
    private void LateUpdate()
    {
        // Legacy enemies without a pose finalizer still resolve in their own frame.
        if (shotAfterPose == null) ResolvePendingShot();
    }
    internal void ResolvePendingShot()
    {
        bool due = !PauseMenu.IsPaused && pendingShotFrame == Time.frameCount;
        pendingShotFrame = -1;
        if (!due || !isActiveAndEnabled || health.IsDead || Stats == null || State != AIState.Attack ||
            Target == null || Target.IsDead || !Target.isActiveAndEnabled ||
            Vector3.Distance(transform.position, Target.transform.position) > Stats.attackRange) return;
        var planar = Vector3.ProjectOnPlane(Target.AimPosition - transform.position, Vector3.up);
        if (Vector3.Angle(transform.forward, planar) <= Stats.fireAlignment) Shoot();
    }
    private static float PlanarDistance(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;
    private NavMeshQueryFilter NavigationFilter => new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
    private float RetryDelay => Mathf.Max(.1f, Stats.patrolRetryInterval);

    private void UpdateRoaming()
    {
        agent.speed = Mathf.Max(0, Stats.patrolSpeed);
        if (!returning && Time.time < returnCooldown) { ChangeState(AIState.Patrol); StopMoving(); return; }
        if (PlanarDistance(transform.position, PatrolCenter) > Mathf.Max(0, Stats.patrolRadius) && !returning)
            BeginReturn();
        if (returning) { UpdateReturn(); return; }
        ChangeState(AIState.Patrol);
        if (Stats.patrolRadius <= .05f || Stats.patrolSpeed <= 0)
        {
            patrolMoving = false; StopMoving(); return;
        }
        if (patrolMoving)
        {
            // Radius edits and crowd avoidance cannot leave an old out-of-zone route active.
            if (PlanarDistance(PatrolDestination, PatrolCenter) > Stats.patrolRadius ||
                PlanarDistance(transform.position, PatrolCenter) > Stats.patrolRadius)
            {
                BeginReturn(); return;
            }
            if (ReachedDestination())
            {
                StopMoving(); patrolMoving = false; PatrolArrivals++;
                nextPatrol = Time.time + Mathf.Max(0, Stats.patrolWait);
            }
            else if ((!agent.pathPending && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete)) || IsStuck())
            {
                StopMoving(); patrolMoving = false; nextPatrol = Time.time + RetryDelay;
            }
            else FaceTravel();
        }
        else if (Time.time >= nextPatrol)
        {
            if (!ChoosePatrolPoint()) nextPatrol = Time.time + RetryDelay;
        }
    }
    private bool ChoosePatrolPoint()
    {
        LastPatrolSearchAttempts = 0;
        // Leave clearance for the agent's local avoidance, not only its point center.
        var safeRadius = Mathf.Max(0, Stats.patrolRadius - agent.radius - .1f);
        if (safeRadius <= .1f) return false;
        var attempts = Mathf.Clamp(Stats.patrolSampleAttempts, 1, 16);
        for (int i = 0; i < attempts; i++)
        {
            LastPatrolSearchAttempts++;
            var angle = (float)patrolRandom.NextDouble() * Mathf.PI * 2;
            var radius = Mathf.Sqrt((float)patrolRandom.NextDouble()) * safeRadius;
            var sample = PatrolCenter + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
            if (!NavMesh.SamplePosition(sample, out var point, Mathf.Min(1, safeRadius), NavigationFilter)) continue;
            if (PlanarDistance(point.position, PatrolCenter) > safeRadius ||
                PlanarDistance(point.position, transform.position) < Mathf.Min(.75f, safeRadius * .5f)) continue;
            if (!agent.CalculatePath(point.position, roamingPath) || roamingPath.status != NavMeshPathStatus.PathComplete) continue;
            var count = roamingPath.GetCornersNonAlloc(pathCorners);
            if (count < 2 || count >= pathCorners.Length) continue;
            var inside = true;
            for (int j = 0; j < count; j++)
                if (PlanarDistance(pathCorners[j], PatrolCenter) > Stats.patrolRadius + .01f) { inside = false; break; }
            if (!inside) continue; // A destination inside the circle may still require an outside detour.
            if (!agent.SetPath(roamingPath)) continue;
            agent.stoppingDistance = .2f; agent.isStopped = false;
            PatrolDestination = point.position; patrolMoving = true; PatrolPathSelections++;
            ResetProgress(); return true;
        }
        StopMoving();
        return false; // Bounded work this frame; retry later instead of a busy loop.
    }
    private void BeginReturn()
    {
        StopMoving(); patrolMoving = false; returning = true; returnMoving = false;
        nextReturn = Time.time;
        returnAttempts = 0; returnStarted = Time.time;
        ChangeState(AIState.Return);
    }
    private void UpdateReturn()
    {
        ChangeState(AIState.Return);
        if (Time.time - returnStarted > 30) { SuspendReturn(); return; }
        if (returnMoving)
        {
            if (ReachedDestination())
            {
                StopMoving(); returnMoving = false; returning = false; nextPatrol = Time.time;
                ChangeState(AIState.Patrol);
                return;
            }
            if ((!agent.pathPending && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete)) || IsStuck())
            {
                StopMoving(); returnMoving = false; nextReturn = Time.time + RetryDelay;
            }
            else { FaceTravel(); return; }
        }
        if (Time.time < nextReturn) return;
        if (++returnAttempts > 3) { SuspendReturn(); return; }
        nextReturn = Time.time + RetryDelay;
        var radius = Mathf.Max(0, Stats.patrolRadius);
        // Try home, then bounded alternatives in the original patrol area.
        for (int i = 0; i < Mathf.Clamp(Stats.patrolSampleAttempts, 1, 16); i++)
        {
            var angle = (float)patrolRandom.NextDouble() * Mathf.PI * 2;
            var sample = i == 0 ? PatrolCenter : PatrolCenter + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius * .75f;
            if (!NavMesh.SamplePosition(sample, out var home, Mathf.Min(Stats.spawnSampleRadius, Mathf.Max(.1f, radius)), NavigationFilter) ||
                PlanarDistance(home.position, PatrolCenter) > radius) continue;
            if (!agent.CalculatePath(home.position, roamingPath) || roamingPath.status != NavMeshPathStatus.PathComplete) continue;
            if (Vector3.Distance(transform.position, home.position) <= .3f)
            {
                returning = false; nextPatrol = Time.time; ChangeState(AIState.Patrol); return;
            }
            if (!agent.SetPath(roamingPath)) continue;
            agent.stoppingDistance = .2f; agent.isStopped = false; returnMoving = true;
            ResetProgress(); return;
        }
        StopMoving();
    }
    private void SuspendReturn()
    {
        StopMoving(); returning = returnMoving = patrolMoving = false;
        returnCooldown = Time.time + 10;
        nextPatrol = returnCooldown;
        ChangeState(AIState.Patrol);
    }
    private bool ReachedDestination() => !agent.pathPending &&
        agent.pathStatus == NavMeshPathStatus.PathComplete && agent.remainingDistance <= agent.stoppingDistance + .05f;
    private void FaceTravel()
    {
        if (agent.desiredVelocity.sqrMagnitude > .001f) Face(transform.position + agent.desiredVelocity);
    }
    private void ResetProgress() { progressPosition = transform.position; progressTime = Time.time; }
    private bool IsStuck()
    {
        if ((transform.position - progressPosition).sqrMagnitude > .01f) ResetProgress();
        return Time.time - progressTime > Mathf.Max(.5f, Stats.patrolStuckTimeout);
    }
    private void RecognizeAttacker(DamageInfo damage)
    {
        if (!isActiveAndEnabled || health.IsDead || Stats == null || damage.Attacker == null) return;
        var attacker = damage.Attacker.GetComponentInParent<PlayerHealth>();
        var position = damage.AttackerPosition;
        if (attacker == null || !attacker.isActiveAndEnabled || attacker.IsDead ||
            !float.IsFinite(position.x) || !float.IsFinite(position.y) || !float.IsFinite(position.z)) return;

        // Damage grants memory, not sight. Hidden targets never supply live destinations.
        var keepAttack = State == AIState.Attack && Target == attacker &&
            WithinViewAngle(attacker.transform.position) &&
            Vector3.Distance(transform.position, attacker.transform.position) <= Mathf.Min(Stats.attackRange, Stats.detectionRange) &&
            Visible(attacker);
        if (State == AIState.Patrol || State == AIState.Return) StopMoving();
        patrolMoving = returning = returnMoving = false;
        Target = attacker;
        LastKnownPosition = position;
        pursuitStarted = Time.time; searchStarted = -1; chaseFailures = 0;
        ResetProgress();
        // Discard the old perception sample immediately; the next scan is fresh.
        InDetectionRange = Vector3.Distance(transform.position, attacker.transform.position) <= Stats.detectionRange;
        InViewAngle = InDetectionRange && WithinViewAngle(attacker.transform.position);
        nextSense = Time.time + Mathf.Max(.05f, Stats.senseInterval);
        remembers = true;
        IsDamageAlerted = true;
        HasLineOfSight = keepAttack;
        if (keepAttack) return; // Keep the existing attack cadence.
        ChangeState(AIState.Chase); // No event/state reset when already chasing.
        nextPath = 0;
        if (BindAgent()) UpdateChasePath();
    }
    private void UpdateChasePath()
    {
        nextPath = Time.time + Mathf.Max(.05f, Stats.pathInterval);
        agent.speed = Mathf.Max(0, Stats.moveSpeed);
        agent.stoppingDistance = .25f;
        if (NavMesh.SamplePosition(LastKnownPosition, out var goal, 2, NavigationFilter) &&
            agent.CalculatePath(goal.position, roamingPath) && roamingPath.status == NavMeshPathStatus.PathComplete &&
            agent.SetPath(roamingPath))
        {
            agent.isStopped = false;
            chaseFailures = 0;
            if (!HasLineOfSight && Vector3.Distance(transform.position, goal.position) <= agent.stoppingDistance + .05f)
            {
                searchStarted = Time.time;
                StopMoving();
            }
        }
        else
        {
            StopMoving();
            if (++chaseFailures >= 3) ClearTarget();
        }
    }
    private void Sense()
    {
        var candidate = player != null ? player : PlayerHealth.Active;
        InDetectionRange = candidate != null && candidate.isActiveAndEnabled && !candidate.IsDead &&
            (candidate.transform.position - transform.position).sqrMagnitude <= Stats.detectionRange * Stats.detectionRange;
        InViewAngle = InDetectionRange && WithinViewAngle(candidate.transform.position);
        HasLineOfSight = InViewAngle && Visible(candidate);
        if (HasLineOfSight)
        {
            if (Target == null)
            {
                StopMoving(); patrolMoving = returning = returnMoving = false; nextPath = 0;
            }
            Target = candidate;
            LastKnownPosition = candidate.transform.position;
            pursuitStarted = Time.time; searchStarted = -1; chaseFailures = 0;
            ResetProgress();
            remembers = true;
        }
        else if (Target != null && (!Target.isActiveAndEnabled || Target.IsDead || !remembers))
            ClearTarget();
    }
    public bool WithinViewAngle(Vector3 position)
    {
        if (Stats == null) return false;
        var planar = Vector3.ProjectOnPlane(position - transform.position, Vector3.up);
        if (planar.sqrMagnitude < .000001f) return true;
        var forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        return Vector3.Dot(forward, planar.normalized) >= Mathf.Cos(Mathf.Clamp(Stats.fieldOfView, 0, 360) * .5f * Mathf.Deg2Rad) - .000001f;
    }
    public float VisionFootprintDistance(Vector3 direction, float distance)
    {
        // Conservative ground footprint: sample at eye and standard player aim height.
        // Player colliders do not cut holes in their own warning display.
        var result = distance;
        if (Cast(transform.position + Vector3.up * 1.4f, direction, distance, out var eyeHit, true)) result = Mathf.Min(result, eyeHit.distance);
        if (Cast(transform.position + Vector3.up, direction, distance, out var lowHit, true)) result = Mathf.Min(result, lowHit.distance);
        return Mathf.Max(0, result - (result < distance ? .04f : 0));
    }
    private bool Visible(PlayerHealth candidate)
    {
        var origin = transform.position + Vector3.up * 1.4f;
        var delta = candidate.AimPosition - origin;
        return Cast(origin, delta.normalized, delta.magnitude + .05f, out var hit) &&
            hit.collider.GetComponentInParent<PlayerHealth>() == candidate;
    }
    private void ClearTarget()
    {
        Target = null; remembers = false; HasLineOfSight = false; IsDamageAlerted = false;
        searchStarted = -1;
        BeginReturn();
    }
    private void Face(Vector3 point)
    {
        var delta = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
        if (delta.sqrMagnitude > .0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), Stats.rotationSpeed * Time.deltaTime);
    }
    private bool Cast(Vector3 origin, Vector3 direction, float distance, out RaycastHit result, bool ignorePlayer = false)
    {
        result = default;
        var count = Physics.RaycastNonAlloc(origin, direction, hits, distance, Stats.obstructionMask, QueryTriggerInteraction.Ignore);
        var buffer = hits;
        if (count == hits.Length)
        {
            buffer = Physics.RaycastAll(origin, direction, distance, Stats.obstructionMask, QueryTriggerInteraction.Ignore);
            count = buffer.Length;
        }
        var nearest = float.PositiveInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = buffer[i];
            if (ignorePlayer && hit.collider.GetComponentInParent<PlayerHealth>() != null) continue;
            if (hit.collider.transform.IsChildOf(transform) || hit.distance >= nearest) continue;
            result = hit; nearest = hit.distance;
        }
        return !float.IsPositiveInfinity(nearest);
    }
    private bool OriginBlocked(Vector3 origin, bool allowTargetContact = false)
    {
        var count = Physics.OverlapSphereNonAlloc(origin, .03f, overlaps, Stats.obstructionMask, QueryTriggerInteraction.Ignore);
        if (count == overlaps.Length) return true;
        for (int i = 0; i < count; i++)
            if (!overlaps[i].transform.IsChildOf(transform) &&
                !(allowTargetContact && overlaps[i].GetComponentInParent<PlayerHealth>() == Target)) return true;
        var anchor = transform.position + Vector3.up * 1.2f;
        var delta = origin - anchor;
        return delta.sqrMagnitude > .0001f && Cast(anchor, delta.normalized, delta.magnitude, out _, allowTargetContact);
    }
    private bool TargetTouchesOrigin(Vector3 origin)
    {
        // Rays can miss when the barrel enters the CharacterController's contact skin.
        // Use the existing 3cm muzzle volume, only after legacy-hit and wall guards.
        var count = Physics.OverlapSphereNonAlloc(origin, .03f, overlaps, Stats.obstructionMask, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
            if (overlaps[i].GetComponentInParent<PlayerHealth>() == Target) return true;
        return false;
    }
    private bool LegacyShotAllowed()
    {
        if (legacyMuzzle == null || legacyMuzzle == muzzle) return true;
        var origin = legacyMuzzle.position;
        if (OriginBlocked(origin)) return false;
        return Cast(origin, (Target.AimPosition - origin).normalized, Stats.attackRange, out var hit) &&
            hit.collider.GetComponentInParent<PlayerHealth>() == Target;
    }
    private void Shoot()
    {
        if (Target == null || Target.IsDead || !Target.isActiveAndEnabled || !WithinViewAngle(Target.transform.position) ||
            Vector3.Distance(transform.position, Target.transform.position) > Stats.detectionRange || !Visible(Target)) return;
        var origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1.2f;
        var direction = (Target.AimPosition - origin).normalized;
        var end = origin + direction * Stats.attackRange;
        var record = new PlayerWeapon.ShotRecord { origin = origin, direction = direction, scheduledTime = Time.timeAsDouble };
        var targetHealthBefore = Target.CurrentHealth;
        var shotTarget = Target;
        // Both gates are conservative: moving the barrel must not open formerly safe cover.
        // A blocked body-to-barrel path is not a backwards shot from the barrel to the body.
        bool aligned = legacyMuzzle != null && legacyMuzzle != muzzle;
        bool blocked = OriginBlocked(origin, aligned) || !LegacyShotAllowed();
        LastShotOrigin = origin;
        LastShotDirection = direction;
        LastShotFrame = Time.frameCount;
        if (blocked) end = origin;
        else if (aligned && TargetTouchesOrigin(origin))
        {
            end = origin; // Contact hit: no artificial backwards or through-body tracer.
            Target.TakeDamage(Stats.attackDamage, origin, direction);
        }
        else if (Cast(origin, direction, Stats.attackRange, out var hit))
        {
            end = hit.point;
            record.collider = hit.collider;
            record.normal = hit.normal;
            record.hasSurfaceHit = true;
            if (hit.collider.GetComponentInParent<PlayerHealth>() == Target)
                Target.TakeDamage(Stats.attackDamage, hit.point, direction);
        }
        record.end = end;
        record.damageApplied = shotTarget.CurrentHealth < targetHealthBefore;
        LastShot = record;
        TotalShots++;
        Debug.DrawRay(origin, end - origin, Color.red, .15f);
        // Lethal damage can synchronously disable this AI via StageManager.
        if (isActiveAndEnabled && tracer != null) { tracer.SetPosition(0, origin); tracer.SetPosition(1, end); tracer.enabled = !blocked && (end - origin).sqrMagnitude > .00000001f; tracerEnd = Time.time + .06f; }
        attackPerformed.Invoke();
        ShotFired?.Invoke(Time.timeAsDouble);
        if (!blocked && !health.IsDead)
        {
            if (isActiveAndEnabled) ShotDischarged?.Invoke(Time.timeAsDouble);
            // A killing shot ends the stage and disables this AI first; presentation still needs it.
            else if (record.damageApplied && shotTarget.IsDead) FinishingShotDischarged?.Invoke(Time.timeAsDouble);
        }
    }
    private void StopMoving()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh) { if (agent.hasPath || agent.pathPending) agent.ResetPath(); agent.isStopped = true; }
    }
    private void ChangeState(AIState state)
    {
        if (State == state) return;
        State = state; stateChanged.Invoke();
    }
    private void Die()
    {
        pendingShotFrame = -1;
        if (State == AIState.Dead) return;
        StopMoving();
        agent.enabled = false;
        Target = null; IsDamageAlerted = false; HasLineOfSight = false; InDetectionRange = false; InViewAngle = false; remembers = false;
        if (tracer != null) tracer.enabled = false;
        patrolMoving = returning = returnMoving = false;
        ChangeState(AIState.Dead);
    }
}
