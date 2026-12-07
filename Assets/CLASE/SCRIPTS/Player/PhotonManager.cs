using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;
using System.Threading;
using PlayFab;

public class PhotonManager : MonoBehaviour, INetworkRunnerCallbacks
{
    private NetworkRunner networkRunner;
    public static bool returningToMenu;
    public static string returnMessage;
    public bool activeMatch;
    public bool inputBlocked;
    private bool leavingMatch;
    [SerializeField] private GameObject matchMenuPanel;
    [SerializeField] private TMP_Text matchStatus;
    [SerializeField] private TMP_Text scoreboardText;
    [SerializeField] private TMP_Text personalText;
    [SerializeField] private TMP_Text resultText;
    private ControlPoint controlPoint;
    private float nextHudRefresh;
    private bool resultShown;
    public List<SessionInfo> sessionList = new List<SessionInfo>();
    public UnityEvent onSessionListUpdated = new UnityEvent();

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
    [SerializeField] private TMP_InputField sessionName;
    [SerializeField] private TMP_InputField joinSessionName;
    [SerializeField] private TMP_InputField playerCountInput;
    [SerializeField] private Toggle privateGameToggle;
    [SerializeField] private TMP_Text sessionCodeText;
    [SerializeField] private Button resumeButton;
    [SerializeField] private Button returnButton;
    [SerializeField] private Button exitButton;
    private bool startingMatch;
    [SerializeField] private GameObject sessionCodeCanvas;

    private void Awake()
    {
        if (sessionCodeCanvas != null) sessionCodeCanvas.SetActive(false);
        if (matchMenuPanel != null) matchMenuPanel.SetActive(false);
        if (resumeButton != null) resumeButton.onClick.AddListener(resumeMatch);
        if (returnButton != null) returnButton.onClick.AddListener(returnToMenu);
        if (exitButton != null) exitButton.onClick.AddListener(exitGame);
        MenuUI menuUi = lobbyCanvas.GetComponent<MenuUI>();
        if (resumeButton != null) menuUi.registerButtonSound(resumeButton);
        if (returnButton != null) menuUi.registerButtonSound(returnButton);
        if (exitButton != null) menuUi.registerButtonSound(exitButton);
        NetworkRunner originalRunner = GetComponent<NetworkRunner>();
        if (originalRunner != null) Destroy(originalRunner);
    }

    private void OnDestroy()
    {
        if (networkRunner == null) return;
        networkRunner.RemoveCallbacks(this);
        if (Application.isPlaying && !networkRunner.IsShutdown)
            _ = networkRunner.Shutdown();
    }

    private void createRunner()
    {
        GameObject runnerObject = new GameObject("PhotonRunner");
        networkRunner = runnerObject.AddComponent<NetworkRunner>();
        networkRunner.ProvideInput = true;
        runnerObject.AddComponent<NetworkSceneManagerDefault>();
        runnerObject.AddComponent<NetworkObjectProviderDefault>();
        networkRunner.AddCallbacks(this);
    }

    public async Task<StartGameResult> connectLobby(CancellationToken cancellationToken)
    {
        if (networkRunner == null || networkRunner.IsShutdown) createRunner();
        return await networkRunner.JoinSessionLobby(SessionLobby.Custom,
            "Looby de pruebas para clase", cancellationToken: cancellationToken);
    }

    private async Task StartCustomMatch(GameMode mode)
    {
        if (!lobbyCanvas.GetComponent<MenuUI>().canEnterGame()) return;
        string matchName;
        if (mode == GameMode.Host)
        {
            matchName = sessionName.text.Trim();
            matchName = string.IsNullOrEmpty(matchName) ? GenericFunctions.RandomName(6) : matchName;
            sessionName.text = matchName;
        }
        else
        {
            matchName = joinSessionName.text.Trim();
            if (string.IsNullOrEmpty(matchName))
            {
                lobbyCanvas.GetComponent<MenuUI>().ShowJoinGame();
                lobbyCanvas.GetComponent<MenuUI>().ShowGameNotFound();
                return;
            }
        }

        bool isPrivate = mode == GameMode.Host && privateGameToggle != null && privateGameToggle.isOn;
        await StartMatch(mode, matchName, isPrivate);
    }

