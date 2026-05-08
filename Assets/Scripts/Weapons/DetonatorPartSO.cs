using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Detonator")]
public class DetonatorPartSO : WeaponPartSO
{
    public enum DetonatorType { Contact, Manual, Proximity, Timed }
    public DetonatorType detonatorType;
    public float fuseTime;
    public float proximityRadius;
}
