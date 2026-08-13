using UnityEngine;
using Fusion;

[RequireComponent(typeof(Rigidbody))]
public class Projectile : NetworkBehaviour
{
    [SerializeField] private float speed = 20f;
    [SerializeField] private float lifeTime = 3f;
    [SerializeField] private GameObject impactParticlePrefab;
    [SerializeField] private float spawnCooldown = 0.1f;
    [SerializeField] private int damage = 25;

    private TickTimer destroyTimer;
    private TickTimer cooldownTimer;

    private Rigidbody rb;
    private SphereCollider sphereCollider;
    private bool hasCollided;
    private Vector3 lastPosition;
    private readonly RaycastHit[] hits = new RaycastHit[32];

    public override void Spawned()
    {
        rb = GetComponent<Rigidbody>();
        sphereCollider = GetComponent<SphereCollider>();

        rb.useGravity = false;

        if (HasStateAuthority)
        {
            rb.linearVelocity = transform.forward * speed;
            destroyTimer = TickTimer.CreateFromSeconds(Runner, lifeTime);
            cooldownTimer = TickTimer.CreateFromSeconds(Runner, spawnCooldown);
            lastPosition = rb.position;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (!HasStateAuthority || hasCollided)
        {
            return;
        }

        detectHit();

        if (hasCollided)
        {
            return;
        }

        if (destroyTimer.Expired(Runner))
        {
            Runner.Despawn(Object);
            return;
        }

        lastPosition = rb.position;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!HasStateAuthority || hasCollided)
        {
            return;
        }

        if (collision.collider.GetComponentInParent<Projectile>() != null)
        {
            return;
        }

        PlayerHealth playerHealth = collision.collider.GetComponentInParent<PlayerHealth>();

        if (playerHealth != null && playerHealth.Object.InputAuthority == Object.InputAuthority)
        {
            return;
        }

        if (playerHealth == null && !cooldownTimer.Expired(Runner))
        {
            return;
        }

        if (playerHealth != null)
        {
            resolvePlayerHit(playerHealth, collision.GetContact(0).point, collision.GetContact(0).normal);
        }
        else
        {
            ContactPoint contact = collision.GetContact(0);
            resolveEnvironmentHit(collision.collider, contact.point, contact.normal);
        }
    }

    private void detectHit()
    {
        Vector3 currentPosition = rb.position;
        Vector3 movement = currentPosition - lastPosition;
        float distance = movement.magnitude;

        if (distance <= 0.001f)
        {
            return;
        }

        float radius = 0.25f;

        if (sphereCollider != null)
        {
            Vector3 scale = transform.lossyScale;
            float largestScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Max(Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
            radius = sphereCollider.radius * largestScale;
        }

        int hitCount = Runner.GetPhysicsScene().SphereCast(
            lastPosition,
            radius,
            movement.normalized,
            hits,
            distance + radius,
            Physics.AllLayers,
            QueryTriggerInteraction.Ignore
        );

        RaycastHit closestHit = default;
        PlayerHealth closestPlayerHealth = null;
        float closestDistance = float.MaxValue;
        bool foundHit = false;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = hits[i];

            if (hit.collider.GetComponentInParent<Projectile>() != null)
            {
                continue;
            }

            PlayerHealth playerHealth = hit.collider.GetComponentInParent<PlayerHealth>();

            if (playerHealth != null && playerHealth.Object.InputAuthority == Object.InputAuthority)
            {
                continue;
            }

            if (hit.distance < closestDistance)
            {
                closestDistance = hit.distance;
                closestHit = hit;
                closestPlayerHealth = playerHealth;
                foundHit = true;
            }
        }

        if (!foundHit)
        {
            return;
        }

        if (closestPlayerHealth != null)
        {
            resolvePlayerHit(closestPlayerHealth, closestHit.point, closestHit.normal);
            return;
        }

        if (cooldownTimer.Expired(Runner))
        {
            resolveEnvironmentHit(closestHit.collider, closestHit.point, closestHit.normal);
        }
    }

    private void resolvePlayerHit(PlayerHealth playerHealth, Vector3 position, Vector3 normal)
    {
        if (hasCollided || playerHealth == null)
        {
            return;
        }

        if (playerHealth.Object.InputAuthority == Object.InputAuthority)
        {
            return;
        }

        hasCollided = true;

        Debug.Log($"Proyectil de {Object.InputAuthority} golpeo a {playerHealth.Object.InputAuthority}");
        playerHealth.TakeDamage(damage, Object.InputAuthority);
        showImpactRPC(position, normal);
        Runner.Despawn(Object);
    }

    public void tryHitPlayer(PlayerHealth playerHealth, Vector3 position, Vector3 normal)
    {
        if (!HasStateAuthority)
        {
            return;
        }

        resolvePlayerHit(playerHealth, position, normal);
    }

    private void resolveEnvironmentHit(Collider hitCollider, Vector3 position, Vector3 normal)
    {
        if (hasCollided)
        {
            return;
        }

        hasCollided = true;

        Debug.Log($"Proyectil golpeo {hitCollider.name}");
        showImpactRPC(position, normal);
        Runner.Despawn(Object);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void showImpactRPC(Vector3 position, Vector3 normal)
    {
        SpawnImpactEffects(position, normal);
    }

    private void SpawnImpactEffects(Vector3 position, Vector3 normal)
    {
        if (impactParticlePrefab != null)
        {
            GameObject effect = Instantiate(
                impactParticlePrefab,
                position,
                Quaternion.LookRotation(normal)
            );

            effect.SetActive(true);

            Destroy(
                effect,
                2f
            );
        }
    }
}
