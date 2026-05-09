using System.Collections.Generic;
using System.Linq;
#if UNITY_EDITOR
using UnityEditor;
#endif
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
        var parts = slot switch
        {
            SlotIdentifier.Stock      => ToWeaponParts(stocks),
            SlotIdentifier.Sight      => ToWeaponParts(sights),
            SlotIdentifier.Trigger    => ToWeaponParts(triggers),
            SlotIdentifier.Payload    => ToWeaponParts(payloads),
            SlotIdentifier.Magazine   => ToWeaponParts(magazines),
            SlotIdentifier.Barrel     => ToWeaponParts(barrels),
            SlotIdentifier.Dynamic    => chassis == ChassisType.Pulse    ? ToWeaponParts(dynamics)    : new List<WeaponPartSO>(),
            SlotIdentifier.Cooling    => chassis == ChassisType.Beam     ? ToWeaponParts(coolings)    : new List<WeaponPartSO>(),
            SlotIdentifier.Propulsion => chassis == ChassisType.Launcher ? ToWeaponParts(propulsions) : new List<WeaponPartSO>(),
            SlotIdentifier.Hull       => chassis == ChassisType.Launcher ? ToWeaponParts(hulls)       : new List<WeaponPartSO>(),
            SlotIdentifier.Detonator  => chassis == ChassisType.Launcher ? ToWeaponParts(detonators)  : new List<WeaponPartSO>(),
            SlotIdentifier.Dispersion => chassis == ChassisType.Launcher ? ToWeaponParts(dispersions) : new List<WeaponPartSO>(),
            _ => new List<WeaponPartSO>()
        };

#if UNITY_EDITOR
        if (parts.Count == 0)
            parts = LoadEditorFallbackParts(slot, chassis);
#endif

        return parts;
    }

    private static List<WeaponPartSO> ToWeaponParts<T>(IEnumerable<T> source) where T : WeaponPartSO
        => source?.Where(part => part != null).Cast<WeaponPartSO>().ToList() ?? new List<WeaponPartSO>();

#if UNITY_EDITOR
    private static List<WeaponPartSO> LoadEditorFallbackParts(SlotIdentifier slot, ChassisType chassis)
    {
        var typeName = slot switch
        {
            SlotIdentifier.Stock      => nameof(StockPartSO),
            SlotIdentifier.Sight      => nameof(SightPartSO),
            SlotIdentifier.Trigger    => nameof(TriggerPartSO),
            SlotIdentifier.Payload    => nameof(PayloadPartSO),
            SlotIdentifier.Magazine   => nameof(MagazinePartSO),
            SlotIdentifier.Barrel     => nameof(BarrelPartSO),
            SlotIdentifier.Dynamic    => chassis == ChassisType.Pulse    ? nameof(DynamicPartSO)    : null,
            SlotIdentifier.Cooling    => chassis == ChassisType.Beam     ? nameof(CoolingPartSO)    : null,
            SlotIdentifier.Propulsion => chassis == ChassisType.Launcher ? nameof(PropulsionPartSO) : null,
            SlotIdentifier.Hull       => chassis == ChassisType.Launcher ? nameof(HullPartSO)       : null,
            SlotIdentifier.Detonator  => chassis == ChassisType.Launcher ? nameof(DetonatorPartSO)  : null,
            SlotIdentifier.Dispersion => chassis == ChassisType.Launcher ? nameof(DispersionPartSO) : null,
            _ => null
        };

        if (string.IsNullOrEmpty(typeName))
            return new List<WeaponPartSO>();

        return AssetDatabase.FindAssets($"t:{typeName}", new[] { "Assets/WeaponData/Parts" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .OrderBy(path => path)
            .Select(path => AssetDatabase.LoadAssetAtPath<WeaponPartSO>(path))
            .Where(part => part != null)
            .ToList();
    }
#endif
}
