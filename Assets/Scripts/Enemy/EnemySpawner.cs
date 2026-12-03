using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

public sealed class EnemySpawner : MonoBehaviour
{
    [Serializable]
    private sealed class SpawnPoint
    {
        public EnemyCombatant prefab;
        public Transform point;
        public Transform[] patrol;
        [Min(1f)] public float respawnSeconds = 12f;

        [NonSerialized] public EnemyCombatant instance;
        [NonSerialized] public uint nextSpawn;
    }

    [SerializeField] private GameManager game;
    [SerializeField] private NavMeshData mineNavigation;
    [SerializeField] private Bounds encounterBounds = new Bounds(
        new Vector3(1f, 2f, 14f), new Vector3(36f, 12f, 24f));
    [SerializeField, Min(1)] private int maxLiving = 4;
    [SerializeField] private SpawnPoint[] points;

    private NavMeshDataInstance navigation;
    private GameMode mode;
    private int birth;

    internal bool IsPvEAt(Vector3 position) =>
        isActiveAndEnabled && mode != GameMode.None && encounterBounds.Contains(position);

    private void FixedUpdate()
    {
        if (game == null || points == null)
            return;
        GameMode next = game.CurrentMode;
        NetworkManager network = NetworkManager.Singleton;
        bool listening = network != null && (network.IsListening || network.ShutdownInProgress);
        bool server = listening && network.IsServer && !network.ShutdownInProgress;
        if ((next == GameMode.Local && listening) ||
            ((next == GameMode.Host || next == GameMode.Server) && !server))
            next = GameMode.None;

        if (mode != next)
        {
            Clear();
            mode = next;
        }

        bool local = mode == GameMode.Local;
        if (!local && mode != GameMode.Host && mode != GameMode.Server)
            return;
        if (!navigation.valid && mineNavigation != null)
            navigation = NavMesh.AddNavMeshData(mineNavigation);

        NetworkTickClock clock = NetworkTickClock.Instance;
        if (clock == null || !clock.AdvancedThisFixedUpdate)
            return;
        uint tick = clock.CurrentTick;
        int living = 0;
        foreach (SpawnPoint point in points)
        {
            if (point.instance == null)
                continue;
            if (!point.instance.ReadyToRemove(tick))
            {
                if (!point.instance.IsDead)
                    living++;
                continue;
            }
            Remove(point);
            point.nextSpawn = tick + EnemyCombatant.ToTicks(point.respawnSeconds);
        }

        foreach (SpawnPoint point in points)
        {
            if (living >= maxLiving)
                break;
            if (point.instance != null || tick < point.nextSpawn || point.prefab == null || point.point == null)
                continue;
            Vector3 position = point.point.position;
            if (!point.prefab.Definition.IsStationary)
            {
                if (!NavMesh.SamplePosition(position, out NavMeshHit hit, 1f, NavMesh.AllAreas))
                {
                    Debug.LogWarning($"[EnemySpawner] {point.point.name} has no navigation surface.", this);
                    point.nextSpawn = tick + EnemyCombatant.ToTicks(point.respawnSeconds);
                    continue;
                }
                position = hit.position;
            }
            point.instance = Instantiate(point.prefab, position, point.point.rotation);
            point.instance.Initialize(game, ++birth, local, point.patrol);
            if (!local)
                point.instance.NetworkObject.Spawn(destroyWithScene: true);
            living++;
        }
    }

    private void OnDisable()
    {
        Clear();
        mode = GameMode.None;
    }

    private void Clear()
    {
        if (points != null)
        {
            foreach (SpawnPoint point in points)
            {
                Remove(point);
                point.nextSpawn = 0;
            }
        }
        if (navigation.valid)
            navigation.Remove();
    }

    private static void Remove(SpawnPoint point)
    {
        if (point.instance == null)
            return;
        if (point.instance.IsSpawned && point.instance.IsServer)
            point.instance.NetworkObject.Despawn();
        else
        {
            point.instance.gameObject.SetActive(false);
            Destroy(point.instance.gameObject);
        }
        point.instance = null;
    }

    private void OnDrawGizmosSelected()
    {
        if (points == null)
            return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(encounterBounds.center, encounterBounds.size);
        foreach (SpawnPoint point in points)
        {
            if (point.prefab == null || point.point == null || point.prefab.Definition == null)
                continue;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(point.point.position, point.prefab.Definition.detectionRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(point.point.position, point.prefab.Definition.leashRadius);
        }
    }
}
