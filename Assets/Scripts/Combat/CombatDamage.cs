using UnityEngine;

public interface IDamageTarget
{
    Transform DamageOrigin { get; }
    bool CanTakeDamage { get; }
    int Defense { get; }
    EffectRunner DefenseEffects { get; }
    int TakeDamage(CombatHit hit, int amount);
    void ApplyDamageOverTime(CombatHit hit, float damage, float duration);
}

public readonly struct CombatHit
{
    public readonly GameObject Source;
    public readonly int ActionSequence;
    public readonly uint Tick;

    public CombatHit(GameObject source, int actionSequence, uint tick)
    {
        Source = source;
        ActionSequence = actionSequence;
        Tick = tick;
    }
}

public static class CombatDamage
{
    public static CombatResult Resolve(
        CombatHit hit, IDamageTarget target, float rawDamage, PlayerStats attacker = null,
        EffectRunner attackEffects = null, IDamageTarget reflectTarget = null)
    {
        if (!target.CanTakeDamage)
            return new CombatResult { dodged = true };

        DefendResult defense = target.DefenseEffects != null
            ? target.DefenseEffects.ProcessOnHit(rawDamage)
            : default;
        if (defense.dodged)
            return new CombatResult { dodged = true };

        float armor = Mathf.Max(0, target.Defense);
        float damage = rawDamage * (1f - armor / (armor + 100f));
        if (attacker != null && Random.value < attacker.CritRate)
            damage *= attacker.CritDamage;
        damage = Mathf.Max(1f, damage);

        AttackResult attack = attackEffects != null ? attackEffects.ProcessOnAttack(damage) : default;
        int lostHp = target.TakeDamage(hit, Mathf.Max(0, Mathf.RoundToInt(damage + attack.extraDamage)));
        if (attack.selfHeal > 0f && attacker != null)
            attacker.ChangeHp((int)attack.selfHeal);
        if (defense.reflectDamage > 0f && reflectTarget != null)
        {
            // Secondary damage goes straight to health and cannot trigger another reflection.
            var reflected = new CombatHit(target.DamageOrigin.gameObject, hit.ActionSequence, hit.Tick);
            ApplySecondaryDamage(reflected, reflectTarget, (int)defense.reflectDamage);
        }

        bool killed = lostHp > 0 && !target.CanTakeDamage;
        if (killed && attacker != null && attackEffects != null)
        {
            attacker.ChangeHp((int)attackEffects.ProcessOnKill());
            if (target is PlayerStats player && player.TryGetComponent(out QuestTargetIdentity identity) &&
                !string.IsNullOrEmpty(identity.TargetKey))
                QuestManager.Publish(QuestEvent.TargetKilled(hit.Source, identity.TargetKey));
        }
        if (attack.hasDot)
            target.ApplyDamageOverTime(hit, attack.dotDamage, attack.dotDuration);

        return new CombatResult
        {
            finalDamage = damage,
            healthLost = lostHp,
            extraDamage = attack.extraDamage,
            selfHeal = attack.selfHeal,
            reflectDamage = defense.reflectDamage,
            targetDead = killed
        };
    }

    public static void ApplySecondaryDamage(CombatHit hit, IDamageTarget target, int amount)
    {
        int lostHp = target.TakeDamage(hit, amount);
        if (lostHp > 0 && target is EnemyCombatant enemy && enemy.IsDead &&
            hit.Source != null && hit.Source.TryGetComponent(out PlayerStats player) && !player.IsDead &&
            hit.Source.TryGetComponent(out EffectRunner effects))
            player.ChangeHp((int)effects.ProcessOnKill());
    }
}
