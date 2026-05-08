using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterMotor))]
public class PlayerCharacterInput : MonoBehaviour
{
    [Header("Input Actions")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string moveActionName = "Move";
    [SerializeField] private string lookActionName = "Look";
    [SerializeField] private string jumpActionName = "Jump";
    [SerializeField] private string sprintActionName = "Sprint";
    [SerializeField] private string switchShoulderActionName = "SwitchShoulder";
    [SerializeField] private string interactActionName = "Interact";

    [Header("References")]
    [SerializeField] private CharacterMotor motor;
    [SerializeField] private ThirdPersonShoulderCamera cameraController;
    [SerializeField] private WeaponController weaponController;
    [SerializeField] private LayerMask aimLayerMask = ~0;
    [SerializeField] private ModificationStation modStation;

    private InputActionMap actionMap;
    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction jumpAction;
    private InputAction sprintAction;
    private InputAction switchShoulderAction;
    private InputAction interactAction;
    private InputActionAsset runtimeInputActions;
    private Camera aimCamera;
    private bool _inputBlocked;

    private void Awake()
    {
        if (motor == null)
            motor = GetComponent<CharacterMotor>();

        if (cameraController == null && Camera.main != null)
            cameraController = Camera.main.GetComponent<ThirdPersonShoulderCamera>();

        if (cameraController != null)
        {
            cameraController.Target = transform;
            motor.SetCameraTransform(cameraController.transform);
        }

        aimCamera = cameraController != null
            ? cameraController.GetComponent<Camera>()
            : Camera.main;
    }

    private void OnEnable()
    {
        BindInputActions();

        if (jumpAction != null)
            jumpAction.performed += OnJumpPerformed;

        if (switchShoulderAction != null)
            switchShoulderAction.performed += OnSwitchShoulderPerformed;

        if (interactAction != null)
            interactAction.performed += OnInteractPerformed;

        actionMap?.Enable();
    }

    private void OnDisable()
    {
        if (jumpAction != null)
            jumpAction.performed -= OnJumpPerformed;

        if (switchShoulderAction != null)
            switchShoulderAction.performed -= OnSwitchShoulderPerformed;

        if (interactAction != null)
            interactAction.performed -= OnInteractPerformed;

        actionMap?.Disable();
    }

    private void OnDestroy()
    {
        if (runtimeInputActions != null)
            Destroy(runtimeInputActions);
    }

    private void Update()
    {
        if (_inputBlocked) return;

        Vector2 move = moveAction != null ? moveAction.ReadValue<Vector2>() : ReadFallbackMove();
        bool fallbackPointerDelta = true;
        Vector2 look = lookAction != null ? lookAction.ReadValue<Vector2>() : ReadFallbackLook(out fallbackPointerDelta);
        bool lookIsPointerDelta = lookAction != null ? IsPointerLookInput() : fallbackPointerDelta;
        bool sprint = sprintAction != null ? sprintAction.IsPressed() : ReadFallbackSprint();

        motor.SetMovementInput(move);
        motor.SetSprintHeld(sprint);

        if (cameraController != null)
            cameraController.SetLookInput(look, lookIsPointerDelta);

        if (jumpAction == null && ReadFallbackJumpPressed())
            motor.SetJumpRequested();

        if (switchShoulderAction == null && ReadFallbackSwitchShoulderPressed())
            cameraController?.SwitchShoulder();

        if (interactAction == null && ReadFallbackInteractPressed())
            modStation?.TryInteract();

        UpdateWeaponAim();
    }

    private void UpdateWeaponAim()
    {
        bool hasWeapon = weaponController != null;
        motor.SetFacingMode(hasWeapon ? FacingMode.LockToCamera : FacingMode.FollowMovement);

        if (!hasWeapon || aimCamera == null)
            return;

        Ray aimRay = new Ray(aimCamera.transform.position, aimCamera.transform.forward);
        float maxRange = Mathf.Max(10f, weaponController.Stats.range);

        Vector3 aimPoint = Physics.Raycast(aimRay, out RaycastHit hit, maxRange, aimLayerMask, QueryTriggerInteraction.Ignore)
            ? hit.point
            : aimRay.origin + aimRay.direction * maxRange;

        weaponController.SetAimPoint(aimPoint);
    }

    private void BindInputActions()
    {
        if (inputActions == null)
            return;

        if (runtimeInputActions == null)
            runtimeInputActions = Instantiate(inputActions);

        actionMap = runtimeInputActions.FindActionMap(actionMapName, false);
        if (actionMap == null)
            return;

        moveAction = actionMap.FindAction(moveActionName, false);
        lookAction = actionMap.FindAction(lookActionName, false);
        jumpAction = actionMap.FindAction(jumpActionName, false);
        sprintAction = actionMap.FindAction(sprintActionName, false);
        switchShoulderAction = actionMap.FindAction(switchShoulderActionName, false);
        interactAction = actionMap.FindAction(interactActionName, false);
    }

    public void SetInputBlocked(bool blocked)
    {
        _inputBlocked = blocked;
        motor.SetControlEnabled(!blocked);
        Cursor.lockState = blocked ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible   = blocked;

        var wit = weaponController != null ? weaponController.GetComponent<WeaponInputTest>() : null;
        if (wit != null) wit.enabled = !blocked;
    }

    private void OnJumpPerformed(InputAction.CallbackContext context)
    {
        motor.SetJumpRequested();
    }

    private void OnSwitchShoulderPerformed(InputAction.CallbackContext context)
    {
        cameraController?.SwitchShoulder();
    }

    private void OnInteractPerformed(InputAction.CallbackContext context)
    {
        modStation?.TryInteract();
    }

    private bool IsPointerLookInput()
    {
        InputDevice device = lookAction?.activeControl?.device;
        return device is Mouse || device is Pointer || device is Touchscreen;
    }

    // Fallback methods use global Input System APIs — correct for online co-op.
    // For local split-screen, replace with PlayerInput component configured per device.
    private static Vector2 ReadFallbackMove()
    {
        Vector2 move = Vector2.zero;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) move.y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) move.y -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) move.x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) move.x -= 1f;
        }

        Gamepad gamepad = Gamepad.current;
        if (gamepad != null)
            move += gamepad.leftStick.ReadValue();

        return Vector2.ClampMagnitude(move, 1f);
    }

    private static Vector2 ReadFallbackLook(out bool isPointerDelta)
    {
        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.delta.ReadValue().sqrMagnitude > 0f)
        {
            isPointerDelta = true;
            return mouse.delta.ReadValue();
        }

        Gamepad gamepad = Gamepad.current;
        isPointerDelta = false;
        return gamepad != null ? gamepad.rightStick.ReadValue() : Vector2.zero;
    }

    private static bool ReadFallbackJumpPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.buttonSouth.wasPressedThisFrame);
    }

    private static bool ReadFallbackSprint()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        return (keyboard != null && keyboard.leftShiftKey.isPressed)
            || (gamepad != null && gamepad.leftStickButton.isPressed);
    }

    private static bool ReadFallbackSwitchShoulderPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.vKey.wasPressedThisFrame;
    }

    private static bool ReadFallbackInteractPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;
        return (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            || (gamepad != null && gamepad.buttonNorth.wasPressedThisFrame);
    }
}
