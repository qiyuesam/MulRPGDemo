using System.Collections.Generic;
using Unity.Netcode;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NetworkObject), typeof(NavMeshAgent))]
public sealed class EnemyCombatant : NetworkBehaviour, IDamageTarget
{
    private static readonly ProfilerMarker SimulationMarker = new ProfilerMarker(ProfilerCategory.Scripts, "Mine.EnemySimulation");
    internal const float AttackHalfHeight = 2f;

    [SerializeField] private EnemyDefinition definition;
    [SerializeField] private Collider hurtbox;
    [SerializeField] private LayerMask sightObstacles;

    private readonly NetworkVariable<EnemyState> snapshot = new NetworkVariable<EnemyState>();
    private readonly Dictionary<PlayerStats, float> threat = new Dictionary<PlayerStats, float>();
    private readonly List<PlayerStats> candidates = new List<PlayerStats>();
    private NavMeshPath path;
    private EnemyState state;
    private GameManager game;
    private NavMeshAgent agent;
    private Vector3 home;
    private Transform[] patrol;
    private PlayerStats target;
    private EnemyAttack attack;
    private int nextAttack;
    private int patrolIndex;
    private uint nextDecision;
    private uint nextTargetSwitch;
    private uint nextAttackTick;
    private uint lastReachable;
    private uint returnDeadline;
    private uint removeTick;
    private CombatHit dotHit;
    private int dotDamage;
    private uint nextDot;
    private uint dotUntil;
    private bool local;
    private bool initialized;
    private bool phaseTwoPending;

    public EnemyDefinition Definition => definition;
    public EnemyState State => IsSpawned && !IsServer ? snapshot.Value : state;
    public bool IsDead => State.Action == EnemyAction.Dead;
    public Transform DamageOrigin => transform;
    public bool CanTakeDamage => HasAuthority && state.Health > 0 && state.Action != EnemyAction.Return;
    public int Defense => definition.defense;
    public EffectRunner DefenseEffects => null;
    private bool HasAuthority => initialized && (local
        ? game != null && game.CurrentMode == GameMode.Local
        : IsSpawned && IsServer);

    private void Awake()
    {
        path = new NavMeshPath();
        agent = GetComponent<NavMeshAgent>();
        agent.enabled = false;
    }

    internal void Initialize(GameManager owner, int birth, bool offline, Transform[] route)
    {
        game = owner;
        local = offline;
        patrol = route;
        home = transform.position;
        state.Health = definition.maxHp;
        state.Birth = birth;
        state.Phase = 1;
        initialized = true;
        if (!definition.IsStationary)
        {
            agent.speed = definition.moveSpeed;
            agent.enabled = true;
        }
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            PublishState();
        else
        {
            snapshot.OnValueChanged += OnStateChanged;
            UpdateHurtbox(snapshot.Value);
        }
    }

    public override void OnNetworkDespawn()
    {
        snapshot.OnValueChanged -= OnStateChanged;
        initialized = false;
        agent.enabled = false;
        base.OnNetworkDespawn();
    }

    private void OnStateChanged(EnemyState previous, EnemyState current) => UpdateHurtbox(current);

    private void UpdateHurtbox(EnemyState current)
    {
        if (hurtbox != null)
            hurtbox.enabled = current.Action != EnemyAction.Dead;
    }

    private void PublishState()
    {
        if (IsSpawned && IsServer)
            snapshot.Value = state;
        UpdateHurtbox(state);
    }

    internal bool ReadyToRemove(uint tick) => removeTick != 0 && tick >= removeTick;

    internal static uint ToTicks(float seconds) =>
        (uint)Mathf.Max(1, Mathf.CeilToInt(seconds * NetworkTickClock.TickRate));

