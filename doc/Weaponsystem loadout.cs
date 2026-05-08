// ============================================================
//  WeaponSystem_Loadout.cs
//  Arquitetura modular de armas inspirada em Loadout
//  Unity + C# — ScriptableObject-driven
// ============================================================

using System.Collections.Generic;
using UnityEngine;

// ─────────────────────────────────────────────────────────────
// 1. CHASSIS (tipo de arma)
// ─────────────────────────────────────────────────────────────

public enum ChassisType { Rifle, Pulse, Beam, Launcher }

// ─────────────────────────────────────────────────────────────
// 2. SLOTS — define QUAIS peças cada slot aceita
// ─────────────────────────────────────────────────────────────

// Slots globais (todos os chassis)
public enum GlobalSlot { Stock, Sight, Trigger, Payload, Magazine }

// Slots exclusivos por chassis
public enum RifleSlot { Barrel }
public enum PulseSlot { Barrel, Dynamic }
public enum BeamSlot { Barrel, Cooling }
public enum LauncherSlot { Barrel, Propulsion, Hull, Detonator, Dispersion }

// ─────────────────────────────────────────────────────────────
// 3. STATS BASE — struct mutável para acúmulo de modificadores
// ─────────────────────────────────────────────────────────────

[System.Serializable]
public struct WeaponStats
{
    public float damage;          // dano por tiro / por tick (Beam)
    public float range;           // alcance em unidades
    public float fireRate;        // disparos por segundo
    public float reloadTime;      // segundos
    public int magazineSize;    // munições (0 = sem carregador — ex: Beam usa calor)
    public float hipAccuracy;     // 0–1
    public float adsAccuracy;     // 0–1
    public float stability;       // 0–1
    public float heatCapacity;    // exclusivo Beam (substitui magazineSize)

    // Soma dois WeaponStats (facilita aplicar modificadores em cadeia)
    public static WeaponStats operator +(WeaponStats a, WeaponStats b) => new WeaponStats
    {
        damage = a.damage + b.damage,
        range = a.range + b.range,
        fireRate = a.fireRate + b.fireRate,
        reloadTime = a.reloadTime + b.reloadTime,
        magazineSize = a.magazineSize + b.magazineSize,
        hipAccuracy = a.hipAccuracy + b.hipAccuracy,
        adsAccuracy = a.adsAccuracy + b.adsAccuracy,
        stability = a.stability + b.stability,
        heatCapacity = a.heatCapacity + b.heatCapacity,
    };
}

// ─────────────────────────────────────────────────────────────
// 4. PEÇA BASE — ScriptableObject que qualquer peça herda
// ─────────────────────────────────────────────────────────────

[CreateAssetMenu(menuName = "Loadout/WeaponPart")]
public abstract class WeaponPartSO : ScriptableObject
{
    [Header("Identificação")]
    public string partName;
    [TextArea] public string description;

    [Header("Modificadores de stats")]
    public WeaponStats statDelta;   // Bônus/penalidades que esta peça aplica

    // Hook: lógica especial além dos stats simples (ex: Tesla que ricocheteia)
    public virtual void ApplySpecialEffect(WeaponController weapon) { }
}

// ─────────────────────────────────────────────────────────────
// 5. PEÇAS CONCRETAS — uma classe por slot (exemplos)
// ─────────────────────────────────────────────────────────────

// --- CORONHA ---
[CreateAssetMenu(menuName = "Loadout/Parts/Stock")]
public class StockPartSO : WeaponPartSO { }

// --- MIRA ---
[CreateAssetMenu(menuName = "Loadout/Parts/Sight")]
public class SightPartSO : WeaponPartSO
{
    public float zoomMultiplier;   // 1.5x, 3x, 5x…
    public bool showHealthBars;   // Bio-Scanner
    public bool xRayVision;       // X-Ray
}

// --- GATILHO ---
[CreateAssetMenu(menuName = "Loadout/Parts/Trigger")]
public class TriggerPartSO : WeaponPartSO
{
    public enum TriggerMode { FullAuto, SemiAuto, Burst2, Burst3, Spooling, Charged }
    public TriggerMode mode;
    public int burstCount;       // 2 ou 3 (quando mode == Burst*)
    public float chargeTime;       // segundos para carregar (quando mode == Charged)
}

