using Fusion;
using TMPro;
using UnityEngine;

public class ControlPoint : NetworkBehaviour
{
    [SerializeField] private float maxScore = 100f;
    [SerializeField] private float scoreSpeed = 10f;
    [SerializeField] private TMP_Text winnerText;

    private bool player1Inside;
    private bool player2Inside;
    private BoxCollider controlPointCollider;
    private Collider player1Collider;
    private Collider player2Collider;
    private NetworkObject player1Object;
    private NetworkObject player2Object;

    private float player1Score;
    private float player2Score;

    private int lastPlayer1Score = -1;
    private int lastPlayer2Score = -1;
    public bool roundFinished;
    public bool matchStarted;
    public int winningTeam;
    public float blueScore;
    public float redScore;
    public bool pointContested;
    public int[] matchKills = new int[10];
    public int[] matchDeaths = new int[10];

    public override void Spawned()
    {
        roundFinished = false;
        controlPointCollider = GetComponent<BoxCollider>();

        if (winnerText != null)
        {
            winnerText.text = string.Empty;
            winnerText.gameObject.SetActive(false);
        }

        if (!HasStateAuthority) requestStateRPC();
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || roundFinished)
        {
            return;
        }

        bool previousPlayer1Inside = player1Inside;
        bool previousPlayer2Inside = player2Inside;
        bool previousMatchStarted = matchStarted;
        validatePlayersInside();
        if (previousPlayer1Inside != player1Inside || previousPlayer2Inside != player2Inside ||
            previousMatchStarted != matchStarted)
            syncScoreRPC(player1Score, player2Score, player1Inside, player2Inside, matchStarted);
        if (!matchStarted || roundFinished) return;

        float scoreAmount = scoreSpeed * Runner.DeltaTime;
        bool scoreChanged = false;

        if (player1Inside && !player2Inside)
        {
            if (player2Score > 0f)
            {
                player2Score = Mathf.Clamp(player2Score - scoreAmount, 0f, maxScore);
                scoreChanged = true;
            }
            else if (player1Score < maxScore)
            {
                player1Score = Mathf.Clamp(player1Score + scoreAmount, 0f, maxScore);
                scoreChanged = true;
            }
        }
        else if (player2Inside && !player1Inside)
        {
            if (player1Score > 0f)
            {
                player1Score = Mathf.Clamp(player1Score - scoreAmount, 0f, maxScore);
                scoreChanged = true;
            }
            else if (player2Score < maxScore)
            {
                player2Score = Mathf.Clamp(player2Score + scoreAmount, 0f, maxScore);
                scoreChanged = true;
            }
        }