    public int TakeDamage(CombatHit hit, int amount)
    {
        if (!CanTakeDamage || amount <= 0)
            return 0;

        int loss = Mathf.Min(state.Health, amount);
        state.Health -= loss;
        PlayerStats source = hit.Source != null ? hit.Source.GetComponent<PlayerStats>() : null;
        if (source != null)
        {
            threat.TryGetValue(source, out float previous);
            threat[source] = previous + loss;
        }

        if (state.Health == 0)
        {
            Die(hit);
        }
        else
        {
            if (state.Phase == 1 && definition.phaseTwoThreshold > 0 &&
                state.Health <= definition.maxHp * definition.phaseTwoThreshold)
                phaseTwoPending = true;
            PublishState();
        }
        return loss;
    }

    public void ApplyDamageOverTime(CombatHit hit, float damage, float duration)
    {
        if (!CanTakeDamage || damage <= 0 || duration <= 0)
            return;
        dotHit = hit;
        dotDamage = Mathf.Max(1, Mathf.RoundToInt(damage));
        nextDot = hit.Tick + ToTicks(1f);
        dotUntil = hit.Tick + ToTicks(duration);
    }

    private void Die(CombatHit hit)
    {
        removeTick = hit.Tick + ToTicks(definition.deathSeconds);
        CancelAttack();
        StopMoving();
        SetAction(EnemyAction.Dead);
        foreach (PlayerStats participant in threat.Keys)
        {
            if (!IsParticipant(participant))
                continue;
            QuestManager.Publish(QuestEvent.TargetKilled(participant.gameObject, definition.enemyId));
            participant.GetComponent<EnemyLoot>()?.Offer(state.Birth, transform.position, definition.drops, hit.Tick);
        }
    }

    private bool IsParticipant(PlayerStats player)
    {
        if (!IsPresent(player) || (player.transform.position - home).sqrMagnitude >
            definition.leashRadius * definition.leashRadius)
            return false;
        return local || (player.IsSpawned && NetworkManager.ConnectedClients.ContainsKey(player.OwnerClientId));
    }

    private void FixedUpdate()
    {
        NetworkTickClock clock = NetworkTickClock.Instance;
        if (!HasAuthority || IsDead || clock == null || !clock.AdvancedThisFixedUpdate)
            return;

        using (SimulationMarker.Auto())
            Simulate(clock.CurrentTick);
    }

    private void Simulate(uint tick)
    {
        if (nextDot != 0 && tick >= nextDot && nextDot <= dotUntil)
        {
            nextDot += ToTicks(1f);
            CombatDamage.ApplySecondaryDamage(new CombatHit(dotHit.Source, dotHit.ActionSequence, tick), this, dotDamage);
            if (IsDead)
                return;
        }
        if (definition.IsStationary)
            return;

        if (state.Action == EnemyAction.Return)
        {
            UpdateReturn(tick);
            return;
        }
        bool outOfBounds = (transform.position - home).sqrMagnitude > definition.leashRadius * definition.leashRadius;
        bool lostTarget = (target != null || state.Action == EnemyAction.Windup) && !IsCombatant(target);
        if (outOfBounds || lostTarget)
        {
            CancelAttack();
            target = null;
            if (outOfBounds || !SelectTarget(tick))
            {
                BeginReturn(tick);
                return;
            }
            SetAction(EnemyAction.Chase);
        }
        if (state.Action == EnemyAction.Windup)
        {
            if (tick >= state.EndTick)
                ResolveAttack(tick);
            return;
        }
        if (state.Action == EnemyAction.Recovery && tick < state.EndTick)
            return;

        if (phaseTwoPending)
        {
            phaseTwoPending = false;
            state.Phase = 2;
            nextAttack = 0;
            PublishState();
        }
        if (tick < nextDecision)
            return;
        nextDecision = tick + ToTicks(0.2f);

        if (state.Action == EnemyAction.Recovery)
            SetAction(EnemyAction.Chase);
        if (SelectTarget(tick))
            Fight(tick);
        else if (state.Action == EnemyAction.Chase)
            BeginReturn(tick);
        else
            Patrol();
    }

    private bool IsPresent(PlayerStats player) =>
        player != null && player.isActiveAndEnabled && (local ? !player.IsSpawned : player.IsSpawned);

