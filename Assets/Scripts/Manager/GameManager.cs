using System;
using Unity.Netcode;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("预制体")]
    [SerializeField] private GameObject playerPrefab;

    [Header("网络连接")]
    [SerializeField] private string clientAddress = "127.0.0.1";
    [SerializeField, Range(1, 65535)] private int networkPort = 7777;
    [SerializeField, Min(1)] private int maxPlayers = 8;
    [SerializeField] private string connectionKey = "MulRPGDemo-v1";

    private NetworkSessionController networkSession;
    private PlayerSpawner playerSpawner;
    private GameFlowController gameFlow;
    private JavaRoomClient javaRoom;

    public GameMode CurrentMode => javaRoom != null && javaRoom.IsJoined
        ? GameMode.JavaRoom
        : gameFlow != null ? gameFlow.CurrentMode : GameMode.None;
    public GameObject CurrentPlayer => CurrentMode == GameMode.JavaRoom ? javaRoom.LocalAvatar : playerSpawner?.CurrentPlayer;
    internal static bool TraceAttackInputs { get; private set; }

    private void Start()
    {
        string[] args = Environment.GetCommandLineArgs();
        if (DedicatedServerOptions.ShouldStart(args))
        {
            Debug.LogError("[GameManager] 联机服务已迁移至 Java。请运行项目根目录的 Start-JavaServer.bat。");
            Application.Quit(2);
            return;
        }

        TraceAttackInputs = Array.IndexOf(args, "-trace-attacks") >= 0;
        for (int i = 0; i + 1 < args.Length; i++)
        {
            if (args[i] == "-java-host")
                SetClientAddress(args[++i]);
            else if (args[i] == "-java-port" && int.TryParse(args[i + 1], out int port) && port > 0 && port <= 65535)
            {
                networkPort = port;
                i++;
            }
        }
        EnsureInitialized();
    }

    private void OnDestroy()
    {
        gameFlow?.Dispose();
        playerSpawner?.Dispose();
        networkSession?.Dispose();
    }

    public void OnStartSinglePlayerButton()
    {
        if (javaRoom != null && javaRoom.IsJoiningOrJoined)
            javaRoom.Leave();
        if (EnsureInitialized())
        {
            gameFlow.StartSinglePlayer();
            if (gameFlow.CurrentMode != GameMode.None)
                UIManager.Instance?.CloseNetworkPanel();
        }
    }

    public void OnStartHostButton()
    {
        JoinJavaRoom("127.0.0.1");
    }

    public void OnStartClientButton()
    {
        JoinJavaRoom(clientAddress);
    }

    private void JoinJavaRoom(string address)
    {
        if (javaRoom == null)
            javaRoom = gameObject.AddComponent<JavaRoomClient>();

        GameObject preview = playerSpawner?.CurrentPlayer;
        if (preview == null)
            preview = FindObjectOfType<PlayerController>()?.gameObject;
        javaRoom.Join(address, networkPort, playerPrefab, preview);
    }

    public void OnShutDownButton()
    {
        if (javaRoom != null && javaRoom.IsJoiningOrJoined)
        {
            javaRoom.Leave();
            return;
        }
        if (EnsureInitialized())
        {
            gameFlow.ShutdownNetwork();
            UIManager.Instance?.OpenNetworkPanel();
        }
    }

    public void SetClientAddress(string address)
    {
        if (!string.IsNullOrWhiteSpace(address))
            clientAddress = address.Trim();
    }

    public void RegisterOwnedNetworkPlayer(GameObject player)
    {
        if (EnsureInitialized())
            playerSpawner.RegisterOwnedNetworkPlayer(player);
    }

    public void UnregisterOwnedNetworkPlayer(GameObject player)
    {
        playerSpawner?.UnregisterOwnedNetworkPlayer(player);
    }

    private bool EnsureInitialized()
    {
        if (gameFlow != null)
            return true;

        NetworkManager manager = NetworkManager.Singleton;
        if (manager == null)
        {
            Debug.LogError("[GameManager] 场景缺少 NetworkManager");
            return false;
        }

        networkSession = new NetworkSessionController(
            manager,
            maxPlayers,
            connectionKey);

        NetworkTickClock.EnsureInstance();
        NetworkPredictionChannel.EnsureInstance();
        playerSpawner = new PlayerSpawner(playerPrefab, networkSession);
        gameFlow = new GameFlowController(networkSession, playerSpawner);
        return true;
    }

    private void OnValidate()
    {
        networkPort = Mathf.Clamp(networkPort, 1, 65535);
        maxPlayers = Mathf.Max(1, maxPlayers);
    }
}