// --- PAYLOAD ---
[CreateAssetMenu(menuName = "Loadout/Parts/Payload")]
public class PayloadPartSO : WeaponPartSO
{
    public enum PayloadType { Slug, Tesla, Health, Pyro, TheJuice }
    public PayloadType type;
    public float dotDamagePerSecond;   // Pyro
    public float healValue;            // Health
    public float buffDamageBonus;      // TheJuice
    public float chainRadius;          // Tesla
    public float shieldDamageMultiplier; // Tesla vs escudo
}

// --- CANO (compartilhado entre Rifle, Pulse, Beam) ---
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
    public BarrelType barrelType;
    public bool suppressesRadar;   // Silencer
    public float explosionRadius;   // exclusivo Launcher
}

// --- CARREGADOR (Rifle / Pulse) ---
[CreateAssetMenu(menuName = "Loadout/Parts/Magazine")]
public class MagazinePartSO : WeaponPartSO
{
    public enum MagType { Standard, HighCapacity, ShellLoading, BoltAction }
    public MagType magType;
}

// --- DINÂMICA (Pulse) ---
[CreateAssetMenu(menuName = "Loadout/Parts/Dynamic")]
public class DynamicPartSO : WeaponPartSO
{
    public enum DynamicType
    {
        Standard,
        Bouncy,
        Skipping,
        Corkscrew,
        SlowPulse
    }

    public DynamicType dynamicType;
    public int maxBounces;
    public bool arcTrajectory;
}

// --- RESFRIAMENTO (Beam) ---
[CreateAssetMenu(menuName = "Loadout/Parts/Cooling")]
public class CoolingPartSO : WeaponPartSO
{
    public float heatCapacityBonus;
    public float cooldownRateBonus;
}

// --- PROPULSÃO (Launcher) ---
[CreateAssetMenu(menuName = "Loadout/Parts/Propulsion")]
public class PropulsionPartSO : WeaponPartSO
{
    public enum PropulsionType
    {
        Rocket, Lobbed, Agile, Corkscrew,
        Turbo, SuperSlow, Mortar, Scuttle, SuperScuttle
    }
    public PropulsionType propType;
    public float projectileSpeed;
}

// --- CASCO (Launcher) ---
[CreateAssetMenu(menuName = "Loadout/Parts/Hull")]
public class HullPartSO : WeaponPartSO
{
    public enum HullType { Impact, Bouncing, Sticky, Rebounding }
    public HullType hullType;
    public int maxBounces;
    public bool stickToSurfaces;
}

// --- DETONADOR (Launcher) ---
[CreateAssetMenu(menuName = "Loadout/Parts/Detonator")]
public class DetonatorPartSO : WeaponPartSO
{
    public enum DetonatorType { Contact, Manual, Proximity, Timed }
    public DetonatorType detonatorType;
    public float fuseTime;        // Timed
    public float proximityRadius; // Proximity
}

// --- DISPERSÃO (Launcher) ---
[CreateAssetMenu(menuName = "Loadout/Parts/Dispersion")]
public class DispersionPartSO : WeaponPartSO
{
    public enum DispersionType { Explosive, Cluster, Flak, QuadCluster, ExtraWideCluster }
    public DispersionType dispType;
    public int fragmentCount;
    public float fragRadius;
}

// ─────────────────────────────────────────────────────────────
// 6. LOADOUT — o "objeto arma" montado pelo jogador
// ─────────────────────────────────────────────────────────────

[CreateAssetMenu(menuName = "Loadout/WeaponLoadout")]
public class WeaponLoadoutSO : ScriptableObject
{
    [Header("Chassis")]
    public ChassisType chassis;

    [Header("Slots globais")]
    public StockPartSO stock;
    public SightPartSO sight;
    public TriggerPartSO trigger;
    public PayloadPartSO payload;
    public MagazinePartSO magazine;  // nulo para Beam

