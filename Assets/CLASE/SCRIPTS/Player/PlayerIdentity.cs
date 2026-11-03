using Fusion;
using UnityEngine;

public class PlayerIdentity : NetworkBehaviour
{
    public int playerNumber;
    public string playerName;
    public int teamNumber;

    public override void Spawned()
    {
        if (!HasStateAuthority) requestIdentityRPC();
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void requestIdentityRPC()
    {
        if (playerNumber > 0) syncIdentityRPC(playerNumber);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void syncIdentityRPC(int number)
    {
        playerNumber = number;
        playerName = $"Jugador {playerNumber}";
        teamNumber = (number - 1) % 2 + 1;
    }

    public void SetPlayerNumber(int number)
    {
        if (!HasStateAuthority) return;

        syncIdentityRPC(number);
    }
}
