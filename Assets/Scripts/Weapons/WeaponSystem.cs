// Tipos compartilhados: enums, struct e classe base abstrata.
// Cada ScriptableObject concreto está no próprio arquivo .cs.

using UnityEngine;

public enum ChassisType  { Rifle, Pulse, Beam, Launcher }
public enum GlobalSlot   { Stock, Sight, Trigger, Payload, Magazine }
public enum RifleSlot    { Barrel }
public enum PulseSlot    { Barrel, Dynamic }
public enum BeamSlot     { Barrel, Cooling }
public enum LauncherSlot { Barrel, Propulsion, Hull, Detonator, Dispersion }

[System.Serializable]
public struct WeaponStats
{
    [Header("A — Desempenho de combate")]
    public float damage;
    public float range;
    public float fireRate;
    public int   magazineSize;
    public float reloadTime;
    public float heatCapacity;

    [Header("B — Precisão e Dispersão")]
    public float hipSpread;           // era: hipAccuracy
    public float adsSpread;           // era: adsAccuracy
    public float moveSpreadPenalty;
    public float spreadPerShot;
    public float spreadRecovery;

    [Header("C — Recuo")]
    public float recoilStrength;
    public float recoilControl;
    public float recoilRecovery;

    [Header("D — Manuseio")]
    public float stability;
    public float adsSpeed;
}
// Operador + removido — combinação percentual é responsabilidade de WeaponLoadoutSO

public abstract class WeaponPartSO : ScriptableObject
{
    [Header("Identificação")]
    public string partName;
    [TextArea] public string description;

    [Header("Modificadores de stats (frações percentuais, ex: -0.15 = -15%)")]
    public WeaponStats statDelta;

    public virtual void ApplySpecialEffect(WeaponController weapon) { }
}
