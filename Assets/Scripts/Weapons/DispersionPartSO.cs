using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Dispersion")]
public class DispersionPartSO : WeaponPartSO
{
    public enum DispersionType { Explosive, Cluster, Flak, QuadCluster, ExtraWideCluster }

    public DispersionType dispersionType;
    public int   fragmentCount;   // Cluster/QuadCluster/ExtraWide: número de fragmentos
    public float fragmentRadius;  // raio de explosão de cada fragmento
    public float flakDuration;    // Flak: duração da área de explosões (s)
}