    private bool IsCombatant(PlayerStats player) => IsPresent(player) && !player.IsDead &&
        (local || NetworkManager.ConnectedClients.ContainsKey(player.OwnerClientId)) &&
        (player.transform.position - home).sqrMagnitude <= definition.leashRadius * definition.leashRadius;

    private void CollectPlayers()
    {
        candidates.Clear();
        if (local)
        {
            if (game.CurrentPlayer != null && game.CurrentPlayer.TryGetComponent(out PlayerStats player))
                candidates.Add(player);
            return;
        }
        foreach (PlayerMotor motor in PlayerMotorRegistry.All)
        {
            if (motor != null && motor.TryGetComponent(out PlayerStats player))
                candidates.Add(player);
        }
    }

    private bool SelectTarget(uint tick)
    {
        if (!IsCombatant(target))
            target = null;
        if (target != null && tick < nextTargetSwitch)
            return true;

        CollectPlayers();
        PlayerStats best = target;
        float bestThreat = 0f;
        if (best != null)
            threat.TryGetValue(best, out bestThreat);
        float nearest = best != null ? (best.transform.position - transform.position).sqrMagnitude : float.MaxValue;
        foreach (PlayerStats player in candidates)
        {
            if (player == target || !IsCombatant(player))
                continue;
            float distance = (player.transform.position - transform.position).sqrMagnitude;
            threat.TryGetValue(player, out float score);
            if (score <= 0 && (distance > definition.detectionRadius * definition.detectionRadius || !HasSight(player)))
                continue;
            if (target != null && score <= bestThreat * 1.2f + 1f)
                continue;
            if (score > bestThreat || (score == bestThreat && distance < nearest))
            {
                best = player;
                bestThreat = score;
                nearest = distance;
            }
        }
        if (best != target)
        {
            target = best;
            lastReachable = tick;
            nextTargetSwitch = tick + ToTicks(0.8f);
        }
        return target != null;
    }

    private bool HasSight(PlayerStats player) =>
        !Physics.Linecast(transform.position + Vector3.up, player.transform.position + Vector3.up,
            sightObstacles, QueryTriggerInteraction.Ignore);

    private void Fight(uint tick)
    {
        EnemyAttack[] choices = state.Phase == 2 && definition.phaseTwoAttacks?.Length > 0
            ? definition.phaseTwoAttacks : definition.attacks;
        if (choices == null || choices.Length == 0)
            return;
        EnemyAttack choice = choices[nextAttack % choices.Length];
        Vector3 toTarget = target.transform.position - transform.position;
        toTarget.y = 0f;
        float distance = toTarget.magnitude;
        if (distance >= definition.minimumRange && distance <= choice.range && HasSight(target))
        {
            StopMoving();
            lastReachable = tick;
            if (tick >= nextAttackTick)
                BeginAttack(choice, toTarget, tick);
            return;
        }

        SetAction(EnemyAction.Chase);
        Vector3 destination = target.transform.position;
        if (distance < definition.minimumRange)
        {
            Vector3 retreat = toTarget.sqrMagnitude > 0.01f ? -toTarget.normalized : -transform.forward;
            destination = transform.position + retreat * (definition.minimumRange + 0.5f - distance);
        }
        if (MoveTo(destination))
            lastReachable = tick;
        else if (tick >= lastReachable + ToTicks(2f))
            BeginReturn(tick);
    }

    private void BeginAttack(EnemyAttack choice, Vector3 offset, uint tick)
    {
        attack = choice;
        nextAttack++;
        Vector3 direction = offset.sqrMagnitude > 0.01f ? offset.normalized : transform.forward;
        transform.rotation = Quaternion.LookRotation(direction);
        state.Sequence++;
        state.Center = choice.shape == EnemyAttackShape.TargetCircle ? target.transform.position : transform.position;
        state.Direction = direction;
        state.Shape = choice.shape;
        state.Radius = choice.shape == EnemyAttackShape.Cone ? choice.range : choice.radius;
        state.Angle = choice.angle;
        state.StartTick = tick;
        state.EndTick = tick + ToTicks(choice.windup);
        SetAction(EnemyAction.Windup);
    }

