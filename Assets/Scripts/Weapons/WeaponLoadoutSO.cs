using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Loadout/WeaponLoadout")]
public class WeaponLoadoutSO : ScriptableObject
{
    [Header("Chassis")]
    public ChassisType chassis;

    [Header("Slots globais")]
    public StockPartSO    stock;
    public SightPartSO    sight;
    public TriggerPartSO  trigger;
    public PayloadPartSO  payload;
    public MagazinePartSO magazine;

    [Header("Slots específicos — Rifle / Pulse / Beam")]
    public BarrelPartSO barrel;

    [Header("Slots específicos — Pulse")]
    public DynamicPartSO dynamic;

    [Header("Slots específicos — Beam")]
    public CoolingPartSO cooling;

    [Header("Slots específicos — Launcher")]
    public PropulsionPartSO propulsion;
    public HullPartSO       hull;
    public DetonatorPartSO  detonator;
    public DispersionPartSO dispersion;

    [Header("Stats base do chassis")]
    public WeaponStats baseStats;

    public WeaponStats ComputeFinalStats()
    {
        // Passo 1: acumula deltas percentuais de todas as peças equipadas
        WeaponStats totalDelta = default;
        foreach (var part in GetAllEquippedParts())
        {
            var d = part.statDelta;
            totalDelta.damage            += d.damage;
            totalDelta.range             += d.range;
            totalDelta.fireRate          += d.fireRate;
            totalDelta.magazineSize      += d.magazineSize;
            totalDelta.reloadTime        += d.reloadTime;
            totalDelta.heatCapacity      += d.heatCapacity;
            totalDelta.hipSpread         += d.hipSpread;
            totalDelta.adsSpread         += d.adsSpread;
            totalDelta.moveSpreadPenalty += d.moveSpreadPenalty;
            totalDelta.spreadPerShot     += d.spreadPerShot;
            totalDelta.spreadRecovery    += d.spreadRecovery;
            totalDelta.recoilStrength    += d.recoilStrength;
            totalDelta.recoilControl     += d.recoilControl;
            totalDelta.recoilRecovery    += d.recoilRecovery;
            totalDelta.stability         += d.stability;
            totalDelta.adsSpeed          += d.adsSpeed;
        }

        // Passo 2: stat_final = base × (1 + delta_total_percentual)
        var b = baseStats;
        return new WeaponStats
        {
            damage            = Mathf.Max(0f, b.damage            * (1f + totalDelta.damage)),
            range             = Mathf.Max(0f, b.range             * (1f + totalDelta.range)),
            fireRate          = Mathf.Max(0f, b.fireRate          * (1f + totalDelta.fireRate)),
            magazineSize      = magazine != null
                ? Mathf.Max(1, magazine.GetCapacityForBarrel(barrel))
                : Mathf.Max(1, Mathf.RoundToInt(b.magazineSize * (1f + totalDelta.magazineSize))),
            reloadTime        = Mathf.Max(0f, b.reloadTime        * (1f + totalDelta.reloadTime)),
            heatCapacity      = Mathf.Max(0f, b.heatCapacity      * (1f + totalDelta.heatCapacity)),
            hipSpread         = Mathf.Max(0f, b.hipSpread         * (1f + totalDelta.hipSpread)),
            adsSpread         = Mathf.Max(0f, b.adsSpread         * (1f + totalDelta.adsSpread)),
            moveSpreadPenalty = Mathf.Max(0f, b.moveSpreadPenalty * (1f + totalDelta.moveSpreadPenalty)),
            spreadPerShot     = Mathf.Max(0f, b.spreadPerShot     * (1f + totalDelta.spreadPerShot)),
            spreadRecovery    = Mathf.Max(0f, b.spreadRecovery    * (1f + totalDelta.spreadRecovery)),
            recoilStrength    = Mathf.Max(0f, b.recoilStrength    * (1f + totalDelta.recoilStrength)),
            recoilControl     = Mathf.Clamp01(b.recoilControl     * (1f + totalDelta.recoilControl)),
            recoilRecovery    = Mathf.Max(0f, b.recoilRecovery    * (1f + totalDelta.recoilRecovery)),
            stability         = Mathf.Max(0f, b.stability         * (1f + totalDelta.stability)),
            adsSpeed          = Mathf.Max(0f, b.adsSpeed          * (1f + totalDelta.adsSpeed)),
        };
    }

    public List<WeaponPartSO> GetAllEquippedParts()
    {
        var parts = new List<WeaponPartSO>
        {
            stock, sight, trigger, payload, magazine,
            barrel, dynamic, cooling,
            propulsion, hull, detonator, dispersion
        };
        parts.RemoveAll(p => p == null);
        return parts;
    }
}
