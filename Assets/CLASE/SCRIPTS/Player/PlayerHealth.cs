using Fusion;
using UnityEngine;

public class PlayerHealth : NetworkBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100;

    public int currentHealth;

    public override void Spawned()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage, PlayerRef attacker)
    {
        if (!HasStateAuthority) return;
        if (currentHealth <= 0) return;
        ControlPoint point = FindFirstObjectByType<ControlPoint>();
        if (point == null || !point.matchStarted || point.roundFinished) return;
        PlayerIdentity victim = GetComponent<PlayerIdentity>();
        foreach (PlayerIdentity identity in FindObjectsByType<PlayerIdentity>(FindObjectsSortMode.None))
        {
            if (identity.Object != null && identity.Object.IsValid && identity.Object.InputAuthority == attacker &&
                victim != null && identity.teamNumber == victim.teamNumber) return;
        }

        currentHealth = Mathf.Max(0, currentHealth - damage);
        syncHealthRPC(currentHealth);

        Debug.Log($"{Object.InputAuthority} recibio {damage} de dano. Vida: {currentHealth}");

        if (currentHealth <= 0)
        {
            Die(attacker);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!HasStateAuthority)
        {
            return;
        }

        Projectile projectile = collision.collider.GetComponentInParent<Projectile>();

        if (projectile == null)
        {
            return;
        }

        ContactPoint contact = collision.GetContact(0);
        projectile.tryHitPlayer(this, contact.point, contact.normal);
    }

    private void Die(PlayerRef attacker)
    {
        PlayerRef deadPlayer = Object.InputAuthority;

        PlayerIdentity victimIdentity = GetComponent<PlayerIdentity>();
        PlayerIdentity attackerIdentity = null;

        PlayerIdentity[] players = FindObjectsByType<PlayerIdentity>(
            FindObjectsSortMode.None
        );

        foreach (PlayerIdentity player in players)
        {
            if (player.Object.InputAuthority == attacker)
            {
                attackerIdentity = player;
                break;
            }
        }

        if (attackerIdentity != null && victimIdentity != null)
        {
            PlayerHealth attackerHealth = attackerIdentity.GetComponent<PlayerHealth>();

            if (attackerHealth != null)
            {
                attackerHealth.RPC_ShowKillMessage(
                    attackerIdentity.playerNumber,
                    victimIdentity.playerNumber
                );
            }
        }

        ControlPoint point = FindFirstObjectByType<ControlPoint>();
        if (point != null) point.recordElimination(attackerIdentity, victimIdentity);
        Debug.Log($"{attacker} mato a {deadPlayer}");

        PhotonManager photonManager = FindFirstObjectByType<PhotonManager>();

        Runner.Despawn(Object);

        if (photonManager != null)
        {
            photonManager.RespawnPlayer(deadPlayer);
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void syncHealthRPC(int health)
    {
        currentHealth = health;
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_ShowKillMessage(int attackerNumber, int victimNumber)
    {
        if (Killed.instance != null)
        {
            Killed.instance.ShowMessage(
                attackerNumber,
                victimNumber
            );
        }
    }
}