        if (scoreChanged)
        {
            syncScoreRPC(player1Score, player2Score, player1Inside, player2Inside, matchStarted);
            logScores();

            if (player1Score >= maxScore)
            {
                finishRound(1);
            }
            else if (player2Score >= maxScore)
            {
                finishRound(2);
            }
        }
    }

    private void finishRound(int winnerNumber)
    {
        if (roundFinished)
        {
            return;
        }

        roundFinished = true;
        showWinnerRPC(winnerNumber);
    }

    private void logScores()
    {
        int currentPlayer1Score = Mathf.FloorToInt(player1Score);
        int currentPlayer2Score = Mathf.FloorToInt(player2Score);

        if (currentPlayer1Score == lastPlayer1Score &&
            currentPlayer2Score == lastPlayer2Score)
        {
            return;
        }

        lastPlayer1Score = currentPlayer1Score;
        lastPlayer2Score = currentPlayer2Score;

        Debug.Log($"Equipo azul: {currentPlayer1Score} | Equipo rojo: {currentPlayer2Score}");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!HasStateAuthority || roundFinished) return;
        validatePlayersInside();
        syncScoreRPC(player1Score, player2Score, player1Inside, player2Inside, matchStarted);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!HasStateAuthority || roundFinished) return;
        validatePlayersInside();
        syncScoreRPC(player1Score, player2Score, player1Inside, player2Inside, matchStarted);
    }

    private void validatePlayersInside()
    {
        player1Inside = false;
        player2Inside = false;
        player1Collider = null;
        player2Collider = null;
        player1Object = null;
        player2Object = null;
        bool bluePresent = false;
        bool redPresent = false;

        foreach (PlayerIdentity playerIdentity in FindObjectsByType<PlayerIdentity>(FindObjectsSortMode.None))
        {
            NetworkObject playerObject = playerIdentity.Object;
            if (playerObject == null || !playerObject.IsValid || playerIdentity.Runner != Runner ||
                !playerObject.IsInSimulation) continue;
            bool connected = false;
            foreach (PlayerRef player in Runner.ActivePlayers)
            {
                if (player == playerObject.InputAuthority)
                {
                    connected = true;
                    break;
                }
            }
            if (!connected) continue;
            if (playerIdentity.teamNumber == 1) bluePresent = true;
            else if (playerIdentity.teamNumber == 2) redPresent = true;
            else continue;

            foreach (Collider playerCollider in playerIdentity.GetComponentsInChildren<Collider>())
            {
                if (!isPlayerStillInside(playerObject, playerCollider)) continue;
                if (playerIdentity.teamNumber == 1)
                {
                    player1Inside = true;
                    player1Collider = playerCollider;
                    player1Object = playerObject;
                }
                else
                {
                    player2Inside = true;
                    player2Collider = playerCollider;
                    player2Object = playerObject;
                }
                break;
            }
        }

        if (bluePresent && redPresent) matchStarted = true;
        else if (matchStarted && (bluePresent || redPresent)) finishRound(bluePresent ? 1 : 2);
    }

    private bool isPlayerStillInside(NetworkObject playerObject, Collider playerCollider)
    {
        if (controlPointCollider == null ||
            !controlPointCollider.enabled ||
            playerObject == null ||
            !playerObject.IsValid ||
            !playerObject.IsInSimulation ||
            !playerObject.gameObject.activeInHierarchy ||
            playerCollider == null ||
            !playerCollider.enabled ||
            !playerCollider.gameObject.activeInHierarchy)
        {
            return false;
        }

        return controlPointCollider.bounds.Intersects(playerCollider.bounds);
    }

    public void recordElimination(PlayerIdentity attacker, PlayerIdentity victim)
    {
        if (!HasStateAuthority || !matchStarted || roundFinished || victim == null) return;
        int victimIndex = victim.playerNumber - 1;
        if (victimIndex < 0 || victimIndex >= 10) return;
        matchDeaths[victimIndex]++;
        syncPlayerScoreRPC(victimIndex, matchKills[victimIndex], matchDeaths[victimIndex]);
        recordPersonalCombatRPC(victim.Object.InputAuthority, false);
        if (attacker == null || attacker == victim || attacker.teamNumber == victim.teamNumber) return;
        int attackerIndex = attacker.playerNumber - 1;
        if (attackerIndex < 0 || attackerIndex >= 10) return;
        matchKills[attackerIndex]++;
        syncPlayerScoreRPC(attackerIndex, matchKills[attackerIndex], matchDeaths[attackerIndex]);
        recordPersonalCombatRPC(attacker.Object.InputAuthority, true);
    }

    public void clearPlayerScore(int number)
    {
        if (!HasStateAuthority || number < 1 || number > 10) return;
        syncPlayerScoreRPC(number - 1, 0, 0);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void syncPlayerScoreRPC(int index, int kills, int deaths)
    {
        if (index < 0 || index >= 10) return;
        matchKills[index] = kills;
        matchDeaths[index] = deaths;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void recordPersonalCombatRPC(PlayerRef player, bool earnedKill)
    {
        if (Runner.LocalPlayer != player) return;
        PlayfabManager manager = FindFirstObjectByType<PlayfabManager>(FindObjectsInactive.Include);
        if (manager != null) manager.recordCombat(earnedKill);
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void requestStateRPC()
    {
        syncScoreRPC(player1Score, player2Score, player1Inside, player2Inside, matchStarted);
        if (roundFinished) showWinnerRPC(winningTeam);
        for (int i = 0; i < 10; i++) syncPlayerScoreRPC(i, matchKills[i], matchDeaths[i]);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void syncScoreRPC(float newPlayer1Score, float newPlayer2Score,
        bool newPlayer1Inside, bool newPlayer2Inside, bool newMatchStarted)
    {
        player1Score = newPlayer1Score;
        player2Score = newPlayer2Score;
        player1Inside = newPlayer1Inside;
        player2Inside = newPlayer2Inside;
        matchStarted = newMatchStarted;
        blueScore = newPlayer1Score;
        redScore = newPlayer2Score;
        pointContested = newPlayer1Inside && newPlayer2Inside;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void showWinnerRPC(int winnerNumber)
    {
        roundFinished = true;
        winningTeam = winnerNumber;

        if (winnerText == null)
        {
            return;
        }

        winnerText.text = winnerNumber == 1 ? "EQUIPO AZUL GANO" : "EQUIPO ROJO GANO";
        winnerText.gameObject.SetActive(true);
    }
}
