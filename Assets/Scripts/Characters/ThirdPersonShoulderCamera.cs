using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class ThirdPersonShoulderCamera : MonoBehaviour
{
    [Header("Target")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.35f, 0f);

    [Header("Framing")]
    [SerializeField] private float distance = 4.5f;
    [SerializeField] private float shoulderOffset = 1.25f;
    [SerializeField] private Vector2 lookAtOffset = new Vector2(0.65f, 0.15f);
    [SerializeField] private int shoulderSide = 1;

    [Header("Look")]
    [SerializeField] private float mouseSensitivity = 0.08f;
    [SerializeField] private float gamepadSensitivity = 145f;
    [SerializeField] private float minPitch = -35f;
    [SerializeField] private float maxPitch = 65f;
    [SerializeField] private bool lockCursorOnStart = true;

    [Header("Smoothing")]
    [SerializeField] private float positionSmoothTime = 0.045f;
    [SerializeField] private float rotationLerp = 18f;
    [SerializeField] private float sideSwitchSmoothTime = 0.12f;

    [Header("Collision")]
    [Tooltip("Layers to check for wall clipping. Exclude the player's own layer to prevent self-collision.")]
    [SerializeField] private LayerMask collisionMask = ~0;
    [SerializeField] private float collisionRadius = 0.25f;
    [SerializeField] private float collisionPadding = 0.15f;

    private readonly RaycastHit[] _collisionBuffer = new RaycastHit[16];
    private Vector2 lookInput;
    private Vector3 positionVelocity;
    private float yaw;
    private float pitch = 18f;
    private float currentSide = 1f;
    private float sideVelocity;
    private bool lookInputIsPointerDelta = true;

    public Transform Target
    {
        get => target;
        set => target = value;
    }

    public int ShoulderSide => shoulderSide >= 0 ? 1 : -1;

    private void Start()
    {
        Vector3 euler = transform.eulerAngles;
        yaw = euler.y;
        pitch = NormalizePitch(euler.x);
        shoulderSide = ShoulderSide;
        currentSide = shoulderSide;

        if (target == null)
        {
            PlayerCharacterInput input = FindAnyObjectByType<PlayerCharacterInput>();
            if (input != null)
                target = input.transform;
        }

        if (lockCursorOnStart)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
            return;

        float deltaTime = Time.deltaTime;
        ApplyLook(deltaTime);

        Quaternion cameraRotation = Quaternion.Euler(pitch, yaw, 0f);
        Quaternion yawRotation = Quaternion.Euler(0f, yaw, 0f);
        currentSide = Mathf.SmoothDamp(currentSide, ShoulderSide, ref sideVelocity, sideSwitchSmoothTime, Mathf.Infinity, deltaTime);

        Vector3 pivot = target.position + targetOffset;
        Vector3 lookTarget = pivot
            + yawRotation * Vector3.right * (lookAtOffset.x * currentSide)
            + Vector3.up * lookAtOffset.y;

        Vector3 desiredPosition = pivot
            - cameraRotation * Vector3.forward * distance
            + yawRotation * Vector3.right * (shoulderOffset * currentSide);

        desiredPosition = ResolveCollision(pivot, desiredPosition);

        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref positionVelocity, positionSmoothTime, Mathf.Infinity, deltaTime);

        Quaternion desiredRotation = Quaternion.LookRotation(lookTarget - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, 1f - Mathf.Exp(-rotationLerp * deltaTime));
    }

    public void SetLookInput(Vector2 input, bool isPointerDelta)
    {
        lookInput = input;
        lookInputIsPointerDelta = isPointerDelta;
    }

    public void SwitchShoulder()
    {
        shoulderSide = -ShoulderSide;
    }

    public void SetShoulderSide(int side)
    {
        shoulderSide = side >= 0 ? 1 : -1;
    }

    private void ApplyLook(float deltaTime)
    {
        float scale = lookInputIsPointerDelta ? mouseSensitivity : gamepadSensitivity * deltaTime;
        yaw += lookInput.x * scale;
        pitch = Mathf.Clamp(pitch - lookInput.y * scale, minPitch, maxPitch);
        lookInput = Vector2.zero;
    }

    private Vector3 ResolveCollision(Vector3 pivot, Vector3 desiredPosition)
    {
        Vector3 toCamera = desiredPosition - pivot;
        float targetDistance = toCamera.magnitude;
        if (targetDistance <= 0.001f)
            return desiredPosition;

        Vector3 direction = toCamera / targetDistance;
        int hitCount = Physics.SphereCastNonAlloc(pivot, collisionRadius, direction, _collisionBuffer, targetDistance, collisionMask, QueryTriggerInteraction.Ignore);
        float closestDistance = float.PositiveInfinity;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = _collisionBuffer[i];
            if (hit.collider == null || IsTargetCollider(hit.collider.transform))
                continue;

            if (hit.distance < closestDistance)
                closestDistance = hit.distance;
        }

        if (!float.IsPositiveInfinity(closestDistance))
        {
            float safeDistance = Mathf.Max(0.1f, closestDistance - collisionPadding);
            return pivot + direction * safeDistance;
        }

        return desiredPosition;
    }

    private bool IsTargetCollider(Transform hitTransform)
    {
        return target != null && (hitTransform == target || hitTransform.IsChildOf(target));
    }

    private static float NormalizePitch(float angle)
    {
        if (angle > 180f)
            angle -= 360f;

        return angle;
    }
}
