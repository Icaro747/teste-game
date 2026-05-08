using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Magazine")]
public class MagazinePartSO : WeaponPartSO
{
    public enum MagType { Standard, HighCapacity, ShellLoading, BoltAction }
    public MagType magType;
}
