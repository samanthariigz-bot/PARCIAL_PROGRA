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

public class PhotonManager : MonoBehaviour, INetworkRunnerCallbacks
{
    private NetworkRunner networkRunner;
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
    private bool startingMatch;
    private GameObject sessionCodeCanvas;

    private void Awake()
    {
        networkRunner = GetComponent<NetworkRunner>();
        networkRunner.AddCallbacks(this);
    }

    private async Task StartCustomMatch(GameMode mode)
    {
        string matchName;
        if (mode == GameMode.Host)
        {
            matchName = sessionName.text.Trim();
            matchName = string.IsNullOrEmpty(matchName) ? GenericFunctions.RandomName(5) : matchName;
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
        string matchName = GenericFunctions.RandomName(5);
        sessionName.text = matchName;
        await StartMatch(mode, matchName, false);
    }

    private async Task StartMatch(GameMode mode, string matchName, bool isPrivate)
    {
        if (startingMatch) return;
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
                Debug.LogError("Escena no valida");
                return;
            }

            int maxPlayers = 2;
            if (mode == GameMode.Host && playerCountInput != null)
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
                EnableClientSessionCreation = false,
                CustomLobbyName = "Looby de pruebas para clase"
            });
            if (!result.Ok)
            {
                Debug.LogWarning("No se pudo iniciar la partida: " + result.ShutdownReason);
                if (mode == GameMode.Client)
                {
                    lobbyCanvas.GetComponent<MenuUI>().ShowJoinGame();
                    lobbyCanvas.GetComponent<MenuUI>().ShowGameNotFound();
                }
                return;
            }
            Debug.Log("Codigo de la partida: " + matchName);
            lobbyCanvas.SetActive(false);
            ShowSessionCode(matchName);
        }
        catch (Exception exception)
        {
            Debug.LogException(exception, this);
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

    public void JoinSessionByName(string matchName)
    {
        if (startingMatch || string.IsNullOrWhiteSpace(matchName)) return;
        joinSessionName.text = matchName;
        _ = StartMatch(GameMode.Client, matchName, false);
    }

    private void ShowSessionCode(string matchName)
    {
        if (sessionCodeCanvas != null) Destroy(sessionCodeCanvas);

        sessionCodeCanvas = new GameObject("SessionCodeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        sessionCodeCanvas.transform.SetParent(transform, false);
        Canvas canvas = sessionCodeCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = sessionCodeCanvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = new GameObject("SessionCodePanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(sessionCodeCanvas.transform, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = Vector2.one;
        panelRect.pivot = Vector2.one;
        panelRect.anchoredPosition = new Vector2(-24f, -24f);
        panelRect.sizeDelta = new Vector2(500f, 90f);
        Image background = panel.GetComponent<Image>();
        background.color = new Color(0.04f, 0.05f, 0.08f, 0.85f);
        background.raycastTarget = false;

        GameObject label = new GameObject("SessionCodeText", typeof(RectTransform), typeof(TextMeshProUGUI));
        label.transform.SetParent(panel.transform, false);
        TextMeshProUGUI text = label.GetComponent<TextMeshProUGUI>();
        text.rectTransform.anchorMin = Vector2.zero;
        text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(16f, 8f);
        text.rectTransform.offsetMax = new Vector2(-16f, -8f);
        text.raycastTarget = false;
        text.richText = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = 16f;
        text.fontSizeMax = 28f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.text = "SALA / CODIGO\n" + matchName;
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
        if (sessionCodeCanvas != null) sessionCodeCanvas.SetActive(false);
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
        this.sessionList = new List<SessionInfo>(sessionList);
        onSessionListUpdated.Invoke();
    }

    public void OnShutdown(
        NetworkRunner runner,
        ShutdownReason shutdownReason)
    {
        if (sessionCodeCanvas != null) sessionCodeCanvas.SetActive(false);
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
