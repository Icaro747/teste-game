// ============================================================
//  WeaponPartGenerator.cs  (Editor-only)
//  Menu: Tools > Weapon System > Generate Parts from JSON
//
//  Lê doc/data.json e cria ScriptableObject .asset para cada
//  peça global e específica por chassis.
//  Saída: Assets/WeaponData/Parts/<Slot>/
// ============================================================

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class WeaponPartGenerator
{
    private const string OutputRoot = "Assets/WeaponData/Parts";

    // Caminho relativo à raiz do projeto (um nível acima de Assets/)
    private static string JsonPath =>
        Path.Combine(Application.dataPath, "..", "doc", "data.json");

    [MenuItem("Tools/Weapon System/Generate Parts from JSON")]
    public static void Generate()
    {
        if (!File.Exists(JsonPath))
        {
            Debug.LogError($"[WeaponPartGenerator] Arquivo não encontrado: {JsonPath}");
            return;
        }

        string raw = File.ReadAllText(JsonPath);
        WeaponDataRoot data = JsonUtility.FromJson<WeaponDataRoot>(raw);

        if (data == null)
        {
            Debug.LogError("[WeaponPartGenerator] Falha ao deserializar data.json.");
            return;
        }

        int created = 0;

        // Peças globais
        foreach (var item in data.global_equipment)
            created += CreatePart(item.slot, item.name, item.description);

        // Peças específicas por chassis
        foreach (var weapon in data.weapon_types)
            foreach (var item in weapon.specific_equipment)
                created += CreatePart(item.slot, item.name, item.description, weapon.name);

        // Stats base dos chassis
        CreateChassisLoadouts(data.weapon_types);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        string absOut = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputRoot));
        EditorUtility.RevealInFinder(absOut);
        Debug.Log($"[WeaponPartGenerator] Concluído — {created} assets criados em {OutputRoot}");
    }

    // ── Criação de peças ─────────────────────────────────────

    private static int CreatePart(string slot, string name, string description,
                                  string chassisHint = "")
    {
        string folder = SlotToFolder(slot);
        EnsureFolder(folder);

        ScriptableObject so = SlotToSO(slot);
        if (so == null)
        {
            Debug.LogWarning($"[WeaponPartGenerator] Slot desconhecido: '{slot}' ({name})");
            return 0;
        }

        var part = so as WeaponPartSO;
        if (part != null)
        {
            part.partName   = name;
            part.description = description;
        }

        string safeName  = SafeFilename(name);
        string assetPath = $"{folder}/{safeName}.asset";

        if (File.Exists(Path.Combine(Application.dataPath, "..", assetPath)))
            return 0;   // já existe, não sobrescrever

        AssetDatabase.CreateAsset(so, assetPath);
        return 1;
    }

    private static void CreateChassisLoadouts(List<WeaponTypeDef> types)
    {
        string folder = $"{OutputRoot}/Loadouts";
        EnsureFolder(folder);

        var statsMap = new Dictionary<string, WeaponStats>
        {
            ["Rifle"]             = new WeaponStats { damage=7.23f,  range=125f, fireRate=11.76f, reloadTime=1.60f, magazineSize=50,  hipSpread=0.37f, adsSpread=0.81f, stability=42.26f },
            ["Pulso (Pulse)"]     = new WeaponStats { damage=8.7f,   range=125f, fireRate=8.33f,  reloadTime=1.60f, magazineSize=50,  hipSpread=0.68f, adsSpread=0.93f, stability=42.26f },
            ["Feixe (Beam)"]      = new WeaponStats { damage=41.99f, range=125f, fireRate=15.02f, reloadTime=0.77f, magazineSize=0,   hipSpread=1f,    adsSpread=1f,    stability=42.26f, heatCapacity=35f },
            ["Lançador (Launcher)"]= new WeaponStats { damage=51.64f, range=50f,  fireRate=0.59f,  reloadTime=1.69f, magazineSize=1,   hipSpread=0.60f, adsSpread=0.96f, stability=29.71f },
        };

        var chassisMap = new Dictionary<string, ChassisType>
        {
            ["Rifle"]              = ChassisType.Rifle,
            ["Pulso (Pulse)"]      = ChassisType.Pulse,
            ["Feixe (Beam)"]       = ChassisType.Beam,
            ["Lançador (Launcher)"]= ChassisType.Launcher,
        };

        foreach (var w in types)
        {
            if (!statsMap.TryGetValue(w.name, out var stats)) continue;
            if (!chassisMap.TryGetValue(w.name, out var chassis)) continue;

            string safeName  = SafeFilename(w.name);
            string assetPath = $"{folder}/Loadout_{safeName}.asset";
            if (File.Exists(Path.Combine(Application.dataPath, "..", assetPath))) continue;

            var loadout = ScriptableObject.CreateInstance<WeaponLoadoutSO>();
            loadout.chassis   = chassis;
            loadout.baseStats = stats;

            AssetDatabase.CreateAsset(loadout, assetPath);
        }
    }

    // ── Mapeamentos ──────────────────────────────────────────

    private static string SlotToFolder(string slot) => slot switch
    {
        "Coronha"     => $"{OutputRoot}/Stock",
        "Mira"        => $"{OutputRoot}/Sight",
        "Gatilho"     => $"{OutputRoot}/Trigger",
        "Payload"     => $"{OutputRoot}/Payload",
        "Carregador"  => $"{OutputRoot}/Magazine",
        "Cano"        => $"{OutputRoot}/Barrel",
        "Dinâmica"    => $"{OutputRoot}/Dynamic",
        "Resfriamento"=> $"{OutputRoot}/Cooling",
        "Propulsão"   => $"{OutputRoot}/Propulsion",
        "Casco"       => $"{OutputRoot}/Hull",
        "Detonador"   => $"{OutputRoot}/Detonator",
        "Dispersão"   => $"{OutputRoot}/Dispersion",
        _             => $"{OutputRoot}/Unknown",
    };

    private static ScriptableObject SlotToSO(string slot) => slot switch
    {
        "Coronha"      => ScriptableObject.CreateInstance<StockPartSO>(),
        "Mira"         => ScriptableObject.CreateInstance<SightPartSO>(),
        "Gatilho"      => ScriptableObject.CreateInstance<TriggerPartSO>(),
        "Payload"      => ScriptableObject.CreateInstance<PayloadPartSO>(),
        "Carregador"   => ScriptableObject.CreateInstance<MagazinePartSO>(),
        "Cano"         => ScriptableObject.CreateInstance<BarrelPartSO>(),
        "Dinâmica"     => ScriptableObject.CreateInstance<DynamicPartSO>(),
        "Resfriamento" => ScriptableObject.CreateInstance<CoolingPartSO>(),
        "Propulsão"    => ScriptableObject.CreateInstance<PropulsionPartSO>(),
        "Casco"        => ScriptableObject.CreateInstance<HullPartSO>(),
        "Detonador"    => ScriptableObject.CreateInstance<DetonatorPartSO>(),
        "Dispersão"    => ScriptableObject.CreateInstance<DispersionPartSO>(),
        _              => null,
    };

    // ── Utilitários ──────────────────────────────────────────

    private static void EnsureFolder(string assetPath)
    {
        // Cria hierarquia de pastas se necessário
        string[] parts = assetPath.Split('/');
        string current = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static string SafeFilename(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c.ToString(), "_");
        return name.Replace(" ", "_").Replace("/", "_");
    }

    // ── Classes de deserialização JSON ───────────────────────

    [Serializable] private class WeaponDataRoot
    {
        public List<EquipmentDef> global_equipment;
        public List<WeaponTypeDef> weapon_types;
    }

    [Serializable] private class WeaponTypeDef
    {
        public string name;
        public string description;
        public List<EquipmentDef> specific_equipment;
    }

    [Serializable] private class EquipmentDef
    {
        public string name;
        public string slot;
        public string description;
    }
}
#endif
