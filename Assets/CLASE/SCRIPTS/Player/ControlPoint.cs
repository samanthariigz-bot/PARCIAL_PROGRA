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
    private bool roundFinished;

    public override void Spawned()
    {
        roundFinished = false;
        controlPointCollider = GetComponent<BoxCollider>();

        if (winnerText != null)
        {
            winnerText.text = string.Empty;
            winnerText.gameObject.SetActive(false);
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || roundFinished)
        {
            return;
        }

        validatePlayersInside();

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
            syncScoreRPC(player1Score, player2Score);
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

        Debug.Log($"Jugador 1: {currentPlayer1Score} | Jugador 2: {currentPlayer2Score}");
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerIdentity playerIdentity =
            other.GetComponentInParent<PlayerIdentity>();

        if (playerIdentity == null)
        {
            return;
        }

        if (playerIdentity.playerNumber == 1)
        {
            player1Inside = true;
            player1Collider = other;
            player1Object = playerIdentity.Object;
            Debug.Log("Jugador 1 entro al punto");
        }

        else if (playerIdentity.playerNumber == 2)
        {
            player2Inside = true;
            player2Collider = other;
            player2Object = playerIdentity.Object;
            Debug.Log("Jugador 2 entro al punto");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        PlayerIdentity playerIdentity =
            other.GetComponentInParent<PlayerIdentity>();

        if (playerIdentity == null)
        {
            return;
        }

        if (playerIdentity.playerNumber == 1)
        {
            player1Inside = false;
            player1Collider = null;
            player1Object = null;
            Debug.Log("Jugador 1 salio del punto");
        }

        else if (playerIdentity.playerNumber == 2)
        {
            player2Inside = false;
            player2Collider = null;
            player2Object = null;
            Debug.Log("Jugador 2 salio del punto");
        }
    }

    private void validatePlayersInside()
    {
        if (player1Inside && !isPlayerStillInside(player1Object, player1Collider))
        {
            player1Inside = false;
            player1Collider = null;
            player1Object = null;
        }

        if (player2Inside && !isPlayerStillInside(player2Object, player2Collider))
        {
            player2Inside = false;
            player2Collider = null;
            player2Object = null;
        }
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

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void syncScoreRPC(float newPlayer1Score, float newPlayer2Score)
    {
        player1Score = newPlayer1Score;
        player2Score = newPlayer2Score;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void showWinnerRPC(int winnerNumber)
    {
        roundFinished = true;

        if (winnerText == null)
        {
            return;
        }

        winnerText.text = winnerNumber == 1 ? "J1 GANÓ" : "J2 GANÓ";
        winnerText.gameObject.SetActive(true);
    }
}
