using UnityEngine;
using UnityEngine.InputSystem;
using Fusion;

public class PlayerAttack : NetworkBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private NetworkObject projectilePrefab;

    [Header("Spawn Point")]
    [SerializeField] private Transform spawnPoint;

    private void Awake()
    {
        Debug.Log("cargo");
    }

    private void Update()
    {
        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            Debug.Log($"detectado {Object.HasInputAuthority}");

            if (Object != null && Object.HasInputAuthority)
            {
                RPC_RequestFire();
            }
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void RPC_RequestFire()
    {
        ControlPoint point = FindFirstObjectByType<ControlPoint>();
        if (point == null || !point.matchStarted || point.roundFinished) return;
        if (projectilePrefab != null && spawnPoint != null)
        {
            Runner.Spawn(
                projectilePrefab,
                spawnPoint.position,
                spawnPoint.rotation,
                Object.InputAuthority
            );

            Debug.Log("pew pew");
        }
    }
}