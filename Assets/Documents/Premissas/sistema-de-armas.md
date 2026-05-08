# Sistema de Armas

## Visão Geral

O sistema de armas é baseado em **loadouts modulares** (ScriptableObjects). Cada arma é um `WeaponLoadoutSO` que combina um chassis com até 12 slots de peças. Os stats finais são calculados somando o `baseStats` do chassis com os `statDelta` de cada peça equipada.

---

## Arquitetura

```
WeaponLoadoutSO          — dados da arma (SO, asset no projeto)
  └── WeaponStats        — struct de stats acumulados
WeaponController         — comportamento em runtime (MonoBehaviour)
Projectile               — projétil instanciado ao disparar (MonoBehaviour)
IDamageable              — interface que qualquer alvo deve implementar
```

`WeaponController` é **opcional** no personagem — `PlayerCharacterInput` aceita a referência como `[SerializeField]` nulável. Sem arma equipada, o personagem se move normalmente no modo `FollowMovement`.

---

## Chassis

| Enum           | Tipo de disparo       | Slot exclusivo              |
|----------------|-----------------------|-----------------------------|
| `Rifle`        | Projétil              | Barrel                      |
| `Pulse`        | Projétil              | Barrel, Dynamic             |
| `Beam`         | Raycast contínuo      | Barrel, Cooling             |
| `Launcher`     | Projétil explosivo    | Barrel, Propulsion, Hull, Detonator, Dispersion |

---

## Slots de Peças

### Globais (todos os chassis)

| Slot        | SO              | Função principal                          |
|-------------|-----------------|-------------------------------------------|
| Stock       | `StockPartSO`   | Modificadores de estabilidade e recarga   |
| Sight       | `SightPartSO`   | Modificadores de precisão ADS             |
| Trigger     | `TriggerPartSO` | Modo de disparo + tempo de carga          |
| Payload     | `PayloadPartSO` | Tipo de dano do projétil                  |
| Magazine    | `MagazinePartSO`| Tamanho do carregador e recarga           |

### Específicos por chassis

| Slot        | SO                  | Chassis       |
|-------------|---------------------|---------------|
| Barrel      | `BarrelPartSO`      | Rifle, Pulse, Beam, Launcher |
| Dynamic     | `DynamicPartSO`     | Pulse         |
| Cooling     | `CoolingPartSO`     | Beam          |
| Propulsion  | `PropulsionPartSO`  | Launcher      |
| Hull        | `HullPartSO`        | Launcher      |
| Detonator   | `DetonatorPartSO`   | Launcher      |
| Dispersion  | `DispersionPartSO`  | Launcher      |

---

## Modos de Disparo (`TriggerMode`)

| Modo        | Comportamento                                                              |
|-------------|----------------------------------------------------------------------------|
| `FullAuto`  | Dispara enquanto o botão está pressionado                                  |
| `SemiAuto`  | Um tiro por pressão                                                        |
| `Burst2`    | Rajada de 2 tiros por pressão                                              |
| `Burst3`    | Rajada de 3 tiros por pressão                                              |
| `Spooling`  | Cadência aumenta de 1× até 3× enquanto mantém pressionado; desacelera ao soltar |
| `Charged`   | Acumula carga enquanto mantém; dispara ao soltar com multiplicador de dano (1× a 2×) |
| `Salvo`     | Acumula enquanto mantém; despeja todo o carregador ao soltar com spread progressivo |

---

## Tipos de Payload (`PayloadType`)

| Tipo        | Efeito                                                               |
|-------------|----------------------------------------------------------------------|
| `Slug`      | Dano direto (padrão sem payload equipado)                            |
| `Tesla`     | 85% do dano direto + TODO: encadeamento para inimigos próximos       |
| `Health`    | Dano negativo — cura o alvo (útil para aliados)                      |
| `Pyro`      | 25% de dano direto + queimadura por `dotDamagePerSecond` durante 3 s |
| `TheJuice`  | TODO: aplica buff de dano/velocidade em aliados                      |

---

## WeaponStats

```csharp
struct WeaponStats
{
    float damage;        // Dano base por tiro
    float range;         // Alcance máximo (m)
    float fireRate;      // Tiros por segundo
    float reloadTime;    // Duração da recarga (s)
    int   magazineSize;  // Projéteis por carregador
    float hipAccuracy;   // Precisão quadril (0–1)
    float adsAccuracy;   // Precisão ADS (0–1)
    float stability;     // Controle de recuo
    float heatCapacity;  // Capacidade de calor (Beam)
}
```

Stats finais = `baseStats` do chassis + soma de todos os `statDelta` das peças equipadas.

---

## Ciclo de Disparo

1. `PlayerCharacterInput.Update()` chama `weaponController.TryFire(held, pressed)`
2. `WeaponController` verifica: recarregando? → retorna; Beam? → `FireBeam()`/`CoolBeam()`
3. Para projéteis: delega para `HandleProjectileFire()` conforme o `TriggerMode`
4. `ConsumeAndFire()` decrementa `_currentAmmo`, chama `SpawnProjectile()`, inicia recarga se vazio
5. `SpawnProjectile()` instancia o prefab de projétil, orienta via `_aimPoint` (câmera) ou `firePoint.rotation`
6. `Projectile.Initialize()` define velocidade e agenda auto-destruição em 8 s

---

## Sistema de Mira (Aim Point)

O `WeaponController` aceita um ponto de mira em coordenadas de mundo via `SetAimPoint(Vector3)`.

- **Quem calcula:** `PlayerCharacterInput.UpdateWeaponAim()` — ray da câmera para o mundo (distância máxima = `Mathf.Max(10f, stats.range)`)
- **Como é usado:** `SpawnProjectile` orienta o projétil via `Quaternion.LookRotation(aimPoint - firePoint.position)` — projétil vai para onde a câmera aponta, não para onde o cano físico está apontando
- **Beam:** `FireBeam()` usa a mesma direção para o raycast de dano contínuo

---

## Recarga

- Automática quando `_currentAmmo <= 0` após um disparo
- Manual via `TryReload()` (a conectar ao input)
- Coroutine com `WaitForSeconds(_stats.reloadTime)`
- Beam não possui recarga (usa sistema de calor)

---

## Peças com Efeitos Especiais

`WeaponPartSO.ApplySpecialEffect(WeaponController weapon)` é chamado uma vez em `InitializeFromLoadout()`. Permite que peças modifiquem o controller diretamente além dos stats numéricos (ex.: mudar comportamento, adicionar callbacks).

---

## Criando uma Nova Arma no Editor

1. `Assets > Create > Loadout > WeaponLoadout` — cria o `WeaponLoadoutSO`
2. Defina o `chassis` e os `baseStats`
3. Crie peças via `Assets > Create > Loadout > Parts > [Tipo]`
4. Arraste as peças para os slots correspondentes no loadout
5. Arraste o loadout para o campo `Loadout` do `WeaponController` no prefab do personagem
6. Configure o `firePoint` (Transform filho do modelo 3D da arma — posição do cano)
7. Configure o `projectilePrefab` com um `Projectile` + `Rigidbody`
