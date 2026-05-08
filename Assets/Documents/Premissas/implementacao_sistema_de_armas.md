# Plano de Implementação — Sistema de Armas

> Documento técnico que descreve todas as modificações de código necessárias para alinhar  
> a implementação Unity com a documentação de design atualizada.  
> Referência: `guia_pecas_armas.md` · `data_basa.json`

---

## Índice

1. [Visão geral das mudanças](#1-visão-geral-das-mudanças)
2. [Fase 1 — WeaponStats (base de tudo)](#2-fase-1--weaponstats-base-de-tudo)
3. [Fase 2 — Fórmula de combinação percentual](#3-fase-2--fórmula-de-combinação-percentual)
4. [Fase 3 — HullPartSO e enums alinhados](#4-fase-3--hullpartso-e-enums-alinhados)
5. [Fase 4 — WeaponController (sistemas de feedback)](#5-fase-4--weaponcontroller-sistemas-de-feedback)
6. [Fase 5 — BarrelPartSO e peças com novos campos](#6-fase-5--barrelpartso-e-peças-com-novos-campos)
7. [Fase 6 — Projectile (mecânicas qualitativas)](#7-fase-6--projectile-mecânicas-qualitativas)
8. [Resumo de arquivos e prioridades](#8-resumo-de-arquivos-e-prioridades)
9. [Assets existentes — checklist pós-Fase 1](#9-assets-existentes--checklist-pós-fase-1)

---

## 1. Visão geral das mudanças

### Problema central

O sistema atual combina efeitos de peças por **soma de valores absolutos**:

```
stat_final = baseStats + part1.statDelta + part2.statDelta + ...
```

O design especifica modificadores **percentuais** (ex.: `−15%`, `+20%`).  
A fórmula correta é:

```
stat_final = stat_base × (1 + Σ delta_percentual_de_cada_peça)
```

Além disso, o struct `WeaponStats` possui 9 campos enquanto o design define 16 (em 4 grupos funcionais). Sete campos estão ausentes e dois têm nomes desatualizados.

### Dois mundos de efeitos

| Tipo | Como combinar | Exemplos |
|---|---|---|
| **Stats numéricos** | Fórmula percentual — uma passagem por todas as peças | damage, fireRate, hipSpread, recoilStrength |
| **Comportamentos qualitativos** | Não somáveis — lidos diretamente da peça equipada | TriggerMode, HullType, DynamicType, DispersionType |

Os comportamentos qualitativos já funcionam corretamente no código (enums lidos por `loadout.trigger.mode`, etc.). Não precisam de mudanças estruturais, apenas de implementação das mecânicas ainda ausentes (bounce, detonadores, dispersão).

---

## 2. Fase 1 — WeaponStats (base de tudo)

**Arquivo:** `Assets/Scripts/Weapons/WeaponSystem.cs`  
**Prioridade:** 🔴 Crítica — todos os outros passos dependem disto

### O que muda

| Campo | Ação |
|---|---|
| `hipAccuracy` | Renomear → `hipSpread` |
| `adsAccuracy` | Renomear → `adsSpread` |
| `moveSpreadPenalty` | Adicionar |
| `spreadPerShot` | Adicionar |
| `spreadRecovery` | Adicionar |
| `recoilStrength` | Adicionar |
| `recoilControl` | Adicionar |
| `recoilRecovery` | Adicionar |
| `adsSpeed` | Adicionar |
| operador `+` | Remover — substituído por lógica no LoadoutSO |

### Antes

```csharp
[System.Serializable]
public struct WeaponStats
{
    public float damage;
    public float range;
    public float fireRate;
    public float reloadTime;
    public int   magazineSize;
    public float hipAccuracy;
    public float adsAccuracy;
    public float stability;
    public float heatCapacity;

    public static WeaponStats operator +(WeaponStats a, WeaponStats b) => new WeaponStats
    {
        damage       = a.damage       + b.damage,
        // ...todos os campos...
    };
}
```

### Depois

```csharp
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
    public float moveSpreadPenalty;   // NOVO: spread adicional ao se mover
    public float spreadPerShot;       // NOVO: bloom acumulado por tiro
    public float spreadRecovery;      // NOVO: recuperação de dispersão/s

    [Header("C — Recuo")]
    public float recoilStrength;      // NOVO: kick da câmera por tiro
    public float recoilControl;       // NOVO: reduz deriva durante rajadas
    public float recoilRecovery;      // NOVO: retorno ao ponto original/s

    [Header("D — Manuseio")]
    public float stability;           // sway passivo da arma
    public float adsSpeed;            // NOVO: tempo para entrar/sair do ADS (s)
}
// Operador + REMOVIDO — combinação é responsabilidade de WeaponLoadoutSO
```

### Convenção dos valores em statDelta

A partir desta fase, os valores em `statDelta` representam **frações percentuais**:

```
statDelta.damage        = -0.15  →  reduz dano em 15%
statDelta.recoilStrength = 0.25  →  aumenta força de recuo em 25%
statDelta.hipSpread      = -0.20 →  reduz dispersão livre em 20% (melhor precisão)
statDelta.fireRate       = -0.15 →  reduz cadência em 15%
```

Os campos `statDelta` de cada `WeaponPartSO` continuam sendo do tipo `WeaponStats` — apenas a semântica dos valores muda. Nenhuma mudança estrutural em `WeaponPartSO`.

---

## 3. Fase 2 — Fórmula de combinação percentual

**Arquivo:** `Assets/Scripts/Weapons/WeaponLoadoutSO.cs`  
**Prioridade:** 🔴 Crítica — depende da Fase 1

### Antes

```csharp
public WeaponStats ComputeFinalStats()
{
    WeaponStats result = baseStats;
    void Apply(WeaponPartSO part) { if (part != null) result += part.statDelta; }
    Apply(stock); Apply(sight); Apply(trigger); Apply(payload);
    Apply(magazine); Apply(barrel); Apply(dynamic); Apply(cooling);
    Apply(propulsion); Apply(hull); Apply(detonator); Apply(dispersion);
    return result;
}
```

### Depois

```csharp
public WeaponStats ComputeFinalStats()
{
    // Passo 1: acumula deltas percentuais de todas as peças
    WeaponStats totalDelta = default;
    foreach (var part in GetAllEquippedParts())
    {
        var d = part.statDelta;
        totalDelta.damage             += d.damage;
        totalDelta.range              += d.range;
        totalDelta.fireRate           += d.fireRate;
        totalDelta.magazineSize       += d.magazineSize;
        totalDelta.reloadTime         += d.reloadTime;
        totalDelta.heatCapacity       += d.heatCapacity;
        totalDelta.hipSpread          += d.hipSpread;
        totalDelta.adsSpread          += d.adsSpread;
        totalDelta.moveSpreadPenalty  += d.moveSpreadPenalty;
        totalDelta.spreadPerShot      += d.spreadPerShot;
        totalDelta.spreadRecovery     += d.spreadRecovery;
        totalDelta.recoilStrength     += d.recoilStrength;
        totalDelta.recoilControl      += d.recoilControl;
        totalDelta.recoilRecovery     += d.recoilRecovery;
        totalDelta.stability          += d.stability;
        totalDelta.adsSpeed           += d.adsSpeed;
    }

    // Passo 2: aplica stat_final = base × (1 + delta_total)
    // Mathf.Max garante que stats críticos nunca fiquem negativos
    var b = baseStats;
    return new WeaponStats
    {
        damage            = Mathf.Max(0f, b.damage           * (1f + totalDelta.damage)),
        range             = Mathf.Max(0f, b.range            * (1f + totalDelta.range)),
        fireRate          = Mathf.Max(0f, b.fireRate         * (1f + totalDelta.fireRate)),
        magazineSize      = Mathf.Max(1,  Mathf.RoundToInt(
                                b.magazineSize * (1f + totalDelta.magazineSize))),
        reloadTime        = Mathf.Max(0f, b.reloadTime       * (1f + totalDelta.reloadTime)),
        heatCapacity      = Mathf.Max(0f, b.heatCapacity     * (1f + totalDelta.heatCapacity)),
        hipSpread         = Mathf.Max(0f, b.hipSpread        * (1f + totalDelta.hipSpread)),
        adsSpread         = Mathf.Max(0f, b.adsSpread        * (1f + totalDelta.adsSpread)),
        moveSpreadPenalty = Mathf.Max(0f, b.moveSpreadPenalty * (1f + totalDelta.moveSpreadPenalty)),
        spreadPerShot     = Mathf.Max(0f, b.spreadPerShot    * (1f + totalDelta.spreadPerShot)),
        spreadRecovery    = Mathf.Max(0f, b.spreadRecovery   * (1f + totalDelta.spreadRecovery)),
        recoilStrength    = Mathf.Max(0f, b.recoilStrength   * (1f + totalDelta.recoilStrength)),
        recoilControl     = Mathf.Clamp01(b.recoilControl    * (1f + totalDelta.recoilControl)),
        recoilRecovery    = Mathf.Max(0f, b.recoilRecovery   * (1f + totalDelta.recoilRecovery)),
        stability         = Mathf.Max(0f, b.stability        * (1f + totalDelta.stability)),
        adsSpeed          = Mathf.Max(0f, b.adsSpeed         * (1f + totalDelta.adsSpeed)),
    };
}
```

> **Nota:** `recoilControl` é limitado entre 0 e 1 porque representa uma fração de compensação (0% a 100%). Os demais campos aceitam qualquer valor ≥ 0.

---

## 4. Fase 3 — HullPartSO e enums alinhados

**Arquivo:** `Assets/Scripts/Weapons/HullPartSO.cs`  
**Prioridade:** 🔴 Crítica (os assets existentes referenciam os valores antigos do enum)

### Enum HullType — renomear valores

```csharp
// Antes
public enum HullType { Impact, Bouncing, Sticky, Rebounding }

// Depois — alinhado com documentação unificada Casco
public enum HullType { Impact, Rubber, SuperRubber, Burr }
```

### Adicionar campos operacionais

```csharp
[CreateAssetMenu(menuName = "Parts/Hull")]
public class HullPartSO : WeaponPartSO
{
    public HullType hullType;
    public int      maxBounces;    // NOVO: usado pelo SuperRubber (quantas vezes ricocheteía)
    public float    stickDuration; // NOVO: Burr — quanto tempo fica grudado antes de cair (0 = permanente)
}
```

---

## 5. Fase 4 — WeaponController (sistemas de feedback)

**Arquivo:** `Assets/Scripts/Weapons/WeaponController.cs`  
**Prioridade:** 🟡 Alta — depende das Fases 1 e 2

### 5A — Novos campos de estado

```csharp
// Adicionar junto aos campos privados existentes
private float _currentSpread;     // spread acumulado (bloom)
private float _recoilAccum;       // recuo acumulado pendente de recuperação
private bool  _isAiming;          // true quando em ADS
private bool  _isMoving;          // alimentado pelo CharacterMotor
private Camera _cam;              // referência à câmera principal
```

### 5B — Spooling corrigido (50% → 200% da cadência base)

**Problema atual:** rampa vai de 1× a 3× (100% a 300%).  
**Correto:** rampa de 0.5× a 2× (50% a 200%).

```csharp
// Antes
_spoolingSpeed = Mathf.MoveTowards(_spoolingSpeed, 3f, Time.deltaTime * 4f);
_nextFireTime  = Time.time + 1f / (_stats.fireRate * _spoolingSpeed);

// Depois
_spoolingSpeed = Mathf.MoveTowards(_spoolingSpeed, 2f, Time.deltaTime * 2f);
float effectiveRate = _stats.fireRate * _spoolingSpeed;
if (Time.time >= _nextFireTime)
{
    _nextFireTime = Time.time + 1f / effectiveRate;
    ConsumeAndFire();
}
```

> A velocidade de decaimento ao soltar também deve ser ajustada:  
> antes `8f` → manter ou ajustar conforme sensação desejada.

---

### 5C — Charged trigger corrigido (N projéteis simultâneos)

**Problema atual:** dispara 1 projétil com multiplicador de dano 1× a 2×.  
**Correto:** carrega balas do carregador uma por uma; ao soltar, dispara todas simultaneamente.

```csharp
private void HandleCharged(bool held, bool pressed)
{
    float chargeTimePerBullet = (loadout.trigger != null && loadout.trigger.chargeTime > 0f)
        ? loadout.trigger.chargeTime
        : 0.2f;     // 0.2s por bala por padrão

    if (held)
    {
        _chargeAccum += Time.deltaTime;
        _chargeFired = false;
    }
    else if (_chargeAccum > 0f && !_chargeFired)
    {
        _chargeFired = true;

        // Quantas balas foram carregadas? Limitado pelo carregador atual
        int bulletsLoaded = Mathf.Clamp(
            Mathf.FloorToInt(_chargeAccum / chargeTimePerBullet),
            1, _currentAmmo);

        // Dispara N projéteis simultâneos, cada um consome 1 bala
        for (int i = 0; i < bulletsLoaded; i++)
        {
            if (_currentAmmo <= 0) break;
            ConsumeAndFire();
        }
        _chargeAccum = 0f;
    }

    if (!held && _chargeAccum <= 0f) _chargeFired = false;
}
```

---

### 5D — Sistema de Spread e Bloom

```csharp
// Chamar em Update quando não está atirando:
private void RecoverSpread()
{
    if (_currentSpread > 0f)
        _currentSpread = Mathf.Max(0f, _currentSpread - _stats.spreadRecovery * Time.deltaTime);
}

// Dentro de SpawnProjectile, substituir o bloco de rotação atual:
private Quaternion ComputeFireRotation(float spreadDeg = 0f)
{
    Quaternion baseRot = firePoint.rotation;

    if (_aimPoint.HasValue)
    {
        Vector3 dir = (_aimPoint.Value - firePoint.position).normalized;
        if (dir.sqrMagnitude > 0.001f)
            baseRot = Quaternion.LookRotation(dir, Vector3.up);
    }

    float baseSpread  = _isAiming ? _stats.adsSpread : _stats.hipSpread;
    float movePenalty = _isMoving ? _stats.moveSpreadPenalty : 0f;
    float totalSpread = baseSpread + movePenalty + _currentSpread + spreadDeg;

    baseRot *= Quaternion.Euler(
        Random.Range(-totalSpread, totalSpread),
        Random.Range(-totalSpread, totalSpread),
        0f);

    // Acumula bloom após o disparo
    _currentSpread = Mathf.Min(
        _currentSpread + _stats.spreadPerShot,
        totalSpread * 2f);   // cap de bloom em 2× o spread total atual

    return baseRot;
}
```

---

### 5E — Sistema de Recuo

```csharp
private void ApplyRecoil()
{
    if (_cam == null) return;

    // recoilControl reduz o kick efetivo (0 = sem controle, 1 = controle total)
    float kick = _stats.recoilStrength * (1f - _stats.recoilControl * 0.5f);
    _recoilAccum += kick;
    _cam.transform.Rotate(-kick, 0f, 0f);   // empurra a mira para cima
}

// Chamar em Update quando não está atirando:
private void RecoverRecoil()
{
    if (_recoilAccum <= 0f) return;

    float step = _stats.recoilRecovery * Time.deltaTime;
    step = Mathf.Min(step, _recoilAccum);
    _recoilAccum -= step;
    _cam.transform.Rotate(step, 0f, 0f);    // retorna a mira ao ponto original
}
```

> **Integração:** `ApplyRecoil()` deve ser chamado dentro de `ConsumeAndFire()`.  
> `RecoverRecoil()` e `RecoverSpread()` chamados em `Update()` quando `!fireHeld`.

---

## 6. Fase 5 — BarrelPartSO e peças com novos campos

**Prioridade:** 🟡 Alta — necessário para Scatter e Range Zones

### BarrelPartSO — adicionar campos

```csharp
[CreateAssetMenu(menuName = "Parts/Barrel")]
public class BarrelPartSO : WeaponPartSO
{
    public enum BarrelType
    {
        Assault, LightAssault, Sniper, Headhunter,
        Scatter, WideScatter, NarrowScatter,
        Silencer, Gatling
    }

    public enum RangeZone { Short, Medium, Long }

    public BarrelType barrelType;
    public RangeZone  efficientZone;    // NOVO: faixa onde entrega dano pleno
    public int        projectileCount;  // NOVO: >1 ativa mecânica Scatter
    public float      explosionRadius;  // mantido
    public bool       suppressed;       // mantido
}
```

### TriggerPartSO — adicionar campo

```csharp
public class TriggerPartSO : WeaponPartSO
{
    public enum TriggerMode { FullAuto, SemiAuto, Burst2, Burst3, Spooling, Charged, Salvo }

    public TriggerMode mode;
    public float       chargeTime;           // mantido (Spooling e Salvo)
    public float       chargeTimePerBullet;  // NOVO: Charged — intervalo entre balas carregadas (s)
}
```

### DetonatorPartSO — adicionar campos

```csharp
public class DetonatorPartSO : WeaponPartSO
{
    public enum DetonatorType { Contact, Manual, Proximity, Timed }

    public DetonatorType detonatorType;
    public float         fuseTime;         // NOVO: Timed — segundos até detonar (padrão: 5)
    public float         proximityRadius;  // NOVO: Proximity — raio de detecção de inimigos
}
```

### DispersionPartSO — adicionar campo

```csharp
public class DispersionPartSO : WeaponPartSO
{
    public enum DispersionType { Explosive, Cluster, Flak, QuadCluster, ExtraWideCluster }

    public DispersionType dispersionType;
    public int            fragmentCount;    // NOVO: Cluster/QuadCluster/ExtraWide — número de fragmentos
    public float          fragmentRadius;   // NOVO: raio de explosão de cada fragmento
    public float          flakDuration;     // NOVO: Flak — duração da área de explosões (s)
}
```

---

## 7. Fase 6 — Projectile (mecânicas qualitativas)

**Arquivo:** `Assets/Scripts/Weapons/Projectile.cs`  
**Prioridade:** 🟡 Média — depende das Fases 3, 4 e 5

### 7A — Novos parâmetros em Initialize

```csharp
public void Initialize(
    WeaponStats      stats,
    PayloadPartSO    payload,
    ChassisType      chassis,
    float            damageMultiplier = 1f,
    float            speedOverride    = 0f,
    float            damageOverride   = -1f,    // NOVO: usado pelo Scatter
    HullPartSO       hull             = null,   // NOVO
    DetonatorPartSO  detonator        = null,   // NOVO
    DispersionPartSO dispersion       = null,   // NOVO
    BarrelPartSO.RangeZone efficientZone = BarrelPartSO.RangeZone.Medium) // NOVO
{
    _stats           = stats;
    _payload         = payload;
    _chassis         = chassis;
    _damageMultiplier = damageMultiplier;
    _damage          = damageOverride >= 0f ? damageOverride : stats.damage * damageMultiplier;
    _hull            = hull;
    _detonator       = detonator;
    _dispersion      = dispersion;
    _efficientZone   = efficientZone;

    float speed = speedOverride > 0f ? speedOverride : DefaultSpeed;
    _rb.linearVelocity = transform.forward * speed;

    SetupDetonator();
    Destroy(gameObject, 8f);
}
```

---

### 7B — Scatter: spawn de N projéteis no WeaponController

A mecânica Scatter não é responsabilidade do `Projectile` — é do `WeaponController` ao spawnar:

```csharp
// Em WeaponController.SpawnProjectile():
private void SpawnProjectile(float damageMultiplier = 1f, float spreadDeg = 0f)
{
    if (projectilePrefab == null || firePoint == null) return;

    bool isScatter = loadout.barrel != null && loadout.barrel.projectileCount > 1;
    int  count     = isScatter ? loadout.barrel.projectileCount : 1;

    // Dano total (com bônus 2× do cano Scatter) dividido entre os N projéteis
    float totalDamage  = _stats.damage * damageMultiplier;
    float damagePerProj = totalDamage / count;

    for (int i = 0; i < count; i++)
    {
        Quaternion rot = ComputeFireRotation(spreadDeg);

        var go   = Instantiate(projectilePrefab, firePoint.position, rot);
        var proj = go.GetComponent<Projectile>();
        proj?.Initialize(
            _stats, loadout.payload, loadout.chassis,
            damageMultiplier: 1f,
            damageOverride:   damagePerProj,
            hull:             loadout.hull,
            detonator:        loadout.detonator,
            dispersion:       loadout.dispersion,
            efficientZone:    loadout.barrel?.efficientZone ?? BarrelPartSO.RangeZone.Medium);
    }
}
```

---

### 7C — Hull behavior (Launcher)

```csharp
private void HandleLauncherCollision(Collision collision)
{
    if (_hull == null || _hull.hullType == HullType.Impact)
    {
        Explode(collision.GetContact(0).point);
        return;
    }

    switch (_hull.hullType)
    {
        case HullType.Rubber:
            BounceOnce(collision);
            break;

        case HullType.SuperRubber:
            if (_bounceCount < _hull.maxBounces)
            {
                _bounceCount++;
                BounceOnce(collision);
            }
            else
                Explode(collision.GetContact(0).point);
            break;

        case HullType.Burr:
            StickTo(collision);
            break;
    }
}

private void BounceOnce(Collision collision)
{
    var contact = collision.GetContact(0);
    Vector3 reflected = Vector3.Reflect(_rb.linearVelocity.normalized, contact.normal);
    _rb.linearVelocity = reflected * _rb.linearVelocity.magnitude;
}

private void StickTo(Collision collision)
{
    _rb.isKinematic = true;
    transform.SetParent(collision.transform);  // gruda no alvo
    // Detonador de Proximidade assume o controle a partir daqui
    // Detonador de Contato: ignora (não explodiu ao impacto)
}
```

> **Novos campos de estado necessários em Projectile:**
> ```csharp
> private HullPartSO       _hull;
> private DetonatorPartSO  _detonator;
> private DispersionPartSO _dispersion;
> private int              _bounceCount;
> private BarrelPartSO.RangeZone _efficientZone;
> private float            _damage;     // dano já calculado (permite override do Scatter)
> ```

---

### 7D — Detonadores

```csharp
private void SetupDetonator()
{
    if (_detonator == null) return;

    switch (_detonator.detonatorType)
    {
        case DetonatorType.Timed:
            Invoke(nameof(ForceDetonate), _detonator.fuseTime);
            break;

        case DetonatorType.Proximity:
            StartCoroutine(ProximityWatch());
            break;

        // Contact: tratado em OnCollisionEnter (comportamento padrão)
        // Manual:  aguarda chamada pública TriggerManualDetonate()
    }
}

public void TriggerManualDetonate()
{
    if (!_exploded) ForceDetonate();
}

private void ForceDetonate()
{
    Explode(transform.position);
}

private IEnumerator ProximityWatch()
{
    while (!_exploded)
    {
        var hits = Physics.OverlapSphere(transform.position, _detonator.proximityRadius);
        foreach (var h in hits)
        {
            if (h.CompareTag("Enemy"))
            {
                ForceDetonate();
                yield break;
            }
        }
        yield return new WaitForSeconds(0.1f);
    }
}
```

> **Integração Manual:** `WeaponController` deve expor um método `TriggerManualDetonate()`  
> que encontra o projétil ativo mais recente e chama `proj.TriggerManualDetonate()`.  
> O input de detonação manual deve ser mapeado no `PlayerCharacterInput`.

---

### 7E — Padrões de Dispersão

```csharp
private void Explode(Vector3 point)
{
    _exploded = true;

    if (_dispersion == null || _dispersion.dispersionType == DispersionType.Explosive)
    {
        ApplyAreaDamage(point, explosionRadius: 3f);
    }
    else
    {
        switch (_dispersion.dispersionType)
        {
            case DispersionType.Cluster:
            case DispersionType.QuadCluster:
            case DispersionType.ExtraWideCluster:
                SpawnFragments(point,
                    count:  _dispersion.fragmentCount,
                    radius: _dispersion.fragmentRadius);
                break;

            case DispersionType.Flak:
                StartCoroutine(FlakArea(point, _dispersion.flakDuration));
                break;
        }
    }

    DestroyProjectile();
}

private void SpawnFragments(Vector3 origin, int count, float radius)
{
    for (int i = 0; i < count; i++)
    {
        Vector3 dir = Random.onUnitSphere;
        dir.y = Mathf.Abs(dir.y);     // fragmentos sobem e caem, não vão para baixo

        var go   = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(dir));
        var proj = go.GetComponent<Projectile>();
        proj?.Initialize(_stats, _payload, _chassis, damageMultiplier: 0.5f);
        // Fragmentos causam 50% do dano base
    }
}

private IEnumerator FlakArea(Vector3 center, float duration)
{
    float elapsed = 0f;
    float interval = 0.15f;   // mini-explosão a cada 150ms

    while (elapsed < duration)
    {
        Vector3 pos = center + Random.insideUnitSphere * 4f;
        ApplyAreaDamage(pos, explosionRadius: 1f);
        elapsed += interval;
        yield return new WaitForSeconds(interval);
    }
}
```

---

### 7F — Faixas de alcance de dano (Range Zones)

Aplicado no cálculo de dano para chassis não-Launcher (Rifle, Pulse, Beam):

```csharp
// Em ApplyPayload, antes de chamar TakeDamage:
private float ApplyRangeZoneFalloff(float rawDamage, float hitDistance)
{
    if (_chassis == ChassisType.Launcher) return rawDamage;  // Launcher usa explosão em área

    float ratio = Mathf.Clamp01(hitDistance / _stats.range);

    BarrelPartSO.RangeZone currentZone =
        ratio < 0.33f ? BarrelPartSO.RangeZone.Short  :
        ratio < 0.67f ? BarrelPartSO.RangeZone.Medium :
                        BarrelPartSO.RangeZone.Long;

    if (currentZone == _efficientZone) return rawDamage;

    int zoneDiff = Mathf.Abs((int)currentZone - (int)_efficientZone);
    float modifier = zoneDiff == 1 ? 0.70f : 0.40f;
    return rawDamage * modifier;
}
```

> **Nota:** o projétil precisa receber a distância ao alvo. Em `OnCollisionEnter`,  
> `float dist = Vector3.Distance(transform.position, fireOrigin)` onde `fireOrigin`  
> é passado por `Initialize`.

---

## 8. Resumo de arquivos e prioridades

| Arquivo | Mudança | Prioridade |
|---|---|---|
| `WeaponSystem.cs` | Struct: renomear 2, adicionar 7, remover `+` | 🔴 Fase 1 |
| `WeaponLoadoutSO.cs` | `ComputeFinalStats` → fórmula percentual | 🔴 Fase 1 |
| `HullPartSO.cs` | Renomear enum + adicionar `maxBounces`, `stickDuration` | 🔴 Fase 1 |
| `BarrelPartSO.cs` | Adicionar `efficientZone`, `projectileCount` | 🟡 Fase 2 |
| `TriggerPartSO.cs` | Adicionar `chargeTimePerBullet` | 🟡 Fase 2 |
| `DetonatorPartSO.cs` | Adicionar `fuseTime`, `proximityRadius` | 🟡 Fase 2 |
| `DispersionPartSO.cs` | Adicionar `fragmentCount`, `fragmentRadius`, `flakDuration` | 🟡 Fase 2 |
| `WeaponController.cs` | Spooling, Charged, Spread, Recuo, Scatter spawn | 🟡 Fase 2 |
| `Projectile.cs` | Initialize expandido, Hull, Detonadores, Dispersão, Range Zones | 🟡 Fase 2 |
| Assets `.asset` | Remapear campos renomeados no Inspector | 🔴 Após Fase 1 |

---

## 9. Assets existentes — checklist pós-Fase 1

Após aplicar a Fase 1, os assets de ScriptableObject existentes precisam de atenção manual no Inspector do Unity:

### Campos renomeados (perdem valor ao renomear)
- `hipAccuracy` → `hipSpread` em todos os StockPartSO e outros parts que usavam este campo
- `adsAccuracy` → `adsSpread` em todos os SightPartSO e outros parts

### Enum HullType renomeado
- Assets HullPartSO existentes: verificar e reatribuir `hullType` (o enum renomeado reseta para o primeiro valor — `Impact`)

### Novos campos com valor 0 (sem quebrar, mas exigem configuração)
Todos os novos campos do `WeaponStats` aparecerão com valor `0` nos assets existentes.  
Isso é funcionalmente neutro (delta 0% = sem efeito), mas os `baseStats` dos chassis precisam receber valores iniciais para os novos campos:

| Chassis | Campos a configurar em baseStats |
|---|---|
| Rifle | hipSpread, adsSpread, recoilStrength, recoilRecovery, recoilControl, stability, adsSpeed, spreadPerShot, spreadRecovery, moveSpreadPenalty |
| Pulse | idem Rifle |
| Beam | idem Rifle (sem magazineSize, com heatCapacity) |
| Launcher | hipSpread, adsSpread, recoilStrength, recoilRecovery, stability, adsSpeed |

---

*Fim do documento de implementação.*
