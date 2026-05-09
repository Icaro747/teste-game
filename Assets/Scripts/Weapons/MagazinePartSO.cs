using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Magazine")]
public class MagazinePartSO : WeaponPartSO
{
    public enum MagType { Standard, HighCapacity, ShellLoading, BoltAction }
    public MagType magType;

    [Header("Capacity by Barrel Group")]
    public int standardGroupCapacity;   // Assault, LightAssault, Silencer, Gatling
    public int precisionGroupCapacity;  // Sniper, Headhunter
    public int scatterGroupCapacity;    // Scatter, WideScatter, NarrowScatter

    public int GetCapacityForBarrel(BarrelPartSO barrel)
    {
        if (barrel == null) return standardGroupCapacity;
        switch (barrel.barrelType)
        {
            case BarrelPartSO.BarrelType.Sniper:
            case BarrelPartSO.BarrelType.Headhunter:
                return precisionGroupCapacity;
            case BarrelPartSO.BarrelType.Scatter:
            case BarrelPartSO.BarrelType.WideScatter:
            case BarrelPartSO.BarrelType.NarrowScatter:
                return scatterGroupCapacity;
            default:
                return standardGroupCapacity;
        }
    }
}