    private async Task StartQuickMatch(GameMode mode)
    {
        if (!lobbyCanvas.GetComponent<MenuUI>().canEnterGame()) return;
        string matchName = GenericFunctions.RandomName(6);
        sessionName.text = matchName;
        await StartMatch(mode, matchName, false, 10);
    }

    private async Task StartMatch(GameMode mode, string matchName, bool isPrivate, int playerLimit = 0)
    {
        if (startingMatch || !lobbyCanvas.GetComponent<MenuUI>().canEnterGame()) return;
        startingMatch = true;
        MenuUI menuUi = null;
        try
        {
            menuUi = lobbyCanvas.GetComponent<MenuUI>();
            menuUi.showLoading();

            SceneRef gameScene = SceneRef.FromIndex(0);
            NetworkSceneInfo sceneInfo = new NetworkSceneInfo();

            if (gameScene.IsValid)
            {
                sceneInfo.AddSceneRef(gameScene, LoadSceneMode.Additive);
            }
            else
            {
                throw new Exception("La escena de juego no esta disponible.");
            }

            int maxPlayers = playerLimit > 0 ? playerLimit : 2;
            if (playerLimit == 0 && mode == GameMode.Host && playerCountInput != null)
            {
                if (!int.TryParse(playerCountInput.text, out maxPlayers))
                    maxPlayers = 2;
                maxPlayers = Mathf.Clamp(maxPlayers, 2, 10);
                playerCountInput.text = maxPlayers.ToString();
            }

            var result = await networkRunner.StartGame(new StartGameArgs()
            {
                GameMode = mode,
                SessionName = matchName,
                Scene = sceneInfo,
                PlayerCount = maxPlayers,
                IsVisible = !isPrivate,
                SceneManager = networkRunner.GetComponent<NetworkSceneManagerDefault>(),
                ObjectProvider = networkRunner.GetComponent<NetworkObjectProviderDefault>(),
                EnableClientSessionCreation = false,
                CustomLobbyName = "Looby de pruebas para clase"
            });
            if (!result.Ok)
                throw new Exception("No se pudo conectar a la partida: " + result.ShutdownReason);
            activeMatch = true;
            inputBlocked = false;
            Debug.Log("Codigo de la partida: " + matchName);
            lobbyCanvas.SetActive(false);
            ShowSessionCode(matchName);
        }
        catch (Exception exception)
        {
            Debug.LogWarning(exception.Message);
            if (this != null)
            {
                lobbyCanvas.SetActive(true);
                menuUi.lobbyReady = false;
                await menuUi.connectLobbyAsync();
                menuUi.ShowMainMenu();
                menuUi.showError("No se pudo entrar a la partida. Puede estar llena, cerrada o sin conexion.\n" + exception.Message);
            }
        }
        finally
        {
            if (menuUi != null) menuUi.hideLoading();
            startingMatch = false;
        }
    }

    public void StartGameAsHost()
    {
        _ = StartCustomMatch(GameMode.Host);
    }

    public void StartGameAsClient()
    {
        _ = StartCustomMatch(GameMode.Client);
    }

    public void StartQuickGameAsHost()
    {
        _ = StartQuickMatch(GameMode.Host);
    }

    public void StartQuickGameAsClient()
    {
        MenuUI menuUi = lobbyCanvas.GetComponent<MenuUI>();
        if (startingMatch || !menuUi.canEnterGame()) return;
        foreach (SessionInfo session in sessionList)
        {
            if (!session.IsOpen || !session.IsVisible || session.PlayerCount >= session.MaxPlayers) continue;
            JoinSessionByName(session.Name);
            return;
        }
        menuUi.showError("No hay partidas con espacio. Puedes iniciar una o crear tu propio lobby.");
    }

    public void JoinSessionByName(string matchName)
    {
        if (startingMatch || string.IsNullOrWhiteSpace(matchName)) return;
        joinSessionName.text = matchName;
        _ = StartMatch(GameMode.Client, matchName, false);
    }

    private void ShowSessionCode(string matchName)
    {
        sessionCodeText.text = "SALA / CODIGO\n" + matchName;
        matchMenuPanel.SetActive(false);
        sessionCodeCanvas.SetActive(true);
    }

