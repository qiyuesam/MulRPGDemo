using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Inventory), typeof(PlayerStats))]
public sealed class EnemyLoot : NetworkBehaviour
{
    private sealed class Batch
    {
        public Vector3 Position;
        public uint Expiry;
        public List<EnemyDrop> Items;
    }

    [SerializeField] private Material markerMaterial;

    private readonly Dictionary<int, Batch> pending = new Dictionary<int, Batch>();
    private readonly Dictionary<int, EnemyLootMarker> markers = new Dictionary<int, EnemyLootMarker>();
    private readonly List<int> expired = new List<int>();
    private Inventory inventory;
    private PlayerStats stats;
    private string feedback;
    private float feedbackUntil;

    private void Awake()
    {
        inventory = GetComponent<Inventory>();
        stats = GetComponent<PlayerStats>();
    }

    internal void Offer(int birth, Vector3 position, EnemyDrop[] drops, uint tick)
    {
        if ((IsSpawned && !IsServer) || drops == null || pending.ContainsKey(birth))
            return;
        var items = new List<EnemyDrop>(drops.Length);
        foreach (EnemyDrop drop in drops)
        {
            if (drop != null && drop.chance > 0f && Random.value <= drop.chance)
                items.Add(drop);
        }
        if (items.Count == 0)
            return;
        pending.Add(birth, new Batch
        {
            Position = position,
            Expiry = tick + EnemyCombatant.ToTicks(60f),
            Items = items
        });
        if (IsSpawned && !IsOwner)
            ShowClientRpc(birth, position, OwnerRpc());
        else
            Show(birth, position);
    }

    internal void RequestClaim(int birth)
    {
        if (!IsSpawned || IsServer)
            Claim(birth);
        else if (IsOwner)
            ClaimServerRpc(birth);
    }

    [ServerRpc(RequireOwnership = true)]
    private void ClaimServerRpc(int birth) => Claim(birth);

    private void Claim(int birth)
    {
        if ((IsSpawned && !IsServer) || stats.IsDead ||
            !pending.TryGetValue(birth, out Batch batch) ||
            NetworkTickClock.Instance.CurrentTick >= batch.Expiry ||
            (batch.Position - transform.position).sqrMagnitude > 9f)
            return;

        // Simulate the whole batch against a copy before changing live slots.
        InventoryData data = inventory.data;
        ItemDatabase database = inventory.Database;
        var simulation = new InventoryData();
        if (database == null || !simulation.TryFromJson(data.ToJson(), database, out _, notify: false))
            return;
        foreach (EnemyDrop item in batch.Items)
        {
            if (!simulation.CanAddItem(database, item.itemId, item.count))
            {
                NotifyClaim(false);
                return;
            }
            simulation.AddItem(database, item.itemId, item.count);
        }

        // Capacity was checked on the same authority thread. Remove the claim
        // before inventory callbacks can re-enter interaction code.
        Remove(birth);
        data.BeginBatch();
        try
        {
            foreach (EnemyDrop item in batch.Items)
                data.AddItem(database, item.itemId, item.count);
        }
        finally
        {
            data.EndBatch();
        }
        foreach (EnemyDrop item in batch.Items)
            QuestManager.Publish(QuestEvent.ItemAdded(gameObject, item.itemId, item.count));
        NotifyClaim(true);
    }

    private void FixedUpdate()
    {
        if (pending.Count == 0 || (IsSpawned && !IsServer) || NetworkTickClock.Instance == null)
            return;
        uint tick = NetworkTickClock.Instance.CurrentTick;
        expired.Clear();
        foreach (KeyValuePair<int, Batch> entry in pending)
        {
            if (tick >= entry.Value.Expiry)
                expired.Add(entry.Key);
        }
        foreach (int birth in expired)
            Remove(birth);
    }

    private void Remove(int birth)
    {
        pending.Remove(birth);
        if (IsSpawned && !IsOwner)
            HideClientRpc(birth, OwnerRpc());
        else
            Hide(birth);
    }

    private ClientRpcParams OwnerRpc() => new ClientRpcParams
    {
        Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } }
    };

    [ClientRpc]
    private void ShowClientRpc(int birth, Vector3 position, ClientRpcParams rpc = default) => Show(birth, position);

    [ClientRpc]
    private void HideClientRpc(int birth, ClientRpcParams rpc = default) => Hide(birth);

    [ClientRpc]
    private void ClaimFeedbackClientRpc(bool success, ClientRpcParams rpc = default) => SetFeedback(success);

    private void NotifyClaim(bool success)
    {
        if (IsSpawned && !IsOwner)
            ClaimFeedbackClientRpc(success, OwnerRpc());
        else
            SetFeedback(success);
    }

    private void SetFeedback(bool success)
    {
        feedback = success ? "已领取个人掉落" : "背包空间不足，腾出空间后可再次领取";
        feedbackUntil = Time.unscaledTime + 3f;
    }

    private void Show(int birth, Vector3 position)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || markers.ContainsKey(birth))
            return;
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        visual.name = "个人掉落";
        visual.transform.position = position + Vector3.up * 0.35f;
        visual.transform.localScale = Vector3.one * 0.55f;
        if (markerMaterial != null)
            visual.GetComponent<Renderer>().sharedMaterial = markerMaterial;
        visual.GetComponent<Collider>().isTrigger = true;
        EnemyLootMarker marker = visual.AddComponent<EnemyLootMarker>();
        marker.Initialize(this, birth);
        markers.Add(birth, marker);
    }

    private void Hide(int birth)
    {
        if (markers.TryGetValue(birth, out EnemyLootMarker marker))
        {
            markers.Remove(birth);
            marker.gameObject.SetActive(false);
            Destroy(marker.gameObject);
        }
    }

    private void OnGUI()
    {
        if (Time.unscaledTime < feedbackUntil)
            GUI.Box(new Rect((Screen.width - 320f) * 0.5f, Screen.height * 0.73f, 320f, 30f), feedback);
    }

    public override void OnNetworkSpawn()
    {
        Clear();
        base.OnNetworkSpawn();
    }

    public override void OnNetworkDespawn()
    {
        Clear();
        base.OnNetworkDespawn();
    }

    public override void OnDestroy()
    {
        Clear();
        base.OnDestroy();
    }

    private void Clear()
    {
        pending.Clear();
        foreach (EnemyLootMarker marker in markers.Values)
        {
            if (marker != null)
                Destroy(marker.gameObject);
        }
        markers.Clear();
        feedbackUntil = 0;
    }
}
