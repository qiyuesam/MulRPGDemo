using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

internal static class MineEncounterValidator
{
    [MenuItem("Tools/联机/检查矿区配置")]
    private static void CheckMenu()
    {
        string[] errors = Validate();
        if (errors.Length == 0)
            Debug.Log("[Mine] 矿区配置检查通过。");
        else
            Debug.LogError("[Mine] 矿区配置有错误。\n" + string.Join("\n", errors));
    }

    internal static string[] Validate()
    {
        var errors = new List<string>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var items = AssetDatabase.LoadAssetAtPath<ItemDatabase>("Assets/Item/Database/ItemDatabase.asset");
        var prefabs = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/DefaultNetworkPrefabs.asset");
        CheckNetworkHashes(prefabs, errors);
        foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/Enemy/Data" }))
        {
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
            if (string.IsNullOrWhiteSpace(definition.enemyId) || !ids.Add(definition.enemyId))
                errors.Add(definition.name + " 的怪物 ID 为空或重复。");
            if (definition.maxHp <= 0 || definition.defense < 0 || definition.moveSpeed < 0 ||
                definition.leashRadius <= 0 || definition.detectionRadius > definition.leashRadius ||
                definition.minimumRange < 0 || definition.deathSeconds <= 0)
                errors.Add(definition.name + " 的生命、移动、感知或死亡时长配置无效。");

            bool hasPhase = definition.phaseTwoAttacks?.Length > 0;
            if (definition.phaseTwoThreshold < 0 || definition.phaseTwoThreshold >= 1 ||
                hasPhase != (definition.phaseTwoThreshold > 0))
                errors.Add(definition.name + " 的阶段阈值与第二阶段招式不匹配。");
            CheckAttacks(definition, definition.attacks, !definition.IsStationary, errors);
            CheckAttacks(definition, definition.phaseTwoAttacks, hasPhase, errors);

            foreach (EnemyDrop drop in definition.drops ?? Array.Empty<EnemyDrop>())
            {
                ItemData item = drop != null && items != null ? items.GetItem(drop.itemId) : null;
                if (item == null || item is IEquippable || item.maxStack <= 0 || drop.count <= 0 ||
                    drop.chance < 0 || drop.chance > 1)
                    errors.Add(definition.name + " 含无效掉落。");
            }
        }

        EnemySpawner spawner = UnityEngine.Object.FindObjectOfType<EnemySpawner>();
        if (spawner == null)
        {
            errors.Add("请打开含矿区刷怪器的 Game 场景。");
            return errors.ToArray();
        }
        var fields = new SerializedObject(spawner);
        var nav = fields.FindProperty("mineNavigation").objectReferenceValue as NavMeshData;
        if (nav == null)
            errors.Add("矿区未配置导航数据。");
        if (fields.FindProperty("game").objectReferenceValue == null)
            errors.Add("刷怪器缺少 GameManager。");

        NavMeshDataInstance navInstance = nav != null && !Application.isPlaying ? NavMesh.AddNavMeshData(nav) : default;
        try
        {
            SerializedProperty points = fields.FindProperty("points");
            for (int i = 0; i < points.arraySize; i++)
            {
                SerializedProperty entry = points.GetArrayElementAtIndex(i);
                var point = entry.FindPropertyRelative("point").objectReferenceValue as Transform;
                var prefab = entry.FindPropertyRelative("prefab").objectReferenceValue as EnemyCombatant;
                if (point == null || prefab == null || prefab.Definition == null)
                {
                    errors.Add("刷怪点 " + (i + 1) + " 缺少位置、Prefab 或怪物配置。");
                    continue;
                }
                CheckPrefab(prefab, prefabs, errors);
                if (prefab.Definition.IsStationary || nav == null)
                    continue;
                if (!NavMesh.SamplePosition(point.position, out NavMeshHit start, 1f, NavMesh.AllAreas))
                {
                    errors.Add(point.name + " 不在导航面上。");
                    continue;
                }
                CheckPatrol(entry.FindPropertyRelative("patrol"), start.position, point.name, errors);
            }
        }
        finally
        {
            if (navInstance.valid)
                navInstance.Remove();
        }
        return errors.ToArray();
    }

    private static void CheckAttacks(EnemyDefinition definition, EnemyAttack[] attacks, bool required, List<string> errors)
    {
        if (required && (attacks == null || attacks.Length == 0))
            errors.Add(definition.name + " 缺少招式。");
        foreach (EnemyAttack attack in attacks ?? Array.Empty<EnemyAttack>())
        {
            if (attack == null || attack.damage <= 0 || attack.range <= 0 || attack.radius <= 0 ||
                attack.windup <= 0 || attack.recovery <= 0 || attack.cooldown <= 0 ||
                attack.angle <= 0 || (attack.shape == EnemyAttackShape.Cone && attack.angle >= 360))
                errors.Add(definition.name + " 含无效招式。");
        }
    }

    private static void CheckNetworkHashes(NetworkPrefabsList prefabs, List<string> errors)
    {
        if (prefabs == null)
            return;
        var hashes = new HashSet<long>();
        foreach (NetworkPrefab entry in prefabs.PrefabList)
        {
            NetworkObject obj = entry.Prefab != null ? entry.Prefab.GetComponent<NetworkObject>() : null;
            if (obj == null)
                continue;
            long hash = new SerializedObject(obj).FindProperty("GlobalObjectIdHash").longValue;
            if (hash == 0 || !hashes.Add(hash))
                errors.Add(obj.name + " 的网络哈希为空或重复。");
        }
    }

    private static void CheckPrefab(EnemyCombatant prefab, NetworkPrefabsList prefabs, List<string> errors)
    {
        NetworkObject component = prefab.GetComponent<NetworkObject>();
        var hurtbox = new SerializedObject(prefab).FindProperty("hurtbox").objectReferenceValue as Collider;
        if (component == null || prefabs == null || !prefabs.Contains(prefab.gameObject))
            errors.Add(prefab.name + " 缺少 NetworkObject 或未注册。");
        if (hurtbox == null || hurtbox.isTrigger || hurtbox.gameObject.layer != LayerMask.NameToLayer("Enemy"))
            errors.Add(prefab.name + " 缺少 Enemy 层的实体受击碰撞体。");
    }

    private static void CheckPatrol(SerializedProperty patrol, Vector3 start, string name, List<string> errors)
    {
        var path = new NavMeshPath();
        for (int i = 0; i < patrol.arraySize; i++)
        {
            var waypoint = patrol.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
            if (waypoint == null || !NavMesh.SamplePosition(waypoint.position, out NavMeshHit hit, 1f, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(start, hit.position, NavMesh.AllAreas, path) ||
                path.status != NavMeshPathStatus.PathComplete)
                errors.Add(name + " 的巡逻点不可达。");
        }
    }
}
