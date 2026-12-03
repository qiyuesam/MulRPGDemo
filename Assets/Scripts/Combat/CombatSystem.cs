using System;
using Unity.Netcode;
using UnityEngine;

/// <summary>Authoritative attack timeline. Input starts an attack request; the
/// attack definition controls its hit point, combo window and movement lock.</summary>
public class CombatSystem : NetworkBehaviour
{
    private PlayerStats stats;
    private EffectRunner effectRunner;
    private Equipment equipment;
    private Animator animator;
    private PlayerMotor motor;
    private EnemySpawner mine;

    public float AttackCooldown => attackCooldownTicks / (float)NetworkTickClock.TickRate;
    public bool IsOnCooldown => attackCooldownTicks > 0;
    public bool IsAttacking => ComboIndex > 0;
    public bool IsAttackMovementLocked => IsAttacking;
    public uint ActiveAttackStartTick => activeAttackStartTick;

    [Header("攻击设置")]
    [SerializeField] private float attackCooldownTime = 0.5f;
    [SerializeField] private float attackRange = 2f;
    [SerializeField, Range(-1f, 1f)] private float minimumFacingDot = 0.1f;
    [SerializeField] private LayerMask enemyLayer;

    [Header("攻击位移")]
    [SerializeField] private float attackLungeDistance = 1.2f;
    [SerializeField] private float attackLungeDuration = 0.15f;

    [Header("输入缓存")]
    [SerializeField] private float inputBufferDuration = 0.25f;

