using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Barrel")]
public class BarrelPartSO : WeaponPartSO
{
    public enum BarrelType
    {
        Assault, LightAssault, Sniper, Headhunter,
        Scatter, WideScatter, NarrowScatter,
        Silencer, Gatling,
        Cage, TriBarrel, Toob, QuadBarrel,
        Pentabarrel, Hexabarrel, Heavy
    }

    public enum RangeZone { Short, Medium, Long }

    public BarrelType barrelType;
    public RangeZone  efficientZone;    // faixa de distância onde entrega dano pleno
    public int        projectileCount;  // >1 ativa mecânica Scatter
    public float      explosionRadius;
    public bool       suppressed;
}
