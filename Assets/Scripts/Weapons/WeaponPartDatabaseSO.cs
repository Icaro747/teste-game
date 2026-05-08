using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public enum SlotIdentifier
{
    Stock, Sight, Trigger, Payload, Magazine,
    Barrel,
    Dynamic,
    Cooling,
    Propulsion, Hull, Detonator, Dispersion
}

[CreateAssetMenu(menuName = "Loadout/WeaponPartDatabase")]
public class WeaponPartDatabaseSO : ScriptableObject
{
    [Header("Slots globais")]
    public List<StockPartSO>    stocks;
    public List<SightPartSO>    sights;
    public List<TriggerPartSO>  triggers;
    public List<PayloadPartSO>  payloads;
    public List<MagazinePartSO> magazines;

    [Header("Cano — todos os chassis")]
    public List<BarrelPartSO> barrels;

    [Header("Pulse exclusivo")]
    public List<DynamicPartSO> dynamics;

    [Header("Beam exclusivo")]
    public List<CoolingPartSO> coolings;

    [Header("Launcher exclusivo")]
    public List<PropulsionPartSO> propulsions;
    public List<HullPartSO>       hulls;
    public List<DetonatorPartSO>  detonators;
    public List<DispersionPartSO> dispersions;

    private static readonly Dictionary<ChassisType, List<SlotIdentifier>> _chassisSlots =
        new Dictionary<ChassisType, List<SlotIdentifier>>
        {
            { ChassisType.Rifle,    new List<SlotIdentifier> { SlotIdentifier.Stock, SlotIdentifier.Sight, SlotIdentifier.Trigger, SlotIdentifier.Payload, SlotIdentifier.Magazine, SlotIdentifier.Barrel } },
            { ChassisType.Pulse,    new List<SlotIdentifier> { SlotIdentifier.Stock, SlotIdentifier.Sight, SlotIdentifier.Trigger, SlotIdentifier.Payload, SlotIdentifier.Magazine, SlotIdentifier.Barrel, SlotIdentifier.Dynamic } },
            { ChassisType.Beam,     new List<SlotIdentifier> { SlotIdentifier.Stock, SlotIdentifier.Sight, SlotIdentifier.Trigger, SlotIdentifier.Payload, SlotIdentifier.Magazine, SlotIdentifier.Barrel, SlotIdentifier.Cooling } },
            { ChassisType.Launcher, new List<SlotIdentifier> { SlotIdentifier.Stock, SlotIdentifier.Sight, SlotIdentifier.Trigger, SlotIdentifier.Payload, SlotIdentifier.Magazine, SlotIdentifier.Barrel, SlotIdentifier.Propulsion, SlotIdentifier.Hull, SlotIdentifier.Detonator, SlotIdentifier.Dispersion } },
        };

    public static IReadOnlyList<SlotIdentifier> GetSlotsForChassis(ChassisType chassis)
        => _chassisSlots[chassis];

    public List<WeaponPartSO> GetPartsForSlot(SlotIdentifier slot, ChassisType chassis)
    {
        return slot switch
        {
            SlotIdentifier.Stock      => stocks?.Cast<WeaponPartSO>().ToList()      ?? new List<WeaponPartSO>(),
            SlotIdentifier.Sight      => sights?.Cast<WeaponPartSO>().ToList()      ?? new List<WeaponPartSO>(),
            SlotIdentifier.Trigger    => triggers?.Cast<WeaponPartSO>().ToList()    ?? new List<WeaponPartSO>(),
            SlotIdentifier.Payload    => payloads?.Cast<WeaponPartSO>().ToList()    ?? new List<WeaponPartSO>(),
            SlotIdentifier.Magazine   => magazines?.Cast<WeaponPartSO>().ToList()   ?? new List<WeaponPartSO>(),
            SlotIdentifier.Barrel     => barrels?.Cast<WeaponPartSO>().ToList()     ?? new List<WeaponPartSO>(),
            SlotIdentifier.Dynamic    => chassis == ChassisType.Pulse    ? dynamics?.Cast<WeaponPartSO>().ToList()    ?? new List<WeaponPartSO>() : new List<WeaponPartSO>(),
            SlotIdentifier.Cooling    => chassis == ChassisType.Beam     ? coolings?.Cast<WeaponPartSO>().ToList()    ?? new List<WeaponPartSO>() : new List<WeaponPartSO>(),
            SlotIdentifier.Propulsion => chassis == ChassisType.Launcher ? propulsions?.Cast<WeaponPartSO>().ToList() ?? new List<WeaponPartSO>() : new List<WeaponPartSO>(),
            SlotIdentifier.Hull       => chassis == ChassisType.Launcher ? hulls?.Cast<WeaponPartSO>().ToList()       ?? new List<WeaponPartSO>() : new List<WeaponPartSO>(),
            SlotIdentifier.Detonator  => chassis == ChassisType.Launcher ? detonators?.Cast<WeaponPartSO>().ToList()  ?? new List<WeaponPartSO>() : new List<WeaponPartSO>(),
            SlotIdentifier.Dispersion => chassis == ChassisType.Launcher ? dispersions?.Cast<WeaponPartSO>().ToList() ?? new List<WeaponPartSO>() : new List<WeaponPartSO>(),
            _ => new List<WeaponPartSO>()
        };
    }
}
