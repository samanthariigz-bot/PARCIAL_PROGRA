using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

public class PhotonManager : MonoBehaviour, INetworkRunnerCallbacks
{
    private NetworkRunner networkRunner;

    [SerializeField] private UnityEvent onPlayerJoined;
    [SerializeField] private NetworkPrefabRef playerPrefab;

    [SerializeField]
    private Dictionary<PlayerRef, NetworkObject> players =
        new Dictionary<PlayerRef, NetworkObject>();

    [SerializeField]
    private Dictionary<PlayerRef, int> playerSpawnIndexes =
        new Dictionary<PlayerRef, int>();

    [Header("Spawn Points")]
    [SerializeField] private Transform player1Spawn;
    [SerializeField] private Transform player2Spawn;

    [SerializeField] private GameObject menuPanel;

    [Header("UI References")]
    [SerializeField] private GameObject lobbyCanvas;

    private void Awake()
    {
        networkRunner = GetComponent<NetworkRunner>();
    }

    private async Task StartGame(GameMode mode)
    {
        SceneRef gameScene = SceneRef.FromIndex(0);
        NetworkSceneInfo sceneInfo = new NetworkSceneInfo();

        if (gameScene.IsValid)
        {
            sceneInfo.AddSceneRef(gameScene, LoadSceneMode.Additive);
        }
        else
        {
            Debug.LogError("Escena no valida");
        }

        await networkRunner.StartGame(new StartGameArgs()
        {
            GameMode = mode,
            SessionName = "00001",
            Scene = sceneInfo,
            CustomLobbyName = "Looby de pruebas para clase"
        });
    }

    public void StartGameAsHost()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        _ = StartGame(GameMode.Host);
    }

    public void StartGameAsClient()
    {
        if (menuPanel != null)
        {
            menuPanel.SetActive(false);
        }

        _ = StartGame(GameMode.Client);
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (runner.IsServer)
        {
            if (players.Count >= 2)
            {
                Debug.LogWarning("La partida ya tiene 2 jugadores");
                return;
            }

            int spawnIndex = players.Count;

            playerSpawnIndexes[player] = spawnIndex;

            Transform spawnPoint;

            if (spawnIndex == 0)
            {
                spawnPoint = player1Spawn;
            }
            else
            {
                spawnPoint = player2Spawn;
            }

            NetworkObject playerObject = runner.Spawn(
                playerPrefab,
                spawnPoint.position,
                spawnPoint.rotation,
                player
            );

            PlayerIdentity playerIdentity =
                playerObject.GetComponent<PlayerIdentity>();

            if (playerIdentity != null)
            {
                playerIdentity.SetPlayerNumber(spawnIndex + 1);
            }

            players.Add(player, playerObject);

            Debug.Log($"Jugador {spawnIndex + 1} conectado");
        }

        onPlayerJoined?.Invoke();
    }

    public void RespawnPlayer(PlayerRef player)
    {
        if (!networkRunner.IsServer)
        {
            return;
        }

        if (!playerSpawnIndexes.ContainsKey(player))
        {
            return;
        }

        int spawnIndex = playerSpawnIndexes[player];

        Transform spawnPoint;

        if (spawnIndex == 0)
        {
            spawnPoint = player1Spawn;
        }
        else
        {
            spawnPoint = player2Spawn;
        }

        NetworkObject playerObject = networkRunner.Spawn(
            playerPrefab,
            spawnPoint.position,
            spawnPoint.rotation,
            player
        );

        PlayerIdentity playerIdentity =
            playerObject.GetComponent<PlayerIdentity>();

        if (playerIdentity != null)
        {
            playerIdentity.SetPlayerNumber(spawnIndex + 1);
        }

        players[player] = playerObject;

        Debug.Log($"Jugador {spawnIndex + 1} respawneo");
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        if (InputManager.Instance == null)
        {
            return;
        }

        NetworkInfoData data = new NetworkInfoData()
        {
            movementAxis = InputManager.Instance.GetMoveInput(),
            runInputPressed = InputManager.Instance.WasRunInputPressed(),
            movingBackwards = InputManager.Instance.IsMovingBackwards(),
            movingOnXAxis = InputManager.Instance.IsMovingOnXAxis(),

            mouseDeltaX =
                InputManager.Instance.GetMouseDelta().x,

            mouseDeltaY =
                InputManager.Instance.GetMouseDelta().y,

            isFiring = InputManager.Instance.consumeFireInput()
        };

        input.Set(data);
    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
    }

    public void OnConnectFailed(
        NetworkRunner runner,
        NetAddress remoteAddress,
        NetConnectFailedReason reason)
    {
    }

    public void OnConnectRequest(
        NetworkRunner runner,
        NetworkRunnerCallbackArgs.ConnectRequest request,
        byte[] token)
    {
    }

    public void OnCustomAuthenticationResponse(
        NetworkRunner runner,
        Dictionary<string, object> data)
    {
    }

    public void OnDisconnectedFromServer(
        NetworkRunner runner,
        NetDisconnectReason reason)
    {
    }

    public void OnHostMigration(
        NetworkRunner runner,
        HostMigrationToken hostMigrationToken)
    {
    }

    public void OnInputMissing(
        NetworkRunner runner,
        PlayerRef player,
        NetworkInput input)
    {
    }

    public void OnObjectEnterAOI(
        NetworkRunner runner,
        NetworkObject obj,
        PlayerRef player)
    {
    }

    public void OnObjectExitAOI(
        NetworkRunner runner,
        NetworkObject obj,
        PlayerRef player)
    {
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (!runner.IsServer)
        {
            return;
        }

        if (players.TryGetValue(player, out NetworkObject playerObject))
        {
            if (playerObject != null)
            {
                runner.Despawn(playerObject);
            }

            players.Remove(player);
        }

        playerSpawnIndexes.Remove(player);
    }

    public void OnReliableDataProgress(
        NetworkRunner runner,
        PlayerRef player,
        ReliableKey key,
        float progress)
    {
    }

    public void OnReliableDataReceived(
        NetworkRunner runner,
        PlayerRef player,
        ReliableKey key,
        ArraySegment<byte> data)
    {
    }

    public void OnReliableDataReceived(
        NetworkRunner runner,
        PlayerRef player,
        ReliableKey key,
        System.ReadOnlySpan<byte> data)
    {
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
    }

    public void OnSessionListUpdated(
        NetworkRunner runner,
        List<SessionInfo> sessionList)
    {
    }

    public void OnShutdown(
        NetworkRunner runner,
        ShutdownReason shutdownReason)
    {
    }

    public void OnUserSimulationMessage(
        NetworkRunner runner,
        SimulationMessagePtr message)
    {
    }

    public async void CreateGame()
    {
        if (lobbyCanvas != null)
        {
            lobbyCanvas.SetActive(false);
        }
    }

    public async void JoinGame()
    {
        if (lobbyCanvas != null)
        {
            lobbyCanvas.SetActive(false);
        }
    }
}
