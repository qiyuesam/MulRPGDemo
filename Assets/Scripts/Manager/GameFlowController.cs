using System;
using UnityEngine;

public enum GameMode
{
    None,
    Local,
    Host,
    Client,
    Server,
    JavaRoom
}

public sealed class GameFlowController : IDisposable
{
    private readonly NetworkSessionController networkSession;
    private readonly PlayerSpawner playerSpawner;
    private bool suppressDisconnectFallback;

    public GameMode CurrentMode { get; private set; } = GameMode.None;

    public GameFlowController(
        NetworkSessionController networkSession,
        PlayerSpawner playerSpawner)
    {
        this.networkSession = networkSession;
        this.playerSpawner = playerSpawner;
        networkSession.ClientStopped += OnClientStopped;
    }

    public void StartSinglePlayer()
    {
        if (CurrentMode == GameMode.Local)
            return;

        if (IsNetworkMode(CurrentMode))
            StopNetworkSession();

        EnterLocalMode(false);
    }

    public void ShutdownNetwork()
    {
        if (!IsNetworkMode(CurrentMode))
            return;

        bool dedicated = CurrentMode == GameMode.Server;
        StopNetworkSession();
        if (!dedicated)
            EnterLocalMode(false);
    }

    public void Dispose()
    {
        networkSession.ClientStopped -= OnClientStopped;
    }

    private void StopNetworkSession()
    {
        suppressDisconnectFallback = true;
        CurrentMode = GameMode.None;

        try
        {
            networkSession.Shutdown();
        }
        finally
        {
            suppressDisconnectFallback = false;
        }
    }

    private void OnClientStopped()
    {
        if (suppressDisconnectFallback || (CurrentMode != GameMode.Client && CurrentMode != GameMode.Host))
            return;

        // NGO reports the server's ID on a transport disconnect. Wait for
        // session shutdown so its scene objects have already been despawned.
        EnterLocalMode(false);
        UIManager.Instance?.OpenNetworkPanel();
    }

    private void EnterLocalMode(bool stopNetworkFirst)
    {
        if (stopNetworkFirst && networkSession.IsListening)
            StopNetworkSession();

        playerSpawner.ClearCurrentPlayerReference();
        playerSpawner.SpawnLocalPlayer();
        CurrentMode = GameMode.Local;
        Debug.Log("[GameFlow] 已进入本地模式");
    }

    private static bool IsNetworkMode(GameMode mode)
    {
        return mode == GameMode.Host || mode == GameMode.Client || mode == GameMode.Server;
    }
}
