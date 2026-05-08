# Escopo do Jogo

## Conceito

Jogo de ação cooperativo **PvE** (Player vs Environment). Pode ser jogado solo ou em grupo de amigos. Não há competição entre jogadores — o objetivo é cooperação contra inimigos controlados pelo jogo.

---

## Modo de Jogo

| Aspecto          | Definição                                      |
|------------------|------------------------------------------------|
| Perspectiva      | Terceira pessoa, câmera no ombro               |
| PvE              | Jogadores vs inimigos da IA                    |
| Cooperativo      | Suporte a múltiplos jogadores                  |
| Solo             | Totalmente jogável por um único jogador        |
| Competição PvP   | Fora do escopo                                 |

---

## Arquitetura do Personagem

O personagem é construído de forma modular — cada responsabilidade é um componente separado. Nenhum componente é um monólito.

| Componente                  | Responsabilidade                                                 |
|-----------------------------|------------------------------------------------------------------|
| `CharacterMotor`            | Movimento, pulo, gravidade, slide, rotação                       |
| `PlayerCharacterInput`      | Leitura de input (teclado / gamepad / InputActionAsset) e ponte para os outros componentes |
| `ThirdPersonShoulderCamera` | Câmera no ombro com colisão, troca de lado e sensibilidade       |
| `CharacterPhysicsReaction`  | Reações físicas: impulso/knockback, ragdoll                      |
| `WeaponController`          | Arma equipada — opcional, não é dependência obrigatória          |

### Premissas da arquitetura

- **WeaponController não é obrigatório.** O personagem funciona completamente sem arma. A referência é nulável no `PlayerCharacterInput`.
- **Separação de input e lógica.** `CharacterMotor` não conhece input — recebe apenas vetores e flags.
- **Camera-relative movement.** A direção de movimento é relativa à câmera, não ao mundo.
- **FacingMode automático.** Sem arma: personagem gira para a direção do movimento. Com arma: personagem trava para a direção da câmera.

---

## Multiplayer

### Co-op Online (escopo atual)
- Cada jogador em sua própria máquina
- Input global do Unity (`Keyboard.current`, `Gamepad.current`) funciona corretamente — cada máquina tem apenas um jogador local

### Co-op Local / Split-screen (fora do escopo atual)
- Requer substituir os métodos de fallback por `PlayerInput` configurado por dispositivo
- Arquitetura já está preparada para essa extensão — os métodos de fallback estão isolados e documentados

---

## Câmera

- Terceira pessoa no ombro (`ThirdPersonShoulderCamera`)
- Sem Cinemachine — implementação própria
- Distância e offset configuráveis no Inspector
- Troca de ombro: tecla `V` (teclado) ou binding via `InputActionAsset`
- Colisão com geometria via `SphereCastNonAlloc` (zero alocações GC por frame)
- Cursor travado durante o jogo (`CursorLockMode.Locked`)

---

## Mecânicas Planejadas

### Implementadas
- Movimento com câmera relativa, sprint, pulo, gravidade
- Sistema de armas modular com 4 chassis e 7 modos de disparo
- Reações físicas: knockback (temporário) e ragdoll (permanente)
- Mira via raycast da câmera — projéteis vão para onde a câmera aponta

### Pendentes (TODOs no código)
- Encadeamento elétrico do payload Tesla (`chainRadius`)
- Buff de dano/velocidade do payload TheJuice
- Comportamento de ricochete/grudar do Launcher baseado em `HullType`
- Input de recarga manual (tecla `R`)

---

## Física do Personagem

Usa `CharacterController` como base de movimento (não `Rigidbody`). Para knockback e ragdoll, há um `Rigidbody` auxiliar que permanece **kinematic** por padrão e assume controle temporariamente via `CharacterPhysicsReaction`.

| Estado              | CharacterController | Rigidbody       |
|---------------------|---------------------|-----------------|
| Movimentação normal | Ativo               | Kinematic       |
| Knockback           | Desativado          | Não-kinematic, recebe impulso |
| Ragdoll             | Desativado          | Não-kinematic + ragdoll bodies ativos |