    private readonly NetworkVariable<int> networkComboIndex = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<int> networkAttackSequence = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private readonly NetworkVariable<float> networkAttackPlaybackSpeed = new NetworkVariable<float>(1f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    private int localComboIndex;
    private float localAttackPlaybackSpeed = 1f;
    private int activeSequence;
    private int comboMax = 5;
    private float comboWindowStart = 0.7f;
    private float comboWindowEnd = 0.9f;
    private AttackStep[] attackSteps;
    private AttackStep activeStep;
    private uint activeAttackStartTick;
    private int activeAttackDurationTicks;
    private uint activeAttackHitTick;
    private uint activeAttackEndTick;
    private uint activeAttackComboStartTick;
    private uint activeAttackComboEndTick;
    private bool activeAttackHit;
    private Vector3 activeAttackDirection;
    private Vector3 bufferedDirection;
    private uint bufferedRequestTick;
    private int inputBufferTicks = 12;
    private int attackCooldownTicks;
    private uint lastCombatTick;
    private bool hasCombatTick;
    private WeaponData configuredWeapon;
    // ClientRpc delivery is reliable, but an explicit sequence guard keeps a
    // delayed/duplicated presentation message from applying an old lunge
    // after a newer combo step has already started.
    private int lastOwnerLungeSequence;

    public int ComboIndex => IsSpawned ? networkComboIndex.Value : localComboIndex;
    public int AttackSequence => IsSpawned ? networkAttackSequence.Value : activeSequence;
    public float AttackPlaybackSpeed => IsSpawned ? networkAttackPlaybackSpeed.Value : localAttackPlaybackSpeed;
    public int ComboMax => comboMax;
    public float ComboProgress
    {
        get
        {
            if (activeStep == null || activeAttackDurationTicks <= 0)
                return 0f;
            uint now = NetworkTickClock.Instance != null
                ? NetworkTickClock.Instance.CurrentTick
                : activeAttackStartTick;
            if (now <= activeAttackStartTick)
                return 0f;
            return Mathf.Clamp01((now - activeAttackStartTick) / (float)activeAttackDurationTicks);
        }
    }
    public Action<CombatResult> OnCombatResolved;

    private void Awake()
    {
        stats = GetComponent<PlayerStats>();
        effectRunner = GetComponent<EffectRunner>();
        equipment = GetComponent<Equipment>();
        motor = GetComponent<PlayerMotor>();
        mine = FindObjectOfType<EnemySpawner>();
        animator = GetComponentInChildren<Animator>();
        inputBufferTicks = Mathf.Max(1, Mathf.RoundToInt(inputBufferDuration * NetworkTickClock.TickRate));
        RefreshWeaponConfig();
    }

    private void Start()
    {
        if (equipment != null)
            equipment.OnEquipmentChanged += OnEquipmentChanged;
        if (stats != null)
            stats.OnDeath += OnOwnerDeath;
        RefreshWeaponConfig();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
        lastOwnerLungeSequence = 0;
        if (IsServer)
        {
            networkComboIndex.Value = 0;
            networkAttackSequence.Value = 0;
            networkAttackPlaybackSpeed.Value = 1f;
        }
    }

    public override void OnNetworkDespawn()
    {
        lastOwnerLungeSequence = 0;
        ResetForLocalMode();
        base.OnNetworkDespawn();
    }

    /// <summary>
    /// Clears network-session combat state before the scene Player is reused
    /// by the local-mode fallback.
    /// </summary>
    public void ResetForLocalMode()
    {
        attackCooldownTicks = 0;
        bufferedDirection = Vector3.zero;
        bufferedRequestTick = 0u;
        activeStep = null;
        activeAttackStartTick = 0u;
        activeAttackDurationTicks = 0;
        activeAttackHitTick = 0u;
        activeAttackEndTick = 0u;
        activeAttackComboStartTick = 0u;
        activeAttackComboEndTick = 0u;
        activeAttackHit = false;
        localComboIndex = 0;
        localAttackPlaybackSpeed = 1f;
        activeSequence = 0;
        lastOwnerLungeSequence = 0;
        lastCombatTick = 0u;
        hasCombatTick = false;
        motor?.ClearScriptedMotion();
        if (animator != null)
        {
            animator.speed = 1f;
            animator.SetInteger("ComboIndex", 0);
        }
    }

    public override void OnDestroy()
    {
        if (equipment != null)
            equipment.OnEquipmentChanged -= OnEquipmentChanged;
        if (stats != null)
            stats.OnDeath -= OnOwnerDeath;
        base.OnDestroy();
    }

    private void FixedUpdate()
    {
        NetworkTickClock clock = NetworkTickClock.Instance;
        if (clock != null && !clock.AdvancedThisFixedUpdate)
            return;

        uint tick = clock != null ? clock.CurrentTick : 0u;
        if (!hasCombatTick)
        {
            lastCombatTick = tick;
            hasCombatTick = true;
        }
        else if (tick > lastCombatTick)
        {
            int delta = (int)Mathf.Min(tick - lastCombatTick, 1000u);
            attackCooldownTicks = Mathf.Max(0, attackCooldownTicks - delta);
            lastCombatTick = tick;
        }

        if (!IsSpawned || IsServer)
            UpdateAttackTimeline(tick);
    }

    /// <summary>
    /// Local single-player entry point. Networked clients must go through
    /// PlayerMotor.QueueAttackIntent so the intent travels in the fixed input
    /// command stream.
    /// </summary>
    public void RequestAttack()
    {
        if (IsSpawned && !IsServer)
            return;
        if (stats != null && stats.IsDead)
            return;
        HandleAttackRequest(GetAttackDirection(), CurrentTick());
    }

    /// <summary>Called by PlayerMotor when an Attack action bit arrives.</summary>
    public bool HandleAttackCommand(uint inputTick, Vector3 direction)
    {
        if (IsSpawned && !IsServer)
            return false;
        return HandleAttackRequest(direction, inputTick);
    }

    private bool HandleAttackRequest(Vector3 direction, uint requestTick)
    {
        RefreshWeaponConfig();
        if (stats == null || stats.IsDead || (motor != null && motor.IsRolling))
            return false;
        direction = SanitizeDirection(direction);
        if (TryStartAttack(direction, CurrentTick()))
        {
            bufferedRequestTick = 0u;
            return true;
        }
        if (ComboIndex < comboMax || activeStep == null)
        {
            bufferedDirection = direction;
            bufferedRequestTick = requestTick == 0u ? CurrentTick() : requestTick;
        }
        return false;
    }

    private bool TryStartAttack(Vector3 direction, uint startTick)
    {
        if (IsOnCooldown || (motor != null && motor.IsRolling))
            return false;
        int nextIndex = ComboIndex == 0 ? 1 : ComboIndex + 1;
        if (nextIndex > comboMax || (ComboIndex > 0 && !IsComboWindowOpen()))
            return false;
        AttackStep step = GetStep(nextIndex);
        if (step == null)
            return false;
        StartAttack(nextIndex, step, direction, startTick);
        return true;
    }

    private void StartAttack(int index, AttackStep step, Vector3 direction, uint startTick)
    {
        motor?.NotifyAttackStarted();
        activeStep = step;
        float attackSpeed = stats != null ? Mathf.Max(0.1f, stats.AttackSpeed) : 1f;
        activeAttackStartTick = startTick == 0u ? CurrentTick() : startTick;
        activeAttackDurationTicks = Mathf.Max(
            1,
            Mathf.RoundToInt(step.duration / attackSpeed * NetworkTickClock.TickRate));
        activeAttackHitTick = activeAttackStartTick + (uint)Mathf.Clamp(
            Mathf.RoundToInt(step.hitTime * activeAttackDurationTicks),
            0,
            activeAttackDurationTicks);
        activeAttackEndTick = activeAttackStartTick + (uint)Mathf.Max(
            1,
            Mathf.RoundToInt(step.attackEndTime * activeAttackDurationTicks));
        float comboStart = step.useCustomComboWindow ? step.comboWindowStart : comboWindowStart;
        float comboEnd = step.useCustomComboWindow ? step.comboWindowEnd : comboWindowEnd;
        activeAttackComboStartTick = activeAttackStartTick + (uint)Mathf.Clamp(
            Mathf.RoundToInt(comboStart * activeAttackDurationTicks),
            0,
            activeAttackDurationTicks);
        activeAttackComboEndTick = activeAttackStartTick + (uint)Mathf.Clamp(
            Mathf.RoundToInt(comboEnd * activeAttackDurationTicks),
            0,
            activeAttackDurationTicks);
        activeAttackHit = false;
        activeAttackDirection = direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;
        activeSequence++;
        if (IsSpawned)
        {
            networkComboIndex.Value = index;
            networkAttackSequence.Value = activeSequence;
            networkAttackPlaybackSpeed.Value = attackSpeed;
        }
        else
        {
            localComboIndex = index;
            localAttackPlaybackSpeed = attackSpeed;
        }
        FaceDirection(activeAttackDirection);
        if (animator != null)
            animator.SetInteger("ComboIndex", index);
        float lungeDistance = step.lungeDistance > 0f ? step.lungeDistance : attackLungeDistance;
        float lungeDuration = (step.lungeDuration > 0f ? step.lungeDuration : attackLungeDuration) / attackSpeed;
        QueueAttackLunge(activeAttackDirection, lungeDistance, lungeDuration);
        if (IsSpawned)
            PlayAttackOwnerClientRpc(
                activeSequence,
                activeAttackDirection,
                lungeDistance,
                lungeDuration);
        float cooldown = step.cooldown > 0f ? step.cooldown : attackCooldownTime;
        attackCooldownTicks = Mathf.Max(
            0,
            Mathf.RoundToInt(cooldown / attackSpeed * NetworkTickClock.TickRate));
    }

    [ClientRpc]
    private void PlayAttackOwnerClientRpc(
        int sequence,
        Vector3 direction,
        float lungeDistance,
        float lungeDuration)
    {
        // The dedicated server already applied the authoritative lunge. Only
        // the owning non-host client mirrors it for responsive presentation.
        if (!IsOwner || IsServer)
            return;
        if (sequence <= lastOwnerLungeSequence)
            return;
        lastOwnerLungeSequence = sequence;
        motor?.NotifyAttackStarted();
        FaceDirection(direction);
        QueueAttackLunge(direction, lungeDistance, lungeDuration);
    }

    private void UpdateAttackTimeline(uint tick)
    {
        if (stats != null && stats.IsDead)
        {
            ResetCombo();
            bufferedRequestTick = 0u;
            return;
        }
        if (activeStep != null)
        {
            if (!activeAttackHit && tick >= activeAttackHitTick)
                ResolveActiveAttackHit();
            if (activeStep != null && tick >= activeAttackEndTick)
                ResetCombo();
        }
        if (bufferedRequestTick != 0u)
        {
            if (tick > bufferedRequestTick + (uint)inputBufferTicks)
            {
                bufferedRequestTick = 0u;
            }
            else if (TryStartAttack(bufferedDirection, tick))
            {
                bufferedRequestTick = 0u;
            }
        }
    }

    private bool IsComboWindowOpen()
    {
        if (activeStep == null)
            return false;
        uint now = CurrentTick();
        return now >= activeAttackComboStartTick && now < activeAttackComboEndTick;
    }

    private void ResolveActiveAttackHit()
    {
        if (activeStep == null || activeAttackHit)
            return;
        activeAttackHit = true;
        if (!IsSpawned || IsServer)
            PerformAttackDamage(activeAttackDirection, activeStep);
    }

    /// <summary>
    /// Retained for existing Animation Event relays, but hit timing is now
    /// resolved exclusively by the authoritative attack tick. Animation events
    /// must not drive damage or send RPCs.
    /// </summary>
    public void OnAttackAnimationHit()
    {
    }

    private void ResetCombo()
    {
        motor?.ClearScriptedMotion();
        activeStep = null;
        activeAttackStartTick = 0u;
        activeAttackDurationTicks = 0;
        activeAttackHitTick = 0u;
        activeAttackEndTick = 0u;
        activeAttackComboStartTick = 0u;
        activeAttackComboEndTick = 0u;
        activeAttackHit = false;
        if (IsSpawned && IsServer)
        {
            networkComboIndex.Value = 0;
            networkAttackPlaybackSpeed.Value = 1f;
        }
        else if (!IsSpawned)
        {
            localComboIndex = 0;
            localAttackPlaybackSpeed = 1f;
        }
        if (animator != null)
            animator.SetInteger("ComboIndex", 0);
    }

    public void InterruptAttack()
    {
        if (IsSpawned && !IsServer)
        {
            // The client cannot cancel the authoritative combo timeline, but
            // it must stop any locally predicted lunge immediately (for
            // example when death arrives while an attack is winding up).
            motor?.ClearScriptedMotion();
            return;
        }
        bufferedRequestTick = 0u;
        ResetCombo();
    }

    private void RefreshWeaponConfig()
    {
        comboMax = 5;
        comboWindowStart = 0.7f;
        comboWindowEnd = 0.9f;
        attackSteps = null;
        WeaponData weapon = equipment != null ? equipment.GetWeapon() as WeaponData : null;
        if (weapon != configuredWeapon && activeStep != null && (!IsSpawned || IsServer))
            InterruptAttack();
        configuredWeapon = weapon;
        if (weapon != null)
        {
            comboMax = Mathf.Clamp(weapon.maxCombo, 1, 5);
            comboWindowStart = weapon.comboWindowStart;
            comboWindowEnd = weapon.comboWindowEnd;
            attackSteps = weapon.steps;
        }
    }

    private void OnEquipmentChanged()
    {
        RefreshWeaponConfig();
    }

    private void OnOwnerDeath()
    {
        InterruptAttack();
    }

    private AttackStep GetStep(int index)
    {
        if (attackSteps != null && index - 1 < attackSteps.Length && attackSteps[index - 1] != null)
            return attackSteps[index - 1];
        return AttackStep.CreateDefault(index);
    }

    private void PerformAttackDamage(Vector3 direction, AttackStep step)
    {
        if ((IsSpawned && !IsServer) || stats == null || effectRunner == null)
            return;
        int mask = enemyLayer.value == 0 ? Physics.AllLayers : enemyLayer.value;
        float range = step.range > 0f ? step.range : attackRange;
        Vector3 center = transform.position;
        Collider[] hits = Physics.OverlapSphere(center, range, mask, QueryTriggerInteraction.Ignore);
        IDamageTarget target = GetClosestTarget(hits, direction);
        if (target == null)
        {
            ShowAttackHitbox(center, direction, range, false, default, 0);
            return;
        }

        var hit = new CombatHit(gameObject, activeSequence, CurrentTick());
        float damage = stats.Attack * Mathf.Max(0f, step.damageMultiplier);
        Vector3 targetPosition = target.DamageOrigin.position;
        CombatResult result = CombatDamage.Resolve(hit, target, damage, stats, effectRunner, stats);
        ShowAttackHitbox(center, direction, range, true, targetPosition, result.healthLost);
        OnCombatResolved?.Invoke(result);
    }

    private void ShowAttackHitbox(Vector3 center, Vector3 direction, float range,
        bool hasTarget, Vector3 targetPosition, int healthLost)
    {
        if (!AttackHitboxDebug.Enabled)
            return;
        if (IsSpawned)
            ShowAttackHitboxClientRpc(center, direction, range, minimumFacingDot, hasTarget, targetPosition, healthLost);
        else
            AttackHitboxDebug.DrawPlayer(center, direction, range, minimumFacingDot, hasTarget, targetPosition, healthLost);
    }

    [ClientRpc(Delivery = RpcDelivery.Unreliable)]
    private void ShowAttackHitboxClientRpc(Vector3 center, Vector3 direction, float range, float facingDot,
        bool hasTarget, Vector3 targetPosition, int healthLost)
    {
        AttackHitboxDebug.DrawPlayer(center, direction, range, facingDot, hasTarget, targetPosition, healthLost);
    }

    private IDamageTarget GetClosestTarget(Collider[] hits, Vector3 direction)
    {
        IDamageTarget best = null;
        float bestDistance = float.MaxValue;
        bool attackerInMine = mine != null && mine.IsPvEAt(transform.position);
        foreach (Collider hit in hits)
        {
            // Monsters and players can share the query mask. Their factions
            // determine whether a particular collider is a legal target.
            IDamageTarget candidate = hit.GetComponentInParent<EnemyCombatant>();
            if (candidate == null && !attackerInMine)
            {
                PlayerStats player = hit.GetComponentInParent<PlayerStats>();
                if (player != stats && player != null && (!IsSpawned || player.IsSpawned) &&
                    (mine == null || !mine.IsPvEAt(player.transform.position)) &&
                    ((IDamageTarget)player).DefenseEffects != null)
                    candidate = player;
            }
            if (candidate == null || !candidate.CanTakeDamage)
                continue;

            Vector3 offset = candidate.DamageOrigin.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > 0.01f && Vector3.Dot(direction, offset.normalized) < minimumFacingDot)
                continue;
            if (offset.sqrMagnitude < bestDistance)
            {
                bestDistance = offset.sqrMagnitude;
                best = candidate;
            }
        }
        return best;
    }


