using UnityEngine;
using Fusion;

public class ForceSyncVisuals : NetworkBehaviour
{
    public override void Spawned()
    {
        var renderers = GetComponentsInChildren<MeshRenderer>(true);
        foreach (var rend in renderers)
        {
            rend.enabled = true;
        }

        var skinned = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        foreach (var skin in skinned)
        {
            skin.enabled = true;
        }
    }
}