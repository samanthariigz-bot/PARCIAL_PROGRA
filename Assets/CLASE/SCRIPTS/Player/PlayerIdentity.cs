using Fusion;
using UnityEngine;

public class PlayerIdentity : NetworkBehaviour
{
    public int playerNumber;
    public string playerName;
    public int teamNumber;
    public string weaponColor = "#FF80C0";
    private readonly System.Collections.Generic.List<Material> coloredMaterials = new System.Collections.Generic.List<Material>();

    public override void Spawned()
    {
        if (!HasStateAuthority) requestIdentityRPC();
        if (HasInputAuthority)
        {
            PlayfabManager manager = FindFirstObjectByType<PlayfabManager>(FindObjectsInactive.Include);
            if (manager != null && manager.dataReady) submitProfileRPC(manager.playerNickname, manager.weaponColor);
        }
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void requestIdentityRPC()
    {
        if (playerNumber > 0) syncIdentityRPC(playerNumber);
        syncProfileRPC(playerName ?? "Jugador", weaponColor);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void syncIdentityRPC(int number)
    {
        playerNumber = number;
        if (string.IsNullOrWhiteSpace(playerName)) playerName = $"Jugador {playerNumber}";
        teamNumber = (number - 1) % 2 + 1;
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void submitProfileRPC(string nickname, string color)
    {
        if (string.IsNullOrWhiteSpace(nickname) || nickname.Length > 40 ||
            color == null || color.Length != 7 || !ColorUtility.TryParseHtmlString(color, out Color parsedColor)) return;
        syncProfileRPC(nickname.Trim(), color);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void syncProfileRPC(string nickname, string color)
    {
        playerName = nickname;
        weaponColor = color;
        if (!ColorUtility.TryParseHtmlString(color, out Color parsedColor)) return;
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == null || !materials[i].name.StartsWith("Weapon")) continue;
                Material material = materials[i];
                if (!coloredMaterials.Contains(material))
                {
                    material = new Material(material);
                    materials[i] = material;
                    coloredMaterials.Add(material);
                }
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", parsedColor);
                if (material.HasProperty("_Color")) material.SetColor("_Color", parsedColor);
            }
            renderer.sharedMaterials = materials;
        }
    }

    private void OnDestroy()
    {
        foreach (Material material in coloredMaterials) if (material != null) Destroy(material);
    }

    public void SetPlayerNumber(int number)
    {
        if (!HasStateAuthority) return;

        syncIdentityRPC(number);
    }
}
