using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Enemy/Enemy Definition")]
public sealed class EnemyDefinition : ScriptableObject
{
    public string enemyId;
    public string displayName;
    [Min(1)] public int maxHp = 80;
    [Min(0)] public int defense = 5;
    [Min(0)] public float moveSpeed = 3f;
    [Min(0)] public float detectionRadius = 8f;
    [Min(1)] public float leashRadius = 16f;
    [Min(0)] public float minimumRange;
    [Min(0.1f)] public float deathSeconds = 1.5f;
    [Range(0f, 1f)] public float phaseTwoThreshold;
    public EnemyAttack[] attacks;
    public EnemyAttack[] phaseTwoAttacks;
    public EnemyDrop[] drops;

    public bool IsStationary => moveSpeed <= 0f;
}

public enum EnemyAttackShape : byte
{
    Cone,
    Circle,
    TargetCircle
}

[Serializable]
public sealed class EnemyAttack
{
    public EnemyAttackShape shape;
    [Min(1)] public int damage = 12;
    [Min(0.1f)] public float range = 2f;
    [Min(0.1f)] public float radius = 2f;
    [Range(1f, 359f)] public float angle = 100f;
    [Min(0.1f)] public float windup = 0.7f;
    [Min(0.1f)] public float recovery = 0.4f;
    [Min(0.1f)] public float cooldown = 1f;
}

[Serializable]
public sealed class EnemyDrop
{
    [Min(1)] public int itemId;
    [Min(1)] public int count = 1;
    [Range(0f, 1f)] public float chance = 1f;
}
