using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance;

    private PlayerControls playerControls;
    private bool firePressed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.Log("Instance already exists, destroying object!");
            Destroy(this.gameObject);
            return;
        }
        else
        {
            Instance = this;
            Debug.Log("Instance created");
        }

        playerControls = new PlayerControls();
    }

    private void OnEnable()
    {
        if (playerControls == null) playerControls = new PlayerControls();
        playerControls.Enable();
    }

    private void OnDisable()
    {
        playerControls?.Disable();
        firePressed = false;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        playerControls?.Dispose();
    }

    private void Update()
    {
        if (UnityEngine.InputSystem.Mouse.current != null &&
            UnityEngine.InputSystem.Mouse.current.rightButton.wasPressedThisFrame)
        {
            firePressed = true;
        }
    }

    public bool consumeFireInput()
    {
        if (!firePressed)
        {
            return false;
        }

        firePressed = false;
        return true;
    }

    public Vector2 GetMoveInput()
    {
        return playerControls.Player.Move.ReadValue<Vector2>();
    }

    public bool IsMoveInputPressed()
    {
        return playerControls.Player.Move.IsPressed();
    }

    public bool WasRunInputPressed()
    {
        return playerControls.Player.Run.IsPressed();
    }

    public bool IsMovingBackwards()
    {
        return playerControls.Player.Move.ReadValue<Vector2>().y < 0;
    }

    public bool IsMovingOnXAxis()
    {
        return playerControls.Player.Move.ReadValue<Vector2>().x != 0;
    }

    public Vector2 GetMouseDelta()
    {
  
        if (UnityEngine.InputSystem.Pointer.current != null)
        {
            return UnityEngine.InputSystem.Pointer.current.delta.ReadValue();
        }

        return Vector2.zero;
    }

    public NetworkInfoData GetNetworkInputData()
    {
        NetworkInfoData data = new NetworkInfoData();

        data.movementAxis = GetMoveInput();
        data.runInputPressed = WasRunInputPressed();
        data.movingBackwards = IsMovingBackwards();
        data.movingOnXAxis = IsMovingOnXAxis();

        Vector2 mouseDelta = GetMouseDelta();
        data.mouseDeltaX = mouseDelta.x;
        data.mouseDeltaY = mouseDelta.y;

        return data;
    }
}
