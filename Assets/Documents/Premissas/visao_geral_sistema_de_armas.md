# Visão Geral — Sistema de Armas

> Documento de referência rápida: arquitetura de classes, relações entre elas,  
> fluxo de dados e setup correto no personagem.

---

## Índice

1. [Filosofia do sistema](#1-filosofia-do-sistema)
2. [Mapa de classes](#2-mapa-de-classes)
3. [WeaponStats — a moeda do sistema](#3-weaponstats--a-moeda-do-sistema)
4. [Hierarquia de ScriptableObjects](#4-hierarquia-de-scriptableobjects)
5. [Slots disponíveis por Chassis](#5-slots-disponíveis-por-chassis)
6. [O que cada peça faz](#6-o-que-cada-peça-faz)
7. [Fluxo de dados — do asset ao projétil](#7-fluxo-de-dados--do-asset-ao-projétil)
8. [Setup no personagem](#8-setup-no-personagem)
9. [API pública do WeaponController](#9-api-pública-do-weaponcontroller)
10. [Pendências de implementação](#10-pendências-de-implementação)

---

## 1. Filosofia do sistema

O sistema é inteiramente baseado em **ScriptableObjects**. Nenhum comportamento está fixo em um prefab de arma — tudo vem de dados configurados no Editor.

Três princípios guiam o design:

| Princípio | Explicação |
|---|---|
| **Dados ≠ Lógica** | ScriptableObjects guardam dados (stats, enums). A lógica vive no WeaponController e no Projectile. |
| **Dois tipos de efeito** | Stats numéricos combinam por fórmula percentual. Comportamentos qualitativos (enum) não combinam — a peça equipada simplesmente define o comportamento. |
| **Chassis define a identidade** | O tipo de chassis determina quais slots existem, qual lógica de disparo se aplica e como o projétil se comporta. |

---

## 2. Mapa de classes

```
┌─────────────────────────────────────────────────────────────────────┐
│                        DADOS (ScriptableObjects)                     │
│                                                                      │
│   WeaponPartSO  ←────────── classe base abstrata de todas as peças  │
│        │                                                             │
│        ├── StockPartSO          (Global)                             │
│        ├── SightPartSO          (Global)                             │
│        ├── TriggerPartSO        (Global)                             │
│        ├── PayloadPartSO        (Global)                             │
│        ├── MagazinePartSO       (Global)                             │
│        ├── BarrelPartSO         (Rifle / Pulse / Beam / Launcher)    │
│        ├── DynamicPartSO        (Pulse)                              │
│        ├── CoolingPartSO        (Beam)                               │
│        ├── PropulsionPartSO     (Launcher)                           │
│        ├── HullPartSO           (Launcher)                           │
│        ├── DetonatorPartSO      (Launcher)                           │
│        └── DispersionPartSO     (Launcher)                           │
│                                                                      │
│   WeaponLoadoutSO  ←── referencia todas as peças + baseStats        │
│        │                                                             │
│        └── ComputeFinalStats() → WeaponStats (struct calculado)      │
└─────────────────────────────────────────────────────────────────────┘
                                │
                    WeaponLoadoutSO (asset)
                    atribuído no Inspector
                                │
┌───────────────────────────────▼─────────────────────────────────────┐
│                       RUNTIME (MonoBehaviours)                       │
│                                                                      │
│   WeaponController  ←── lê o Loadout, executa disparo/recarga/beam  │
│        │                                                             │
│        └── Instantiate(projectilePrefab) → Projectile.Initialize()  │
│                                                                      │
│   Projectile  ←── recebe stats, peças qualitativas e fireOrigin     │
│        ├── ApplyPayload()         tipo de dano / efeito              │
│        ├── HandleLauncherCollision() → Hull behavior                 │
│        ├── SetupDetonator()       Timed / Proximity / Manual         │
│        ├── Explode() → Dispersão  Explosive / Cluster / Flak        │
│        └── ApplyRangeZoneFalloff() dano por faixa de distância       │
└─────────────────────────────────────────────────────────────────────┘
```

---

## 3. WeaponStats — a moeda do sistema

`WeaponStats` é um **struct serializado** que trafega por todo o sistema. Ele aparece em dois contextos distintos:

### Em `WeaponPartSO.statDelta`
Representa **modificadores percentuais** da peça. Valor `-0.15` = reduz o stat em 15%.

```
statDelta.damage        = -0.15  → dano -15%
statDelta.hipSpread     = -0.20  → spread livre -20% (melhor precisão)
statDelta.recoilStrength =  0.25 → recuo +25%
```

Campos que a peça não afeta ficam em `0` (sem efeito na fórmula).

### Em `WeaponLoadoutSO.baseStats`
Representa os **valores absolutos do chassis base** (dano real, alcance em unidades, etc.).

### Fórmula de combinação

```
stat_final = base × (1 + Σ delta_percentual_de_todas_as_peças_equipadas)
```

`ComputeFinalStats()` em `WeaponLoadoutSO` aplica essa fórmula a cada campo, com `Mathf.Max` garantindo que nenhum stat crítico fique negativo.

### Os 16 campos organizados em 4 grupos

| Grupo | Campos |
|---|---|
| A — Combate | `damage`, `range`, `fireRate`, `magazineSize`, `reloadTime`, `heatCapacity` |
| B — Precisão | `hipSpread`, `adsSpread`, `moveSpreadPenalty`, `spreadPerShot`, `spreadRecovery` |
| C — Recuo | `recoilStrength`, `recoilControl`, `recoilRecovery` |
| D — Manuseio | `stability`, `adsSpeed` |

---

## 4. Hierarquia de ScriptableObjects

Todos os assets de peças herdam de `WeaponPartSO`:

```
ScriptableObject
└── WeaponPartSO          (abstrata) — partName, description, statDelta
    ├── StockPartSO       — só statDelta (estabilidade, adsSpeed, etc.)
    ├── SightPartSO       — zoomMultiplier, showHealthBars, xRayVision,
    │                       laserGuidance, remoteControl
    ├── TriggerPartSO     — mode (enum), burstCount, chargeTime,
    │                       chargeTimePerBullet
    ├── PayloadPartSO     — type (enum), dotDamagePerSecond, healValue,
    │                       buffDamageBonus, chainRadius,
    │                       shieldDamageMultiplier
    ├── MagazinePartSO    — magType (enum)
    ├── BarrelPartSO      — barrelType, efficientZone (enum RangeZone),
    │                       projectileCount, explosionRadius, suppressed
    ├── DynamicPartSO     — dynamicType (enum), maxBounces, arcTrajectory
    ├── CoolingPartSO     — heatCapacityBonus, cooldownRateBonus
    ├── PropulsionPartSO  — propType (enum), projectileSpeed
    ├── HullPartSO        — hullType (enum), maxBounces, stickDuration
    ├── DetonatorPartSO   — detonatorType (enum), fuseTime, proximityRadius
    └── DispersionPartSO  — dispersionType (enum), fragmentCount,
                            fragmentRadius, flakDuration
```

`WeaponLoadoutSO` **não herda** de `WeaponPartSO` — é um asset separado que referencia as peças e possui `baseStats` (WeaponStats absoluto).

---

## 5. Slots disponíveis por Chassis

| Slot | Rifle | Pulse | Beam | Launcher |
|---|:---:|:---:|:---:|:---:|
| Stock | ✓ | ✓ | ✓ | ✓ |
| Sight | ✓ | ✓ | ✓ | ✓ |
| Trigger | ✓ | ✓ | ✓ | ✓ |
| Payload | ✓ | ✓ | ✓ | ✓ |
| Magazine | ✓ | ✓ | — | — |
| Barrel | ✓ | ✓ | ✓ | ✓ |
| Dynamic | — | ✓ | — | — |
| Cooling | — | — | ✓ | — |
| Propulsion | — | — | — | ✓ |
| Hull (Casco) | — | — | — | ✓ |
| Detonator | — | — | — | ✓ |
| Dispersion | — | — | — | ✓ |

Slots não aplicáveis ao chassis simplesmente ficam `null` no Loadout — `ComputeFinalStats()` ignora partes nulas e o `WeaponController` lê apenas os slots relevantes.

---

## 6. O que cada peça faz

### Globais (todos os chassis)

| Peça | Efeito principal |
|---|---|
| **Stock** | Modifica stats de Grupo C (recuo) e D (manuseio). Nenhum campo qualitativo. |
| **Sight** | Zoom, visão raio-X, mira laser, guiagem remota. Os booleans são lidos pelo sistema de câmera/mira do personagem (ainda não integrado). |
| **Trigger** | Define o `TriggerMode` que o `WeaponController` usa para decidir quando disparar. Modos: FullAuto, SemiAuto, Burst2, Burst3, Spooling, Charged, Salvo. |
| **Payload** | Define o tipo de dano aplicado pelo `Projectile.ApplyPayload()`. Slug = dano direto; Tesla = encadeia; Health = cura; Pyro = DoT; TheJuice = buff (TODO). |
| **Magazine** | Modifica `magazineSize` e `reloadTime` via statDelta. O `magType` enum está disponível para mecânicas futuras (ex.: ShellLoading = recarga tiro a tiro). |

### Específicos de Rifle / Pulse / Beam

| Peça | Efeito principal |
|---|---|
| **Barrel** | Define `efficientZone` (faixa de dano pleno), `projectileCount` (>1 ativa Scatter) e stats de alcance/dano. O Beam usa `explosionRadius`. |
| **Dynamic** (Pulse) | Define o padrão de movimento do pulso: bouncy, skipping, corkscrew, arcTrajectory. Lido pelo componente de movimentação do projétil (ainda não integrado). |
| **Cooling** (Beam) | `cooldownRateBonus` é lido diretamente por `WeaponController.CoolBeam()`. `heatCapacityBonus` vai para `statDelta.heatCapacity`. |

### Específicos de Launcher

| Peça | Efeito principal |
|---|---|
| **Propulsion** | `projectileSpeed` sobrescreve a velocidade padrão do projétil. `propType` define a trajetória (Lobbed = arco, Corkscrew = espiral, etc.). |
| **Hull (Casco)** | Define o comportamento ao impactar uma superfície: Impact (explode), Rubber (1 ricochete), SuperRubber (N ricochetes via `maxBounces`), Burr (gruda). |
| **Detonator** | Contact = explode no impacto (padrão). Timed = explode após `fuseTime` segundos. Proximity = explode quando tag "Enemy" entra em `proximityRadius`. Manual = aguarda chamada `TriggerManualDetonate()`. |
| **Dispersion** | Determina o que acontece ao explodir: Explosive = área direta, Cluster/QuadCluster/ExtraWideCluster = spawna fragmentos, Flak = área pulsante por `flakDuration` segundos. |

---

## 7. Fluxo de dados — do asset ao projétil

### Tempo de design (Editor)
```
1. Criar assets de peças (ex.: "Cano Sniper", "Trigger SemiAuto")
   Assets > Create > Loadout/Parts/[Tipo]

2. Criar asset WeaponLoadoutSO
   Assets > Create > Loadout/WeaponLoadout

3. No Loadout: atribuir chassis + baseStats + peças nos slots
```

### Tempo de execução (Runtime)
```
Start()
 └── _cam = Camera.main
 └── InitializeFromLoadout()
      ├── loadout.ComputeFinalStats()   → acumula % de todas as peças
      │    └── retorna WeaponStats final (struct)
      ├── _currentAmmo = _stats.magazineSize
      └── part.ApplySpecialEffect(this)  → hook para efeitos especiais

Update()
 ├── RecoverSpread()    → reduz _currentSpread por _stats.spreadRecovery/s
 └── RecoverRecoil()   → retorna câmera ao ponto original

TryFire(held, pressed)  ← chamado pelo input do personagem
 ├── [Beam]  FireBeam() ou CoolBeam()
 └── [Outros] HandleProjectileFire(mode, held, pressed)
      └── ConsumeAndFire()
           ├── _currentAmmo--
           ├── AccumulateBloom()    → _currentSpread += spreadPerShot
           ├── ApplyRecoil()        → kick na câmera
           └── SpawnProjectile()
                ├── [Scatter] loop N vezes (barrel.projectileCount)
                ├── GetFireRotation() → aplica hipSpread/adsSpread/bloom
                └── Instantiate(projectilePrefab)
                     └── proj.Initialize(stats, payload, chassis,
                              hull, detonator, dispersion,
                              efficientZone, fireOrigin)
                          ├── _rb.linearVelocity = forward * speed
                          └── SetupDetonator()

Projectile.OnCollisionEnter()
 ├── [não-Launcher] ApplyRangeZoneFalloff() → ajusta dano por distância
 │                  ApplyPayload()           → aplica efeito do payload
 └── [Launcher]     HandleLauncherCollision()
      ├── Impact    → Explode()
      ├── Rubber    → BounceOnce() → (2ª colisão) → Explode()
      ├── SuperRubber → BounceOnce() × maxBounces → Explode()
      └── Burr      → StickTo() → (detonador assume o controle)

Explode()
 ├── Explosive       → ApplyAreaDamage() com raio
 ├── Cluster/Quad/ExtraWide → SpawnFragments() → N projéteis filhos
 └── Flak            → coroutine FlakArea() → mini-explosões por duração
```

---

## 8. Setup no personagem

### Hierarquia de GameObjects recomendada

```
[Player]
├── [PlayerController]          ← lógica de movimento e input
├── [Camera]  (tag: MainCamera) ← WeaponController.ApplyRecoil() usa Camera.main
└── [WeaponHolder]
     ├── WeaponController       ← MonoBehaviour principal da arma
     ├── WeaponInputTest        ← (ou seu InputHandler de produção)
     └── [FirePoint]            ← Transform vazio, aponta para frente da arma
          └── (spawn de projéteis aqui)
```

### Campos obrigatórios no WeaponController (Inspector)

| Campo | O que atribuir |
|---|---|
| **Loadout** | Asset `WeaponLoadoutSO` com chassis + peças configuradas |
| **Fire Point** | Transform `[FirePoint]` — posição e rotação de onde saem os projéteis |
| **Projectile Prefab** | Prefab com o componente `Projectile` (e `Rigidbody`) |
| **Target Layer Mask** | Layers que o Raycast do Beam pode atingir (padrão: tudo) |

### Campos obrigatórios no Projectile (Prefab Inspector)

| Campo | O que atribuir |
|---|---|
| **Fragment Prefab** | Prefab de fragmento para dispersão Cluster/Flak (pode ser o próprio Projectile prefab) |

### Integração do input de produção

Substitua `WeaponInputTest` pelo seu `PlayerCharacterInput`:

```csharp
// Em cada frame, chame no WeaponController:
_weapon.TryFire(fireHeld: input.FireHeld, firePressed: input.FirePressed);
_weapon.SetAiming(input.IsAiming);   // muda de hipSpread para adsSpread
_weapon.SetMoving(input.IsMoving);   // aplica moveSpreadPenalty

// Ao apontar para um ponto no mundo:
_weapon.SetAimPoint(worldHitPoint);  // projéteis apontam para este ponto
_weapon.ClearAimPoint();             // projéteis seguem firePoint.forward
```

### Câmera e recuo

O `WeaponController` busca `Camera.main` automaticamente no `Start()`. O recuo aplica rotação diretamente no `Transform` da câmera via `ApplyRecoil()` e a recupera via `RecoverRecoil()` em `Update()`.

Se a câmera for controlada por um sistema externo (Cinemachine, FPS rig), **redirecione** o recuo para o rig em vez de usar `Camera.main.transform.Rotate` — sobreescreva `ApplyRecoil()` ou integre via evento.

### Configurar baseStats por chassis

Os campos novos de `WeaponStats` aparecem com valor `0` em loadouts antigos. Defina os valores base no `WeaponLoadoutSO.baseStats` de cada chassis:

| Chassis | Campos críticos para configurar |
|---|---|
| Rifle | hipSpread, adsSpread, recoilStrength, recoilRecovery, recoilControl, stability, adsSpeed, spreadPerShot, spreadRecovery, moveSpreadPenalty |
| Pulse | idem Rifle |
| Beam | idem Rifle (sem magazineSize, com heatCapacity) |
| Launcher | hipSpread, adsSpread, recoilStrength, recoilRecovery, stability, adsSpeed |

---

## 9. API pública do WeaponController

| Método / Propriedade | Descrição |
|---|---|
| `TryFire(bool held, bool pressed)` | Dispara conforme o trigger mode. Chamar todo frame. |
| `TryReload()` | Inicia recarga manualmente. Chamado automaticamente ao esvaziar o carregador. |
| `SetAimPoint(Vector3)` | Projéteis e Beam apontam para esse ponto no mundo. |
| `ClearAimPoint()` | Projéteis voltam a seguir `firePoint.forward`. |
| `SetAiming(bool)` | Informa se o jogador está em ADS. Afeta qual spread é aplicado. |
| `SetMoving(bool)` | Informa se o jogador está se movendo. Aplica `moveSpreadPenalty`. |
| `InitializeFromLoadout()` | Re-inicializa a arma com o loadout atual. Chamar ao trocar o `loadout` em runtime. |
| `Stats` → `WeaponStats` | Stats finais calculados (read-only). |
| `Loadout` → `WeaponLoadoutSO` | Loadout atual (read-only). |
| `IsReloading` → `bool` | True durante o ciclo de recarga. |
| `HeatRatio` → `float [0,1]` | Calor atual do Beam (0 = frio, 1 = superaquecido). |
| `AmmoRatio` → `float [0,1]` | Munição restante em fração. |
| `CurrentAmmo` → `int` | Munição restante absoluta. |
| `SpreadRatio` → `float` | Bloom acumulado atual em graus. |

---

## 10. Pendências de implementação

Funcionalidades definidas no design mas ainda não implementadas no código:

| Item | Onde implementar | Status |
|---|---|---|
| **Sight — booleans funcionais** | Sistema de câmera/mira do personagem | TODO |
| **Dynamic — trajetória do Pulse** | Componente de movimento no Projectile | TODO |
| **Propulsion — trajetórias** | Componente de movimento no Projectile (Lobbed = arco, Corkscrew = espiral, etc.) | TODO |
| **Tesla — chain de dano** | `Projectile.ApplyPayload()` — `OverlapSphere` em `chainRadius` | TODO |
| **TheJuice — buff em aliado** | `Projectile.ApplyPayload()` | TODO |
| **Magazine — ShellLoading** | `WeaponController.ReloadCoroutine()` — recarga tiro a tiro | TODO |
| **Detonação Manual — input** | `PlayerCharacterInput` → `weapon.ActiveProjectile?.TriggerManualDetonate()` | TODO |
| **Recuo com Cinemachine/rig** | Redirecionar `ApplyRecoil()` para o rig da câmera | TODO |
| **HullPartSO.stickDuration** | `Projectile.StickTo()` — `Invoke(DestroyProjectile, stickDuration)` se > 0 | TODO |
| **BarrelPartSO.explosionRadius** | Passar para `Projectile.Initialize()` como `explosionRadius` | TODO |

---

*Fim do documento de visão geral.*
