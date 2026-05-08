using UnityEngine;

public interface ICharacterPhysicsReceiver
{
    void ApplyImpulse(Vector3 force, float duration);
    void StartSlide(Vector3 direction, float duration, float controlMultiplier);
}
