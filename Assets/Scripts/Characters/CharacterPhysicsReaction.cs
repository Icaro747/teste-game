using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CharacterMotor))]
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Rigidbody))]
public class CharacterPhysicsReaction : MonoBehaviour, ICharacterPhysicsReceiver
{
    [Header("Root Physics")]
    [SerializeField] private CapsuleCollider physicsCollider;
    [SerializeField] private float minimumPhysicsDuration = 0.05f;

    [Header("Optional Ragdoll Parts")]
    [SerializeField] private Rigidbody[] ragdollBodies;
    [SerializeField] private Collider[] ragdollColliders;

    private CharacterMotor motor;
    private CharacterController controller;
    private Rigidbody rootBody;
    private Coroutine temporaryPhysicsCoroutine;

    private void Awake()
    {
        motor = GetComponent<CharacterMotor>();
        controller = GetComponent<CharacterController>();
        rootBody = GetComponent<Rigidbody>();

        if (physicsCollider == null)
            physicsCollider = GetComponent<CapsuleCollider>();

        ConfigureControlledState();
        SetRagdollActive(false);
    }

    public void ApplyImpulse(Vector3 force, float duration)
    {
        EnterTemporaryPhysics(duration, force);
    }

    public void StartSlide(Vector3 direction, float duration, float controlMultiplier)
    {
        if (motor != null)
            motor.StartSlide(direction, duration, controlMultiplier);
    }

    public void EnterRagdoll()
    {
        if (temporaryPhysicsCoroutine != null)
        {
            StopCoroutine(temporaryPhysicsCoroutine);
            temporaryPhysicsCoroutine = null;
        }

        EnterRootPhysics(Vector3.zero);
        SetRagdollActive(true);
    }

    public void ExitRagdoll()
    {
        SetRagdollActive(false);
        ExitRootPhysics();
    }

    private void EnterTemporaryPhysics(float duration, Vector3 impulse)
    {
        if (temporaryPhysicsCoroutine != null)
            StopCoroutine(temporaryPhysicsCoroutine);

        temporaryPhysicsCoroutine = StartCoroutine(TemporaryPhysicsRoutine(Mathf.Max(duration, minimumPhysicsDuration), impulse));
    }

    private IEnumerator TemporaryPhysicsRoutine(float duration, Vector3 impulse)
    {
        EnterRootPhysics(impulse);
        yield return new WaitForSeconds(duration);
        ExitRootPhysics();
        temporaryPhysicsCoroutine = null;
    }

    private void EnterRootPhysics(Vector3 impulse)
    {
        if (motor != null)
            motor.SetControlEnabled(false);

        if (controller != null)
            controller.enabled = false;

        if (physicsCollider != null)
            physicsCollider.enabled = true;

        rootBody.isKinematic = false;
        rootBody.useGravity = true;
        rootBody.interpolation = RigidbodyInterpolation.Interpolate;
        rootBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rootBody.linearVelocity = Vector3.zero;
        rootBody.angularVelocity = Vector3.zero;
        rootBody.AddForce(impulse, ForceMode.Impulse);
    }

    private void ExitRootPhysics()
    {
        rootBody.linearVelocity = Vector3.zero;
        rootBody.angularVelocity = Vector3.zero;
        rootBody.isKinematic = true;
        rootBody.useGravity = false;

        if (physicsCollider != null)
            physicsCollider.enabled = false;

        if (controller != null)
            controller.enabled = true;

        if (motor != null)
            motor.SetControlEnabled(true);
    }

    private void ConfigureControlledState()
    {
        rootBody.isKinematic = true;
        rootBody.useGravity = false;
        rootBody.interpolation = RigidbodyInterpolation.Interpolate;
        rootBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

        if (physicsCollider != null)
            physicsCollider.enabled = false;
    }

    private void SetRagdollActive(bool isActive)
    {
        if (ragdollBodies != null)
        {
            foreach (Rigidbody body in ragdollBodies)
            {
                if (body == null || body == rootBody)
                    continue;

                body.isKinematic = !isActive;
                body.useGravity = isActive;
            }
        }

        if (ragdollColliders == null)
            return;

        foreach (Collider ragdollCollider in ragdollColliders)
        {
            if (ragdollCollider == null || ragdollCollider == physicsCollider)
                continue;

            ragdollCollider.enabled = isActive;
        }
    }
}
