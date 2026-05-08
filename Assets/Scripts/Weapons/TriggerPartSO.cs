using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/Parts/Trigger")]
public class TriggerPartSO : WeaponPartSO
{
    public enum TriggerMode { FullAuto, SemiAuto, Burst2, Burst3, Spooling, Charged, Salvo }
    public TriggerMode mode;
    public int   burstCount;
    public float chargeTime;            // Spooling / Salvo: tempo de carga total
    public float chargeTimePerBullet;   // Charged: intervalo entre balas carregadas (s)
}
