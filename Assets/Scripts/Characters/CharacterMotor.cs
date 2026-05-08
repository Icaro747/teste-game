using UnityEngine;

public enum FacingMode { FollowMovement, LockToCamera }

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterController))]
public class CharacterMotor : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float sprintSpeed = 6.5f;
    [SerializeField] private float groundAcceleration = 18f;
    [SerializeField] private float airAcceleration = 8f;
    [SerializeField] private float airControlMultiplier = 0.45f;
    [SerializeField] private float rotationSmoothTime = 0.08f;

    [Header("Jump And Gravity")]
    [SerializeField] private float jumpHeight = 1.4f;
    [SerializeField] private float gravity = -25f;
    [SerializeField] private float groundedGravity = -2f;

    [Header("Step Handling")]
    [SerializeField] private float stepOffset = 0.35f;
    [SerializeField] private float slopeLimit = 50f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;

    private CharacterController controller;
    private Vector2 movementInput;
    private Vector3 horizontalVelocity;
    private Vector3 slideVelocity;
    private float verticalVelocity;
    private float rotationVelocity;
    private float slideTimer;
    private float slideControlMultiplier = 1f;
    private bool jumpRequested;
    private bool sprintHeld;
    private bool controlEnabled = true;
    private FacingMode facingMode = FacingMode.FollowMovement;

    public bool IsGrounded => controller != null && controller.enabled && controller.isGrounded;
    public bool ControlEnabled => controlEnabled;
    public Vector3 Velocity => horizontalVelocity + Vector3.up * verticalVelocity + slideVelocity;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        ConfigureController();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;
    }

    private void Update()
    {
        Tick(Time.deltaTime);
    }

    public void SetMovementInput(Vector2 input)
    {
        movementInput = Vector2.ClampMagnitude(input, 1f);
    }

    public void SetJumpRequested()
    {
        jumpRequested = true;
    }

    public void SetSprintHeld(bool isHeld)
    {
        sprintHeld = isHeld;
    }

    public void SetCameraTransform(Transform reference)
    {
        cameraTransform = reference;
    }

    public void SetFacingMode(FacingMode mode)
    {
        facingMode = mode;
    }

    public void SetControlEnabled(bool isEnabled)
    {
        controlEnabled = isEnabled;

        if (!isEnabled)
        {
            movementInput = Vector2.zero;
            jumpRequested = false;
            sprintHeld = false;
            horizontalVelocity = Vector3.zero;
            slideVelocity = Vector3.zero;
            slideTimer = 0f;
        }
    }

    public void StartSlide(Vector3 direction, float duration, float controlMultiplier)
    {
        Vector3 flatDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (flatDirection.sqrMagnitude < 0.001f || duration <= 0f)
            return;

        slideTimer = duration;
        slideControlMultiplier = Mathf.Clamp01(controlMultiplier);
        slideVelocity = flatDirection.normalized * Mathf.Max(walkSpeed, sprintSpeed);
    }

    public void StopSlide()
    {
        slideTimer = 0f;
        slideVelocity = Vector3.zero;
        slideControlMultiplier = 1f;
    }

    private void Tick(float deltaTime)
    {
        if (!controlEnabled || controller == null || !controller.enabled)
            return;

        bool grounded = controller.isGrounded;
        if (grounded && verticalVelocity < 0f)
            verticalVelocity = groundedGravity;

        Vector3 desiredDirection = GetCameraRelativeDirection(movementInput);
        float controlMultiplier = grounded ? 1f : airControlMultiplier;
        if (slideTimer > 0f)
            controlMultiplier *= slideControlMultiplier;

        float targetSpeed = sprintHeld ? sprintSpeed : walkSpeed;
        Vector3 targetVelocity = desiredDirection * (targetSpeed * controlMultiplier);
        float acceleration = grounded ? groundAcceleration : airAcceleration;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, acceleration * deltaTime);

        if (jumpRequested && grounded)
            verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

        jumpRequested = false;
        verticalVelocity += gravity * deltaTime;

        UpdateSlide(deltaTime);
        RotateTowardsMovement(desiredDirection, deltaTime);

        Vector3 motion = horizontalVelocity + slideVelocity + Vector3.up * verticalVelocity;
        controller.Move(motion * deltaTime);
    }

    private Vector3 GetCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude <= 0.001f)
            return Vector3.zero;

        Transform reference = cameraTransform != null ? cameraTransform : transform;
        Vector3 forward = Vector3.ProjectOnPlane(reference.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(reference.right, Vector3.up).normalized;

        if (forward.sqrMagnitude < 0.001f)
            forward = transform.forward;

        Vector3 direction = forward * input.y + right * input.x;
        return direction.sqrMagnitude > 1f ? direction.normalized : direction;
    }

    private void UpdateSlide(float deltaTime)
    {
        if (slideTimer <= 0f)
            return;

        slideTimer -= deltaTime;
        slideVelocity = Vector3.MoveTowards(slideVelocity, Vector3.zero, groundAcceleration * 0.35f * deltaTime);

        if (slideTimer <= 0f)
            StopSlide();
    }

    private void RotateTowardsMovement(Vector3 desiredDirection, float deltaTime)
    {
        Vector3 facingDirection;

        if (facingMode == FacingMode.LockToCamera && cameraTransform != null)
            facingDirection = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up);
        else
            facingDirection = horizontalVelocity.sqrMagnitude > 0.05f
                ? Vector3.ProjectOnPlane(horizontalVelocity, Vector3.up)
                : desiredDirection;

        if (facingDirection.sqrMagnitude <= 0.001f)
            return;

        float targetAngle = Mathf.Atan2(facingDirection.x, facingDirection.z) * Mathf.Rad2Deg;
        float angle = Mathf.SmoothDampAngle(transform.eulerAngles.y, targetAngle, ref rotationVelocity, rotationSmoothTime, Mathf.Infinity, deltaTime);
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
    }

    private void ConfigureController()
    {
        controller.stepOffset = stepOffset;
        controller.slopeLimit = slopeLimit;
    }

    private void OnValidate()
    {
        if (controller == null)
            controller = GetComponent<CharacterController>();

        if (controller != null)
            ConfigureController();
    }
}
