using Unity.Netcode;
using UnityEngine;

public class PlayerAnimation : NetworkBehaviour
{
    private PlayerMotor motor;
    private Animator animator;
    private CombatSystem combat;
    private Equipment equipment;
    private RuntimeAnimatorController baseController;

    private NetworkVariable<float> networkSpeed = new NetworkVariable<float>(
        writePerm: NetworkVariableWritePermission.Owner
    );

    private int lastAttackSequence = -1;

    void Awake()
    {
        motor = GetComponent<PlayerMotor>();
        animator = GetComponentInChildren<Animator>();
        if (motor == null)
            Debug.LogError("PlayerMotor is null");
        if (animator == null)
            Debug.LogError("Animator is null");
        else
            baseController = animator.runtimeAnimatorController;
        combat = GetComponent<CombatSystem>();
        equipment = GetComponent<Equipment>();
    }

    public override void OnNetworkSpawn()
    {
        enabled = true;
        lastAttackSequence = -1;
        base.OnNetworkSpawn();
        if (IsServer)
            networkSpeed.Value = 0f;
    }

    public override void OnNetworkDespawn()
    {
        lastAttackSequence = -1;
        if (animator != null)
            animator.speed = 1f;
        base.OnNetworkDespawn();
    }

    void Update()
    {
        if (motor == null || animator == null) return;

        AnimatorOverrideController weaponController = equipment?.GetVisualWeapon()?.animatorOverride;
        RuntimeAnimatorController controller = weaponController != null ? weaponController : baseController;
        if (controller == null) return;

        if (animator.runtimeAnimatorController != controller)
        {
            animator.runtimeAnimatorController = controller;
            lastAttackSequence = -1;
        }

        // 攻击段号和序列都由服务器维护。序列号确保同一段号再次
        // 出现时仍会重播，而不是依赖一个可能没有变化的 int 参数。
        if (combat != null)
        {
            int comboIndex = weaponController != null ? combat.ComboIndex : 0;
            int sequence = combat.AttackSequence;
            animator.speed = comboIndex > 0 ? combat.AttackPlaybackSpeed : 1f;
            animator.SetInteger("ComboIndex", comboIndex);
            if (comboIndex > 0 && sequence != lastAttackSequence)
            {
                lastAttackSequence = sequence;
                int stateHash = Animator.StringToHash($"Base Layer.Attack{comboIndex:00}");
                if (!animator.HasState(0, stateHash))
                    stateHash = Animator.StringToHash($"Attack{comboIndex:00}");
                if (animator.HasState(0, stateHash))
                    animator.CrossFadeInFixedTime(stateHash, 0.08f, 0, 0f);
            }
        }

        // ═══ 移动动画 ═══
        if (!IsSpawned)
        {
            animator.SetFloat("Vertical Speed", motor.currentSpeed);
            return;
        }

        if (IsOwner)
            networkSpeed.Value = motor.currentSpeed;

        animator.SetFloat("Vertical Speed", networkSpeed.Value);
    }

}