    private void Update()
    {
        if (!activeMatch || leavingMatch) return;
        if (controlPoint == null) controlPoint = FindFirstObjectByType<ControlPoint>();
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame &&
            controlPoint != null && !controlPoint.roundFinished)
        {
            inputBlocked = !inputBlocked;
            matchMenuPanel.SetActive(inputBlocked);
            Cursor.lockState = inputBlocked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = inputBlocked;
        }
        if (Time.unscaledTime < nextHudRefresh) return;
        nextHudRefresh = Time.unscaledTime + 0.15f;
        if (controlPoint == null || matchStatus == null) return;
        matchStatus.text = controlPoint.matchStarted
            ? "AZUL " + Mathf.FloorToInt(controlPoint.blueScore) + "% | ROJO " + Mathf.FloorToInt(controlPoint.redScore) + "%"
            : "Esperando jugadores";
        if (controlPoint.matchStarted && !controlPoint.roundFinished)
            matchStatus.text += controlPoint.pointContested ? "\nPunto disputado" : "\nCaptura el punto para llegar al 100%";
        string scoreboard = "JUGADOR       KILLS/MUERTES\n";
        PlayerIdentity localPlayer = null;
        foreach (PlayerIdentity identity in FindObjectsByType<PlayerIdentity>(FindObjectsSortMode.None))
        {
            if (identity.Object == null || !identity.Object.IsValid || identity.Runner != networkRunner) continue;
            int index = identity.playerNumber - 1;
            if (index < 0 || index >= 10) continue;
            scoreboard += (identity.teamNumber == 1 ? "Azul " : "Rojo ") + identity.playerName + "  " +
                controlPoint.matchKills[index] + " / " + controlPoint.matchDeaths[index] + "\n";
            if (identity.HasInputAuthority) localPlayer = identity;
        }
        scoreboardText.text = scoreboard;
        PlayfabManager playerData = lobbyCanvas.GetComponent<PlayfabManager>();
        personalText.text = "WASD: mover | Shift: correr | Clic derecho: disparar | Esc: pausa";
        if (localPlayer != null)
        {
            PlayerHealth health = localPlayer.GetComponent<PlayerHealth>();
            personalText.text = "Equipo " + (localPlayer.teamNumber == 1 ? "azul" : "rojo") +
                " | Vida: " + health.currentHealth + " | Kills: " + playerData.kills + " | Muertes: " + playerData.deaths +
                "\n" + personalText.text;
        }
        if (controlPoint.roundFinished && !resultShown)
        {
            inputBlocked = true;
            resultShown = true;
            int localTeam = localPlayer != null ? localPlayer.teamNumber : 0;
            resultText.text = (localTeam == controlPoint.winningTeam ? "VICTORIA" : "DERROTA") +
                "\nGanador: equipo " + (controlPoint.winningTeam == 1 ? "azul" : "rojo") +
                " | Perdedor: equipo " + (controlPoint.winningTeam == 1 ? "rojo" : "azul");
            matchMenuPanel.transform.Find("Continuar").gameObject.SetActive(false);
            matchMenuPanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void resumeMatch()
    {
        if (controlPoint != null && controlPoint.roundFinished) return;
        inputBlocked = false;
        matchMenuPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void returnToMenu()
    {
        _ = returnToMenuAsync(null);
    }

    private async Task returnToMenuAsync(string message)
    {
        if (leavingMatch) return;
        leavingMatch = true;
        inputBlocked = true;
        returningToMenu = true;
        returnMessage = message;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        try
        {
            await lobbyCanvas.GetComponent<PlayfabManager>().saveCombatDataAsync();
        }
        catch (Exception exception)
        {
            returnMessage = "No se pudieron guardar tus ultimos datos. " + exception.Message;
        }
        try
        {
            if (networkRunner != null && !networkRunner.IsShutdown) await networkRunner.Shutdown();
        }
        catch (Exception exception)
        {
            Debug.LogWarning(exception.Message);
        }
        if (this != null) SceneManager.LoadScene(0);
    }

    private async void exitGame()
    {
        await exitGameAsync();
    }

    public async Task exitGameAsync()
    {
        if (leavingMatch) return;
        leavingMatch = true;
        inputBlocked = true;
        try
        {
            await lobbyCanvas.GetComponent<PlayfabManager>().saveCombatDataAsync();
        }
        catch (Exception exception)
        {
            leavingMatch = false;
            lobbyCanvas.GetComponent<MenuUI>().showError("No se pudo guardar antes de salir. Intentalo de nuevo. " + exception.Message);
            return;
        }
        if (networkRunner != null && !networkRunner.IsShutdown) await networkRunner.Shutdown();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        if (runner.IsServer)
        {
            if (playerSpawnIndexes.ContainsKey(player)) return;
            if (players.Count >= Mathf.Min(10, runner.SessionInfo.MaxPlayers)) return;

            int blueCount = 0;
            int redCount = 0;
            foreach (int index in playerSpawnIndexes.Values)
            {
                if (index % 2 == 0) blueCount++;
                else redCount++;
            }

            int teamNumber = blueCount <= redCount ? 1 : 2;
            if ((teamNumber == 1 && blueCount >= 5) ||
                (teamNumber == 2 && redCount >= 5)) return;

            int spawnIndex = teamNumber - 1;
            while (playerSpawnIndexes.ContainsValue(spawnIndex)) spawnIndex += 2;
            if (spawnIndex >= 10) return;

            playerSpawnIndexes[player] = spawnIndex;
            ControlPoint point = FindFirstObjectByType<ControlPoint>();
            if (point != null && point.Object != null && point.Object.IsValid) point.clearPlayerScore(spawnIndex + 1);
            Transform spawnPoint = spawnIndex % 2 == 0 ? player1Spawn : player2Spawn;
            int spawnSlot = spawnIndex / 2;
            float spawnOffset = spawnSlot == 0 ? 0f :
                ((spawnSlot + 1) / 2) * (spawnSlot % 2 == 1 ? 2.5f : -2.5f);

            NetworkObject playerObject = runner.Spawn(
                playerPrefab,
                spawnPoint.position + spawnPoint.right * spawnOffset,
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

        if (players.TryGetValue(player, out NetworkObject existingPlayer) &&
            existingPlayer != null && existingPlayer.IsValid) return;

        int spawnIndex = playerSpawnIndexes[player];
        Transform spawnPoint = spawnIndex % 2 == 0 ? player1Spawn : player2Spawn;
        int spawnSlot = spawnIndex / 2;
        float spawnOffset = spawnSlot == 0 ? 0f :
            ((spawnSlot + 1) / 2) * (spawnSlot % 2 == 1 ? 2.5f : -2.5f);

        NetworkObject playerObject = networkRunner.Spawn(
            playerPrefab,
            spawnPoint.position + spawnPoint.right * spawnOffset,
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
        if (InputManager.Instance == null || inputBlocked)
        {
            input.Set(default(NetworkInfoData));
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
        if (sessionCodeCanvas != null) sessionCodeCanvas.SetActive(false);
        if (activeMatch && !leavingMatch)
            _ = returnToMenuAsync("Se perdio la conexion con la partida o el host se salio.");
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
            if (playerObject != null && playerObject.IsValid)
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
        this.sessionList = sessionList.FindAll(session => session.IsOpen && session.IsVisible && session.PlayerCount < session.MaxPlayers);
        onSessionListUpdated.Invoke();
    }

    public void OnShutdown(
        NetworkRunner runner,
        ShutdownReason shutdownReason)
    {
        if (sessionCodeCanvas != null) sessionCodeCanvas.SetActive(false);
        if (activeMatch && !leavingMatch)
            _ = returnToMenuAsync("Se perdio la conexion con la partida o el host se salio.");
    }

    public void OnUserSimulationMessage(
        NetworkRunner runner,
        SimulationMessagePtr message)
    {
    }

    public void CreateGame()
    {
        if (lobbyCanvas != null)
        {
            lobbyCanvas.SetActive(false);
        }
    }

    public void JoinGame()
    {
        if (lobbyCanvas != null)
        {
            lobbyCanvas.SetActive(false);
        }
    }
}
