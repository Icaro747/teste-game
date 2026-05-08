using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Dynamic")]
public class DynamicPartSO : WeaponPartSO
{
    public enum DynamicType { Standard, Bouncy, Skipping, Corkscrew, SlowPulse }
    public DynamicType dynamicType;
    public int  maxBounces;
    public bool arcTrajectory;
}
