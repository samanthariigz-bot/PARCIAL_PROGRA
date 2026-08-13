using Fusion;
using UnityEngine;

public class PlayerIdentity : NetworkBehaviour
{
    public int playerNumber;
    public string playerName;

    public void SetPlayerNumber(int number)
    {
        if (!HasStateAuthority) return;

        playerNumber = number;
        playerName = $"Jugador {playerNumber}";
    }
}
