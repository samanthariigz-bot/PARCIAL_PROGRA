using Fusion;
using Fusion.Addons.SimpleKCC;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(GroundCheck))]
public class MovementController : NetworkBehaviour
{
    private Rigidbody rbPlayer;
    private ControlPoint controlPoint;

    [SerializeField] private Animator _animator;
    [SerializeField] private SimpleKCC kcc;

    private bool animationInitialized;
    private bool lastIsWalking;
    private bool lastIsRunning;
    private Vector2 lastMovementAxis;

    [Header("Rotation Settings")]
    [SerializeField] private Transform cameraAndWeaponContainer;
    [SerializeField] private float mouseSensitivity = 1f;
    [SerializeField] private float minAngleY = -80f;
    [SerializeField] private float maxAngleY = 80f;

    [Header("Weapon & Shooting Settings")]
    [SerializeField] private NetworkObject projectilePrefab;
    [SerializeField] private Transform shootPoint;

    public override void Spawned()
    {
        rbPlayer = GetComponent<Rigidbody>();

        if (HasInputAuthority)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public override void FixedUpdateNetwork()
    {
        if (controlPoint == null) controlPoint = FindFirstObjectByType<ControlPoint>();
        if (controlPoint == null || !controlPoint.matchStarted || controlPoint.roundFinished) return;
        if (GetInput(out NetworkInfoData input))
        {
            Movement(input);

            if (input.isFiring)
            {
                Shoot();
            }

            ProcessRotation(input.mouseDeltaX, input.mouseDeltaY);

            if (_animator != null)
            {
                bool isWalking = input.movementAxis.magnitude > 0;
                _animator.SetBool("IsWalking", isWalking);
                _animator.SetBool("IsRunning", input.runInputPressed);
                _animator.SetFloat("WalkingZ", input.movementAxis.y);
                _animator.SetFloat("WalkingX", input.movementAxis.x);

                if (HasInputAuthority &&
                    (!animationInitialized ||
                     lastIsWalking != isWalking ||
                     lastIsRunning != input.runInputPressed ||
                     lastMovementAxis != input.movementAxis))
                {
                    animationInitialized = true;
                    lastIsWalking = isWalking;
                    lastIsRunning = input.runInputPressed;
                    lastMovementAxis = input.movementAxis;

                    syncAnimationRPC(
                        isWalking,
                        input.runInputPressed,
                        input.movementAxis.y,
                        input.movementAxis.x
                    );
                }
            }
        }
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.All)]
    private void syncAnimationRPC(bool isWalking, bool isRunning, float walkingZ, float walkingX)
    {
        if (_animator == null)
        {
            return;
        }

        _animator.SetBool("IsWalking", isWalking);
        _animator.SetBool("IsRunning", isRunning);
        _animator.SetFloat("WalkingZ", walkingZ);
        _animator.SetFloat("WalkingX", walkingX);
    }

    private void Shoot()
    {
        if (!HasInputAuthority)
        {
            return;
        }

        requestShootRPC();
    }

    [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
    private void requestShootRPC()
    {
        if (controlPoint == null || !controlPoint.matchStarted || controlPoint.roundFinished) return;
        if (projectilePrefab != null && shootPoint != null)
        {
            Runner.Spawn(projectilePrefab, shootPoint.position, shootPoint.rotation, Object.InputAuthority);
        }
    }

    private void ProcessRotation(float deltaX, float deltaY)
    {
        if (kcc != null)
        {
            float pitchDelta = -deltaY * mouseSensitivity * 0.05f;
            float yawDelta = deltaX * mouseSensitivity * 0.05f;
            kcc.AddLookRotation(pitchDelta, yawDelta, minAngleY, maxAngleY);
        }
    }

    public override void Render()
    {
        if (cameraAndWeaponContainer != null && kcc != null)
        {
            Vector2 lookRotation = kcc.GetLookRotation();
            cameraAndWeaponContainer.localRotation = Quaternion.Euler(lookRotation.x, 0, 0);
        }
    }

    #region Movimiento
    [SerializeField] private float walkSpeed = 5.5f;
    [SerializeField] private float runSpeed = 7.7f;

    private void Movement(NetworkInfoData input)
    {
        if (kcc == null) return;

        Vector3 localInput = new Vector3(input.movementAxis.x, 0, input.movementAxis.y);
        Vector3 moveDirection = kcc.TransformRotation * localInput;

        kcc.Move(moveDirection * Speed(input) * Runner.DeltaTime);
    }

    private float Speed(NetworkInfoData input)
    {
        return input.runInputPressed ? runSpeed : walkSpeed;
    }
    #endregion
}