    /// <summary>Samples the owner's movement input, falling back to the character's facing.</summary>
    public Vector3 GetAttackDirection()
    {
        Vector3 moveDirection = motor != null ? motor.ResolveWorldMoveDirection() : Vector3.zero;
        return SanitizeDirection(moveDirection);
    }

    private Vector3 SanitizeDirection(Vector3 direction)
    {
        if (!IsFinite(direction))
            return transform.forward;
        direction.y = 0f;
        return direction.sqrMagnitude > 0.001f ? direction.normalized : transform.forward;
    }

    private static uint CurrentTick()
    {
        return NetworkTickClock.Instance != null
            ? NetworkTickClock.Instance.CurrentTick
            : 0u;
    }

    private void FaceDirection(Vector3 direction)
    {
        if (direction.sqrMagnitude <= 0.001f)
            return;
        Quaternion rotation = Quaternion.LookRotation(direction);
        transform.rotation = rotation;
        motor?.SetAuthoritativeYaw(rotation.eulerAngles.y);
    }

    private void QueueAttackLunge(Vector3 direction, float distance, float duration)
    {
        distance = distance > 0f ? distance : attackLungeDistance;
        duration = duration > 0f ? duration : attackLungeDuration;
        if (motor == null || distance <= 0f)
            return;
        motor.QueueAttackLunge(direction, distance, duration);
    }

    private static bool IsFinite(Vector3 value)
    {
        return !float.IsNaN(value.x) && !float.IsInfinity(value.x) && !float.IsNaN(value.y) && !float.IsInfinity(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.z);
    }
}

public struct CombatResult
{
    public bool dodged;
    public float finalDamage;
    public int healthLost;
    public float extraDamage;
    public float selfHeal;
    public float reflectDamage;
    public bool targetDead;
}