    private void ResolveAttack(uint tick)
    {
        EnemyAttack move = attack;
        EnemyState zone = state;
        bool hasTarget = false;
        int healthLost = 0;
        CollectPlayers();
        foreach (PlayerStats player in candidates)
        {
            if (IsDead || state.Action != EnemyAction.Windup)
                break;
            if (IsCombatant(player) && HasSight(player) && Contains(zone, player.transform.position))
            {
                hasTarget = true;
                healthLost += CombatDamage.Resolve(
                    new CombatHit(gameObject, zone.Sequence, tick), player, move.damage, reflectTarget: this).healthLost;
            }
        }
        if (AttackHitboxDebug.Enabled)
        {
            if (IsSpawned)
                ShowAttackHitboxClientRpc(zone, hasTarget, healthLost);
            else
                AttackHitboxDebug.DrawEnemy(zone, hasTarget, healthLost);
        }
        if (IsDead || state.Action != EnemyAction.Windup)
            return;
        nextAttackTick = tick + ToTicks(move.cooldown);
        state.StartTick = tick;
        state.EndTick = tick + ToTicks(move.recovery);
        SetAction(EnemyAction.Recovery);
    }

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    private void ShowAttackHitboxClientRpc(EnemyState zone, bool hasTarget, int healthLost)
    {
        AttackHitboxDebug.DrawEnemy(zone, hasTarget, healthLost);
    }

    internal static bool Contains(EnemyState zone, Vector3 position)
    {
        Vector3 offset = position - zone.Center;
        if (Mathf.Abs(offset.y) > AttackHalfHeight)
            return false;
        offset.y = 0f;
        return offset.sqrMagnitude <= zone.Radius * zone.Radius &&
            (zone.Shape != EnemyAttackShape.Cone || offset.sqrMagnitude < 0.01f ||
             Vector3.Angle(zone.Direction, offset) <= zone.Angle * 0.5f);
    }

    private void CancelAttack()
    {
        attack = null;
        state.StartTick = 0;
        state.EndTick = 0;
    }

    private void BeginReturn(uint tick)
    {
        CancelAttack();
        target = null;
        threat.Clear();
        nextDot = 0;
        returnDeadline = tick + ToTicks(5f);
        SetAction(EnemyAction.Return);
        MoveTo(home);
    }

    private void UpdateReturn(uint tick)
    {
        if ((transform.position - home).sqrMagnitude <= 0.36f)
        {
            StopMoving();
            state.Health = definition.maxHp;
            state.Phase = 1;
            nextAttack = 0;
            nextAttackTick = 0;
            phaseTwoPending = false;
            SetAction(EnemyAction.Idle);
        }
        else if (tick >= returnDeadline)
        {
            removeTick = tick;
            Debug.LogWarning($"[Enemy] {definition.enemyId} birth={state.Birth} could not return.", this);
        }
    }

    private void Patrol()
    {
        if (patrol == null || patrol.Length == 0)
            return;
        Transform waypoint = patrol[patrolIndex];
        if ((waypoint.position - transform.position).sqrMagnitude < 0.36f || !MoveTo(waypoint.position))
        {
            patrolIndex = (patrolIndex + 1) % patrol.Length;
            StopMoving();
            SetAction(EnemyAction.Idle);
        }
        else
            SetAction(EnemyAction.Patrol);
    }

    private bool MoveTo(Vector3 position)
    {
        if (!agent.isOnNavMesh || !NavMesh.SamplePosition(position, out NavMeshHit hit, 1.5f, NavMesh.AllAreas) ||
            !agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete)
            return false;
        agent.isStopped = false;
        return agent.SetPath(path);
    }

    private void StopMoving()
    {
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
    }

    private void SetAction(EnemyAction action)
    {
        if (state.Action == action)
            return;
        state.Action = action;
        PublishState();
    }
}
