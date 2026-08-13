using Fusion;
using UnityEngine;

public class CameraController : NetworkBehaviour
{
    [Header("References")]
    private InputManager inputManager;

    [Header("Blob Movement (Bobbing)")]
    [SerializeField] private bool moveHead = true;
    [SerializeField] private float walkingSpeed = 1f;
    [SerializeField, Range(0, 0.1f)] private float walkingAmplitude = 0.015f;
    [SerializeField, Range(0, 0.1f)] private float runningAmplitude = 0.015f;
    [SerializeField, Range(0, 15)] private float walkingFrequency = 10.0f;
    [SerializeField, Range(10, 20)] private float runningFrequency = 18f;
    [SerializeField] private float resetPosSpeed = 3.0f;

    private Vector3 startPos;

    public override void Spawned()
    {
        Camera playerCamera = GetComponent<Camera>();

        if (playerCamera != null)
        {
            playerCamera.enabled = HasInputAuthority;
        }
    }

    private void Awake()
    {
        startPos = transform.localPosition;
    }

    private void Start()
    {
        inputManager = InputManager.Instance;

        // Solo el jugador local debe bloquear el cursor
        if (Object.HasInputAuthority)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void Update()
    {
        // IMPORTANTE: Si este objeto no es el tuyo, no hagas nada
        if (Object == null || !Object.HasInputAuthority) return;

        if (!moveHead) return;

        BlobMove();
        ResetPosition();
    }

    private void BlobMove()
    {
        if (inputManager == null || !inputManager.IsMoveInputPressed()) return;

        Vector3 motionOffset = FootStepMotion();

        if (!inputManager.IsMovingBackwards() && !inputManager.IsMovingOnXAxis() && inputManager.WasRunInputPressed())
        {
            motionOffset = RunningFootStepMotion();
        }

        transform.localPosition = startPos + motionOffset;
    }

    private void ResetPosition()
    {
        if (inputManager != null && !inputManager.IsMoveInputPressed())
        {
            transform.localPosition = Vector3.Lerp(transform.localPosition, startPos, resetPosSpeed * Time.deltaTime);
        }
    }

    private Vector3 FootStepMotion()
    {
        Vector3 pos = Vector3.zero;
        pos.y = Mathf.Sin(Time.time * walkingFrequency) * walkingAmplitude * walkingSpeed;
        pos.x = Mathf.Cos(Time.time * walkingFrequency / 2) * walkingAmplitude * 2 * walkingSpeed;
        return pos;
    }

    private Vector3 RunningFootStepMotion()
    {
        Vector3 pos = Vector3.zero;
        pos.y = Mathf.Sin(Time.time * runningFrequency) * runningAmplitude * walkingSpeed;
        pos.x = Mathf.Cos(Time.time * runningFrequency / 2) * runningAmplitude * 2 * walkingSpeed;
        return pos;
    }
}
