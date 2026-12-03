using System;
using System.Text;
using Unity.Netcode;
using UnityEngine;

public sealed class NetworkSessionController : IDisposable
{
    private readonly NetworkManager networkManager;
    private readonly int maxPlayers;
    private readonly byte[] connectionKey;

    public event Action<ulong> ClientConnected;
    public event Action ClientStopped;

    public bool IsServer => networkManager != null && networkManager.IsServer;
    public bool IsListening => networkManager != null && networkManager.IsListening;
    public ulong LocalClientId => networkManager != null ? networkManager.LocalClientId : 0;

    public NetworkSessionController(
        NetworkManager networkManager,
        int maxPlayers,
        string connectionKey)
    {
        this.networkManager = networkManager;
        this.maxPlayers = Mathf.Max(1, maxPlayers);
        this.connectionKey = Encoding.UTF8.GetBytes(connectionKey ?? string.Empty);

        ConfigureNetworkManager();
        SubscribeCallbacks();
    }

    public void Shutdown()
    {
        if (networkManager != null && networkManager.IsListening)
            networkManager.Shutdown();
    }

    public void DisconnectClient(ulong clientId)
    {
        if (networkManager != null && networkManager.IsServer)
            networkManager.DisconnectClient(clientId);
    }

    public void Dispose()
    {
        if (networkManager == null)
            return;

        networkManager.OnClientConnectedCallback -= OnClientConnected;
        networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
        networkManager.OnClientStopped -= OnClientStopped;
        networkManager.ConnectionApprovalCallback -= ApprovalCheck;
    }

    private void ConfigureNetworkManager()
    {
        NetworkConfig config = networkManager.NetworkConfig;
        // Version 1 adds the roll state to the compact player snapshots.
        config.ProtocolVersion = 1;
        // Keep the network simulation cadence aligned with the 50 Hz fixed
        // movement step. Transport may still batch packets independently.
        config.TickRate = 50;
        config.ConnectionApproval = true;
        config.ForceSamePrefabs = true;
        config.EnableSceneManagement = true;
        config.EnsureNetworkVariableLengthSafety = true;
        config.RpcHashSize = HashSize.VarIntEightBytes;
        config.ConnectionData = connectionKey;
    }

    private void SubscribeCallbacks()
    {
        networkManager.OnClientConnectedCallback += OnClientConnected;
        networkManager.OnClientDisconnectCallback += OnClientDisconnected;
        networkManager.OnClientStopped += OnClientStopped;
        networkManager.ConnectionApprovalCallback += ApprovalCheck;
    }

    private void OnClientConnected(ulong clientId)
    {
        Debug.Log($"客户端连接, id={clientId}");
        ClientConnected?.Invoke(clientId);
    }

    private void OnClientDisconnected(ulong clientId)
    {
        Debug.Log($"客户端断开, id={clientId}");
    }

    private void OnClientStopped(bool wasHost) => ClientStopped?.Invoke();

    private void ApprovalCheck(
        NetworkManager.ConnectionApprovalRequest request,
        NetworkManager.ConnectionApprovalResponse response)
    {
        bool keyMatches = KeysMatch(request.Payload, connectionKey);
        bool hasCapacity = networkManager.ConnectedClientsIds.Count < maxPlayers;

        response.Approved = keyMatches && hasCapacity;
        response.CreatePlayerObject = false;
        response.Pending = false;
        response.Reason = !keyMatches
            ? "客户端版本或连接密钥不匹配"
            : !hasCapacity
                ? "房间人数已满"
                : string.Empty;
    }

    private static bool KeysMatch(byte[] actual, byte[] expected)
    {
        if (actual == null || actual.Length != expected.Length)
            return false;

        for (int i = 0; i < expected.Length; i++)
        {
            if (actual[i] != expected[i])
                return false;
        }

        return true;
    }
}