    [Header("Slots específicos — Rifle / Pulse / Beam")]
    public BarrelPartSO barrel;

    [Header("Slots específicos — Pulse")]
    public DynamicPartSO dynamic;

    [Header("Slots específicos — Beam")]
    public CoolingPartSO cooling;

    [Header("Slots específicos — Launcher")]
    public PropulsionPartSO propulsion;
    public HullPartSO hull;
    public DetonatorPartSO detonator;
    public DispersionPartSO dispersion;

    // Stats base de cada chassis (preencher via Inspector ou via tabela do JSON)
    [Header("Stats base do chassis")]
    public WeaponStats baseStats;

    /// <summary>
    /// Calcula os stats finais somando a base com todos os modificadores das peças equipadas.
    /// </summary>
    public WeaponStats ComputeFinalStats()
    {
        WeaponStats result = baseStats;

        void Apply(WeaponPartSO part)
        {
            if (part != null) result += part.statDelta;
        }

        Apply(stock);
        Apply(sight);
        Apply(trigger);
        Apply(payload);
        Apply(magazine);
        Apply(barrel);
        Apply(dynamic);
        Apply(cooling);
        Apply(propulsion);
        Apply(hull);
        Apply(detonator);
        Apply(dispersion);

        return result;
    }

    /// <summary>
    /// Retorna todas as peças equipadas numa lista plana (útil para UI e validação).
    /// </summary>
    public List<WeaponPartSO> GetAllEquippedParts()
    {
        var parts = new List<WeaponPartSO>
            { stock, sight, trigger, payload, magazine,
              barrel, dynamic, cooling,
              propulsion, hull, detonator, dispersion };
        parts.RemoveAll(p => p == null);
        return parts;
    }
}

// ─────────────────────────────────────────────────────────────
// 7. WEAPON CONTROLLER — MonoBehaviour que executa o loadout
// ─────────────────────────────────────────────────────────────

public class WeaponController : MonoBehaviour
{
    [SerializeField] private WeaponLoadoutSO loadout;

    private WeaponStats _stats;
    private float _nextFireTime;
    private float _currentHeat;    // só Beam
    private int _currentAmmo;

    private void Start() => InitializeFromLoadout();

    public void InitializeFromLoadout()
    {
        _stats = loadout.ComputeFinalStats();
        _currentAmmo = _stats.magazineSize;
        _currentHeat = 0f;

        // Aplica efeitos especiais de cada peça
        foreach (var part in loadout.GetAllEquippedParts())
            part.ApplySpecialEffect(this);

        Debug.Log($"[WeaponController] Chassis={loadout.chassis} " +
                  $"| Dano={_stats.damage:F2} | Alcance={_stats.range:F0} " +
                  $"| Cad={_stats.fireRate:F2}/s | Mag={_stats.magazineSize}");
    }

    public void TryFire()
    {
        if (Time.time < _nextFireTime) return;

        switch (loadout.chassis)
        {
            case ChassisType.Beam:
                FireBeam();
                break;
            default:
                FireProjectile();
                break;
        }
    }

    private void FireProjectile()
    {
        if (_currentAmmo <= 0) { StartReload(); return; }

        _nextFireTime = Time.time + (1f / _stats.fireRate);
        _currentAmmo--;

        // TODO: instanciar projétil, aplicar payload, dinâmica, casco, detonador
        Debug.Log($"Disparo! Ammo restante: {_currentAmmo}/{_stats.magazineSize}");
    }

    private void FireBeam()
    {
        if (_currentHeat >= _stats.heatCapacity) return;

        _currentHeat += Time.deltaTime * _stats.fireRate;
        // TODO: raycast contínuo, aplicar damage * Time.deltaTime
    }

    private void StartReload()
    {
        // TODO: coroutine de recarga usando _stats.reloadTime
        Debug.Log($"Recarregando em {_stats.reloadTime:F2}s…");
        _currentAmmo = _stats.magazineSize;
    }

    // Exposto para PayloadPartSO.ApplySpecialEffect
    public WeaponStats Stats => _stats;
    public WeaponLoadoutSO Loadout => loadout;
}