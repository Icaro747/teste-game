# Guia de Peças e Personalização de Armas

> Documento de referência para o sistema de Loadout — categoria **Chassis**.  
> Cobre os quatro tipos de arma jogáveis: **Rifle**, **Pulso (Pulse)**, **Feixe (Beam)** e **Lançador (Launcher)**.

---

## Índice

1. [Como funciona a personalização](#como-funciona-a-personalização)
2. [Slots de peças e onde ficam na arma](#slots-de-peças-e-onde-ficam-na-arma)
3. [Peças Globais (aceitas por todos os chassis)](#peças-globais)
4. [Chassis: Rifle](#chassis-rifle)
5. [Chassis: Pulso (Pulse)](#chassis-pulso-pulse)
6. [Chassis: Feixe (Beam)](#chassis-feixe-beam)
7. [Chassis: Lançador (Launcher)](#chassis-lançador-launcher)

---

## Como funciona a personalização

Cada arma é montada a partir de um **chassis** (tipo base) e de **peças encaixadas em slots** específicos.  
Algumas peças são **globais** — disponíveis para todos os chassis — e outras são **exclusivas** de um ou dois tipos de arma.

Os slots existentes são:

| Slot | Posição física na arma | Quais chassis usam |
|---|---|---|
| **Coronha** | Parte traseira, apoiada no ombro | Todos |
| **Mira** | Parte superior, usada para apontar | Todos |
| **Gatilho** | Mecanismo de disparo | Todos |
| **Payload** | Tipo de munição/efeito do projétil | Todos |
| **Cano** | Parte frontal, por onde sai o projétil | Todos |
| **Carregador** | Alimentação de munição | Rifle, Pulse |
| **Dinâmica** | Comportamento do projétil em voo | Pulse |
| **Resfriamento** | Gestão de calor (substitui carregador) | Beam |
| **Propulsão** | Como o foguete se move | Launcher |
| **Casco** | Invólucro do míssil — define comportamento ao contato com superfície | Launcher |
| **Detonador** | Quando o foguete explode | Launcher |
| **Dispersão** | Padrão de explosão/fragmentação | Launcher |

---

## Slots de peças e onde ficam na arma

```
                  [MIRA]
                    ↑
[CORONHA] ←── corpo da arma ──→ [CANO]
                    ↓
               [GATILHO]
               [CARREGADOR / RESFRIAMENTO]

Internamente ao projétil:
  [PAYLOAD]  [DINÂMICA / PROPULSÃO / CASCO / DETONADOR / DISPERSÃO]
```

---

## Sistema de Atributos da Arma

Cada arma possui atributos numéricos organizados em **quatro grupos funcionais**. As peças equipadas modificam esses atributos somando deltas percentuais ao valor base do chassis.

---

### Grupo A — Desempenho de combate
*O que a arma entrega*

| Atributo | Campo | Descrição |
|---|---|---|
| Dano | `damage` | Dano base por tiro |
| Alcance | `range` | Distância máxima do projétil (unidades) |
| Cadência | `fireRate` | Tiros por segundo |
| Carregador | `magazineSize` | Balas por recarga |
| Recarga | `reloadTime` | Tempo de recarga (s) |
| Calor | `heatCapacity` | Capacidade térmica — exclusivo Beam |

---

### Grupo B — Precisão e Dispersão
*Onde a bala vai — o cone de espalhamento*

| Atributo | Campo | Descrição |
|---|---|---|
| Dispersão livre | `hipSpread` | Cone de dispersão sem mirar (mira livre / hip fire) |
| Dispersão mirando | `adsSpread` | Cone de dispersão ao usar ADS (posição de mira) |
| Penalidade em movimento | `moveSpreadPenalty` | Spread adicional ao se mover — soma ao cone base |
| Bloom por tiro | `spreadPerShot` | Aumento do cone a cada disparo em fogo sustentado |
| Recuperação de dispersão | `spreadRecovery` | Velocidade de retorno ao cone base ao parar de atirar (por segundo) |

> `hipSpread` e `adsSpread` definem o cone base em repouso. `moveSpreadPenalty` é a penalidade situacional por movimento. `spreadPerShot` é o bloom acumulado durante rajadas. São três fenômenos independentes.

---

### Grupo C — Recuo
*O kick físico da câmera e da arma a cada tiro*

| Atributo | Campo | Descrição |
|---|---|---|
| Força de recuo | `recoilStrength` | Quanto a câmera sobe/desvia por tiro |
| Controle de recuo | `recoilControl` | Quanto o jogador consegue compensar a deriva durante rajadas |
| Recuperação de recuo | `recoilRecovery` | Velocidade de retorno ao ponto original ao soltar o gatilho (por segundo) |

> Precisão e Recuo são independentes: uma arma pode ter `hipSpread` pequeno (balas agrupadas) e ao mesmo tempo `recoilStrength` alto (câmera sobe muito a cada tiro).

---

### Grupo D — Manuseio
*Como a arma se comporta nas mãos*

| Atributo | Campo | Descrição |
|---|---|---|
| Balanço | `stability` | Sway passivo ao segurar sem atirar — oscilação natural da mira |
| Velocidade de mira | `adsSpeed` | Tempo para entrar/sair do modo ADS (s) |

---

### Quais peças afetam quais grupos

| Peça | Grupos afetados |
|---|---|
| Coronha | C — força e controle de recuo / D — balanço |
| Mira | D — velocidade de mira |
| Cano | A — cadência e dano / B — spread base e bloom |
| Carregador | A — munição e recarga |
| Gatilho | A — cadência / B — bloom dentro da rajada |
| Resfriamento | A — capacidade térmica e cadência |
| Propulsão / Casco / Detonador / Dispersão | Comportamentos qualitativos — não atributos numéricos diretos |

---

## Peças Globais

Peças disponíveis para **Rifle, Pulse, Beam e Launcher** ao mesmo tempo.

---

### Slot: Coronha

A coronha fica na **parte traseira da arma**, encostada no ombro do jogador. Afeta recuo, estabilidade, cadência e precisão.

| Nome | Nome original | Modificadores |
|---|---|---|
| Coronha padrão | Standard Stock | Todos os stats em 0% (referência neutra) |
| Amortecimento | Dampening | Poder de fogo −15% / Estabilidade +20% / Redução de recuo +25% |
| Alumínio | Aluminum | Precisão em movimento +20% / Amortecimento de recuo −15% |
| Absorção de choque | Shock-Absorbing | Estabilidade +30% / Poder de parada −20% / Cadência de tiro −15% |
| Compacta | Compact | Precisão de quadril +25% / Precisão mirando −20% |

---

### Slot: Mira

A mira fica na **parte superior da arma**. Define o zoom e funcionalidades especiais ao mirar (ADS).

| Nome | Nome original | Zoom | Efeito especial |
|---|---|---|---|
| Mira de ferro | Iron Sights | Nenhum | Apenas aproxima câmera, sem óptica real |
| Mira de reconhecimento | Recon Scope | 1,5x | Zoom leve, aquisição rápida |
| Zoom óptico | Optical Zoom | 3x | Desbloqueado após Recon Scope |
| Bio-Scanner | Bio-Scanner | — (equiv. Iron Sights) | Exibe barras de vida de aliados e inimigos; tonalidade verde na tela. Custa 2.240 Blutes |
| Mira de longo alcance | Long-Range Scope | 5x | Otimizada para tiros à longa distância |
| Raio X | X-Ray | 1x | Revela o esqueleto dos inimigos através de paredes |

---

### Slot: Gatilho

O gatilho fica no **centro inferior da arma**, acionado pelo dedo. Define o modo de disparo.

| Nome | Nome original | Comportamento | Modificador de cadência |
|---|---|---|---|
| Totalmente automático | Full Auto | Fogo contínuo enquanto o gatilho estiver pressionado | Cadência padrão da arma (1×) |
| Semiautomático | Semi-Auto | Um tiro por acionamento; requer novo clique a cada disparo | Cadência padrão da arma (1×) |
| Rajada de 2 disparos | 2-Round Burst | Dispara 2 tiros em rápida sucessão por acionamento; clique único para uma rajada, mantendo pressionado as rajadas se repetem no intervalo | Velocidade dentro da rajada: 2× o padrão / Intervalo entre rajadas: 2× o padrão / Dispersão reduzida |
| Rajada de 3 disparos | 3-Round Burst | Dispara 3 tiros em rápida sucessão por acionamento; clique único para uma rajada, mantendo pressionado as rajadas se repetem no intervalo | Velocidade dentro da rajada: 3× o padrão / Intervalo entre rajadas: 3× o padrão / Dispersão reduzida |
| Aceleração rotativa | Spooling | Cadência aumenta progressivamente enquanto o gatilho estiver pressionado, do valor inicial até o limite máximo | Início: 50% da cadência padrão → Máximo: 200% da cadência padrão (2×) |

---

### Slot: Payload

O payload define **o que o projétil faz ao acertar**. É interno à munição.

| Nome | Nome original | Tipo | Destaques |
|---|---|---|---|
| Projétil sólido | Slug | Ofensivo | Maior dano imediato; sem efeito especial |
| Tesla | Tesla | Ofensivo | Projéteis saltam para inimigos próximos; 2× dano vs. equipamentos elétricos; −15% dano médio vs. Slug |
| Cura | Health | Suporte | Restaura aliados; overheal até 150 HP; autocura ~15% do valor curado |
| Pyro | Pyro | Ofensivo/DoT | 25% dano imediato + 75% ao longo do tempo; +10% dano extra a alvos em chamas; rolar reduz duração da queimadura |
| The Juice | The Juice | Suporte | Bônus temporário: +20% dano, +20% velocidade de recarga, movimento e salto melhorados |

---

## Chassis: Rifle

**Descrição:** O dano por tiro de um Rifle é o mais baixo entre todos os chassis, compensado por alta cadência de tiro.

### Estatísticas base

| Stat | Valor |
|---|---|
| Dano | 7,23 |
| Alcance | 125 |
| Cadência de tiro | 11,76 tiros/s |
| Tempo de recarga | 1,60 s |
| Tamanho do carregador | 50 |
| Precisão de quadril | 36,83% |
| Precisão mirando | 80,78% |
| Estabilidade | 42,26 |

---

### Alcance de Dano (Rifle)

O Rifle possui **alcance máximo fixo de 125 unidades**, dividido em três faixas de eficiência. Cada cano tem uma faixa onde entrega seu melhor desempenho.

| Faixa | Intervalo | Descrição |
|---|---|---|
| Curta distância | 0 – 41 u (0 a 1/3 do alcance) | Ideal para combate próximo |
| Média distância | 42 – 83 u (1/3 a 2/3 do alcance) | Ideal para combate intermediário |
| Longa distância | 84 – 125 u (2/3 ao máximo) | Ideal para combate a distância |

---

### Slot: Cano (exclusivo Rifle)

O cano fica na **ponta dianteira da arma**. Define alcance de dano eficiente, cadência, dano e dispersão dos projéteis.

| Nome | Nome original | Cadência | Faixa eficiente | Dano | Recuo | Especial |
|---|---|---|---|---|---|---|
| Assalto | Assault | 1× (padrão) | Média distância | 0% | 0% | — |
| Assalto leve | Light Assault | 1,5× | Curta distância | 0% | 0% | — |
| Sniper | Sniper | 1/3 (−3×) | Longa distância | +2× | +2,5× | — |
| Caça-cabeças | Headhunter | 1/5 (−5×) | Longa distância | +2× | +5× | Headshot = morte instantânea |
| Dispersão | Scatter | 1× (padrão) | Curta distância | +2× (dividido) | 0% | Tiro vira shotgun¹ |
| Dispersão ampla | Wide Scatter | 1× (padrão) | Curta distância | +2× (dividido) | 0% | Tiro vira shotgun¹ / cone extra-largo |
| Dispersão estreita | Narrow Scatter | 1× (padrão) | Curta distância | +2× (dividido) | 0% | Tiro vira shotgun¹ / cone estreito |
| Silenciador | Silencer | 1× (padrão) | Todos (−leve) | Leve redução uniforme | 0% | Tiros silenciados; oculto do radar |
| Gatling | Gatling | 3× | Curta distância | 0% | 0% | Dispersão de mira +3× |

> ¹ **Mecânica Shotgun (canos de Dispersão):** cada tiro é fragmentado em múltiplos projéteis. O dano total do tiro (incluindo o bônus de +2×) é dividido igualmente entre todos os projéteis. Exemplo: se o dano base é 10, com +2× fica 20 — e esses 20 de dano são distribuídos entre os N projéteis lançados.

---

### Slot: Carregador (exclusivo Rifle)

O carregador fica **abaixo e atrás do cano**. Define capacidade de munição, dano por tiro e velocidade de recarga.

| Nome | Nome original | Resumo |
|---|---|---|
| Carregador padrão | Standard Magazine | Referência; ~50 munições (varia por cano) |
| Alta capacidade | High Capacity | Mais munição; dano por tiro reduzido; recarga mais lenta |
| Carregamento unitário | Shell Loading | Alimentação individual; menos capacidade; mais dano por tiro |
| Ferrolho manual | Bolt Action | Tiro único; massivo aumento de dano; cadência muito baixa |

#### Detalhes do Carregador padrão por tipo de cano

| Canos | Tier 1 | Tier 2 | Tier 3 |
|---|---|---|---|
| Assalto / Assalto Leve / Silenciador / Gatling | 50 | 52 | 53 |
| Sniper / Headhunter | 38 | 38 | 38 |
| Dispersão / Dispersão Ampla / Dispersão Estreita | 25 | 25 | 25 |

#### Comparativos vs. Carregador Padrão

**Alta capacidade**

| Tier | Dano | Recarga | Carregador |
|---|---|---|---|
| 1 | −0,54 | +1,60 s | 50 |
| 2 | +0,44 | +1,54 s | 54 |
| 3 | −0,38 | +1,50 s | 56 |

*Capacidade da Alta capacidade por tipo de cano*

| Canos | Tier 1 |
|---|---|
| Assalto / Assalto Leve / Silenciador / Gatling | 100 |
| Sniper / Headhunter | 75 |
| Dispersão / Dispersão Ampla / Dispersão Estreita | 50 |

**Carregamento unitário**

| Tier | Dano | Cadência | Recarga | Carregador | Precisão quadril | Estabilidade |
|---|---|---|---|---|---|---|
| 1 | +2,26 | −8,63 | +1,60 s | −35 | −2,31% | −15,29% |
| 2 | +2,42 | −8,63 | +1,54 s | −35 | −2,31% | −15,29% |
| 3 | +2,52 | −8,63 | +1,50 s | −34 | −2,31% | −15,29% |

*Capacidade do Carregamento unitário por tipo de cano*

| Canos | Tier 1 |
|---|---|
| Assalto / Assalto Leve / Silenciador / Gatling | 15 |
| Sniper / Headhunter | 11 |
| Dispersão / Dispersão Ampla / Dispersão Estreita | 8 |

**Ferrolho manual**

| Tier | Dano | Cadência | Recarga | Carregador | Precisão quadril | Estabilidade |
|---|---|---|---|---|---|---|
| 1 | +6,74 | −11,30 | +0,56 s | −49 | −4,73% | −17,54% |
| 2 | +6,98 | −11,29 | +0,49 s | −49 | −4,73% | −17,54% |
| 3 | +7,15 | −11,27 | +0,44 s | −49 | −4,73% | −17,54% |

*Capacidade do Ferrolho manual por tipo de cano*

| Canos | Tier 1 |
|---|---|
| Todos os grupos | 1 |

---

## Chassis: Pulso (Pulse)

**Descrição:** Dispara projéteis esféricos (com aparência variada conforme o payload). Dano por tiro maior que o Rifle, geralmente à custa de menor cadência.

### Estatísticas base

| Stat | Valor |
|---|---|
| Dano | 8,70 |
| Alcance | 125 |
| Cadência de tiro | 8,33 tiros/s |
| Tempo de recarga | 1,60 s |
| Tamanho do carregador | 50 |
| Precisão de quadril | 68,11% |
| Precisão mirando | 93,20% |
| Estabilidade | 42,26 |

---

### Slot: Mira (exclusiva Pulse)

| Nome | Nome original | Efeito especial |
|---|---|---|
| Sistema de guiagem a laser | Laser-Guidance System | Projéteis seguem o ponto de mira do jogador ao usar ADS |

> Também disponível no Launcher.

---

### Alcance de Dano (Pulse)

Mesmo sistema do Rifle. Alcance máximo fixo de 125 u dividido em três faixas.

| Faixa | Intervalo |
|---|---|
| Curta distância | 0 – 41 u |
| Média distância | 42 – 83 u |
| Longa distância | 84 – 125 u |

---

### Slot: Cano (exclusivo Pulse)

Mesmos canos do Rifle com os mesmos modificadores.

| Nome | Nome original | Cadência | Faixa eficiente | Dano | Recuo | Especial |
|---|---|---|---|---|---|---|
| Assalto | Assault | 1× (padrão) | Média distância | 0% | 0% | — |
| Assalto leve | Light Assault | 1,5× | Curta distância | 0% | 0% | — |
| Sniper | Sniper | 1/3 (−3×) | Longa distância | +2× | +2,5× | — |
| Caça-cabeças | Headhunter | 1/5 (−5×) | Longa distância | +2× | +5× | Headshot = morte instantânea |
| Dispersão | Scatter | 1× (padrão) | Curta distância | +2× (dividido) | 0% | Tiro vira shotgun¹ |
| Dispersão ampla | Wide Scatter | 1× (padrão) | Curta distância | +2× (dividido) | 0% | Tiro vira shotgun¹ / cone extra-largo |
| Dispersão estreita | Narrow Scatter | 1× (padrão) | Curta distância | +2× (dividido) | 0% | Tiro vira shotgun¹ / cone estreito |
| Silenciador | Silencer | 1× (padrão) | Todos (−leve) | Leve redução uniforme | 0% | Tiros silenciados; oculto do radar |
| Gatling | Gatling | 3× | Curta distância | 0% | 0% | Dispersão de mira +3× |

> ¹ Mecânica Shotgun: veja nota na seção do Rifle.

---

### Slot: Gatilho (exclusivo Pulse)

| Nome | Nome original | Comportamento |
|---|---|---|
| Carregado | Charged | Mantendo o gatilho pressionado, a arma carrega as balas do carregador uma por vez. Ao soltar, todas as balas acumuladas são disparadas simultaneamente. Quanto mais tempo segurar, mais balas são carregadas e maior a descarga. |

> Também disponível no Beam.

---

### Slot: Carregador (exclusivo Pulse)

Idêntico ao do Rifle: Padrão, Alta capacidade, Carregamento unitário e Ferrolho manual (com os mesmos valores comparativos).

---

### Slot: Dinâmica (exclusivo Pulse)

A dinâmica fica **internamente no mecanismo de propulsão** do projétil esférico — define a trajetória, velocidade e comportamento em voo.

| Nome | Nome original | Velocidade | Trajetória | Ao impactar | Tamanho |
|---|---|---|---|---|---|
| Dinâmica padrão | Standard Dynamics | Acima do padrão | Linha reta | Para | Padrão |
| Saltitante | Bouncy | Padrão | Linha reta | Quica em superfícies; para em jogadores | Padrão |
| Quicante | Skipping | Padrão | Quicante na direção lançada | Quica indefinidamente em superfícies até o limite de alcance; para em jogadores | Padrão |
| Espiral | Corkscrew | Padrão | Espiral (saca-rolhas) | Para | Padrão |
| Pulso lento | Slow Pulse | Abaixo do padrão | Linha reta | Para | **10× maior** |

**Bônus de dano da Espiral:** Tier 2 +0,03% / Tier 3 +0,02%

---

## Chassis: Feixe (Beam)

**Descrição:** Causa dano contínuo com precisão pontual (100% em qualquer modo de mira). Usa um **medidor de calor** no lugar de carregadores convencionais.

### Estatísticas base

| Stat | Valor |
|---|---|
| Dano | 41,99 |
| Alcance | 125 |
| Cadência de tiro | 15,02 tiros/s |
| Tempo de recarga (ventilação) | 0,77 s |
| Capacidade térmica | 35 |
| Precisão de quadril | 100,00% |
| Precisão mirando | 100,00% |
| Estabilidade | 42,26 |

---

### Alcance de Dano (Beam)

Mesmo sistema do Rifle. Alcance máximo fixo de 125 u dividido em três faixas.

| Faixa | Intervalo |
|---|---|
| Curta distância | 0 – 41 u |
| Média distância | 42 – 83 u |
| Longa distância | 84 – 125 u |

---

### Slot: Cano (exclusivo Beam)

Mesmos modificadores do Rifle (sem canos de Dispersão/Scatter).

| Nome | Nome original | Cadência | Faixa eficiente | Dano | Recuo | Especial |
|---|---|---|---|---|---|---|
| Assalto | Assault | 1× (padrão) | Média distância | 0% | 0% | — |
| Assalto leve | Light Assault | 1,5× | Curta distância | 0% | 0% | — |
| Sniper | Sniper | 1/3 (−3×) | Longa distância | +2× | +2,5× | — |
| Caça-cabeças | Headhunter | 1/5 (−5×) | Longa distância | +2× | +5× | Headshot = morte instantânea |
| Gatling | Gatling | 3× | Curta distância | 0% | 0% | Dispersão de mira +3× |
| Silenciador | Silencer | 1× (padrão) | Todos (−leve) | Leve redução uniforme | 0% | Tiros silenciados; oculto do radar |

---

### Slot: Gatilho (exclusivo Beam)

| Nome | Nome original | Comportamento |
|---|---|---|
| Carregado | Charged | Mantendo o gatilho pressionado, a arma carrega as balas do carregador uma por vez. Ao soltar, todas as balas acumuladas são disparadas simultaneamente. Quanto mais tempo segurar, mais balas são carregadas e maior a descarga. |

---

### Slot: Resfriamento (exclusivo Beam)

O resfriamento fica **na lateral ou base da arma**, próximo ao mecanismo do feixe. Substitui o carregador com um sistema de gestão de calor com **regeneração passiva**.

**Mecânica:** ao disparar, o calor acumula consumindo a capacidade do resfriador. Se o jogador parar antes de esgotá-lo, o resfriador recupera lentamente. Se a capacidade for esgotada por completo, o resfriador superaquece e deve ser descartado e recarregado — o que leva **2× mais tempo** que uma recarga convencional.

| Nome | Nome original | Capacidade | Resfr. passivo | Ventilação ao parar | Tempo até superaquecer | Estilo |
|---|---|---|---|---|---|---|
| Resfriamento padrão | Standard Cooling | 100 | 10/s | 25/s | Médio | Equilibrado |
| Dissipador de calor | Heatsink | 160 | 6/s | 15/s | Longo | Sustenta rajadas longas |
| Resfriamento líquido | Liquid Cooling | 70 | 16/s | 40/s | Curto | Rajadas curtas + recuperação rápida |

---

## Chassis: Lançador (Launcher)

**Descrição:** Notável por foguetes e comportamentos explosivos de projétil, incluindo variantes em arco, minas adesivas e projéteis que rastejam pelo chão.

> **Característica única:** Os mísseis lançados podem ser destruídos por projéteis inimigos durante o voo.

### Estatísticas base

| Stat | Valor |
|---|---|
| Dano | 51,64 |
| Alcance | 50 |
| Cadência de tiro | 0,59 tiros/s |
| Tempo de recarga | 1,69 s |
| Tamanho do carregador | 1 |
| Precisão de quadril | 60,00% |
| Precisão mirando | 96,13% |
| Estabilidade | 29,71 |

---

### Slot: Coronha (exclusiva Launcher)

| Nome | Nome original | Modificadores |
|---|---|---|
| Porta de exaustão | Exhaust Port | Controle de recuo e coice: muito aumentado / Precisão dos projéteis: reduzida |

---

### Slot: Mira (exclusiva Launcher)

| Nome | Nome original | Efeito |
|---|---|---|
| Sistema de guiagem a laser | Laser-Guidance System | Projéteis seguem o ponto de mira ao usar ADS (também no Pulse) |
| Controle remoto | Remote Control | Ao disparar, a câmera vai para o míssil. O jogador o controla livremente até atingir o alcance máximo ou detonar |

---

### Slot: Cano (exclusivo Launcher)

O cano do Launcher define **quantos foguetes são carregados, cadência e dano por foguete**.

| Nome | Nome original | Foguetes | Cadência | Dano/foguete | Observação |
|---|---|---|---|---|---|
| Gaiola | Cage | 1 | 0,52/s | 71,47 (padrão) | Padrão; precisão 69,95% quadril / 100% ADS; alcance 50 |
| Cano triplo | Tri-Barrel | 3 | Média | −45% vs Gaiola | — |
| Toob | Toob | 1 | Reduzida | Padrão | Precisão aprimorada; equivale a Gaiola tier 2 melhorada |
| Cano quádruplo | Quad-Barrel | 4 | Média | Médio | Desbloqueado após Tri-Barrel |
| Pentacano | Pentabarrel | 5 | Alta | Médio | Desbloqueado após Quad-Barrel |
| Hexacano | Hexabarrel | 6 | Alta | 25–30% vs Gaiola | Desbloqueado após Quad-Barrel; maior recarga; menos estável |
| Pesado | Heavy | 1 | −0,30/s | Padrão | Raio de explosão e estabilidade maiores; foguetes mais lentos; −0,85 s recarga |

---

### Slot: Gatilho (exclusivo Launcher)

| Nome | Nome original | Comportamento |
|---|---|---|
| Salva | Salvo | Pressionar carrega foguetes sequencialmente (indicador visual: círculos abaixo da mira). Ao soltar, todos disparam em cone horizontal. Não altera nenhum status da arma. |

---

### Slot: Propulsão (exclusivo Launcher)

A propulsão fica **no motor do foguete** e define como ele se move após o disparo.

| Nome | Nome original | Trajetória | Velocidade | Especial |
|---|---|---|---|---|
| Foguete | Rocket | Linha reta | Padrão | Rastro de fumaça; padrão de referência |
| Trajetória lobada | Lobbed | Arco (perde altitude) | Alta | Alcance finito; atinge pés do inimigo |
| Ágil | Agile | Linha reta | Lenta | Manobrabilidade alta; +dano leve; ideal com laser/controle remoto |
| Espiral | Corkscrew | Saca-rolhas | Padrão | ~+2 dano vs Foguete; ligeiramente mais difícil de destruir; Tier 2 +0,06% / Tier 3 +0,04% |
| Turbo | Turbo | Linha reta | Muito alta (acelera) | Manobrabilidade baixa |
| Superlento | Super-Slow | Linha reta | Muito lenta | Manobrabilidade alta; resistência ao dano leve; movimento silencioso; ideal com controle remoto |
| Morteiro | Mortar | Arco (tipo lobado) | Padrão | Alta resistência ao vento; ideal para lançamentos sobre alvos |
| Rastejante | Scuttle | Rasteja pelo chão | Padrão | Não atinge inimigos acima do usuário; +dano substancial vs Foguete; detona em distância máxima, parede ou entidade |
| Super-rastejante | Super-Scuttle | Rasteja (acelera) | Maior que Scuttle | −dano vs Scuttle; +tempo de recarga vs Scuttle |

---

### Slot: Casco (exclusivo Launcher)

O casco é o **invólucro físico do míssil** — define como ele reage ao primeiro contato com uma superfície ou entidade.

| Nome | Nome original | Comportamento ao impactar |
|---|---|---|
| Impacto | Impact | Explode imediatamente ao contato com qualquer superfície ou entidade |
| Emborrachado | Rubber | Ricocheteía em superfícies; velocidade de voo média |
| Super Emborrachado | Super Rubber | Ricocheteía múltiplas vezes antes de detonar |
| Cararrapa | Burr | Gruda em superfícies e jogadores; pode ser usada como mina |

> **Sinergia — Cararrapa + Detonador de Proximidade:** o projétil fixado **não explode imediatamente** ao grudar. Permanece preso e só detona quando um inimigo se aproximar, criando um **campo minado temporário**.

---

### Slot: Detonador (exclusivo Launcher)

O detonador fica **dentro do foguete** e define o momento em que a explosão é acionada.

| Nome | Nome original | Acionamento |
|---|---|---|
| Contato | Contact | Explode ao tocar qualquer superfície ou entidade |
| Manual | Manual | Ativado pelo jogador via tecla atribuída, a qualquer momento durante o voo |
| Proximidade | Proximity | Detector de movimento: explode automaticamente quando inimigos se aproximam |
| Temporizado | Timed | Fusível de 5 segundos; explode 5 s após o disparo |

---

### Slot: Dispersão (exclusivo Launcher)

A dispersão define **o efeito gerado pela explosão do projétil** — não afeta o projétil em voo, apenas o que acontece no momento em que ele detona.

| Nome | Nome original | Efeito da explosão |
|---|---|---|
| Explosivo | Explosive | Explosão esférica padrão a partir do ponto de detonação |
| Fragmentação | Cluster | Libera 6 bombas de fragmentação que se espalham e explodem ao cair no chão |
| Flak | Flak | Cria área de pequenas explosões aleatórias por tempo curto; destrói a maioria dos foguetes inimigos que atravessam a área; útil para suporte e interdição |
| Fragmentação quádrupla | Quad Cluster | Libera 4 bombas de fragmentação de tamanho médio que se espalham e caem |
| Fragmentação extra-ampla | Extra Wide Cluster | Divide em 8 fragmentos explosivos individuais em área extra-ampla; cada um explode ao impactar |

---

## Resumo de compatibilidade por chassis

| Slot | Rifle | Pulse | Beam | Launcher |
|---|:---:|:---:|:---:|:---:|
| Coronha | ✓ | ✓ | ✓ | ✓ (+ Porta de exaustão) |
| Mira | ✓ | ✓ (+ Laser) | ✓ | ✓ (+ Laser, Controle remoto) |
| Gatilho | ✓ | ✓ (+ Carregado) | ✓ (+ Carregado) | ✓ (+ Salva) |
| Payload | ✓ | ✓ | ✓ | ✓ |
| Cano | ✓ | ✓ | ✓ | ✓ (canos próprios) |
| Carregador | ✓ | ✓ | — | — |
| Dinâmica | — | ✓ | — | — |
| Resfriamento | — | — | ✓ | — |
| Propulsão | — | — | — | ✓ |
| Casco | — | — | — | ✓ |
| Detonador | — | — | — | ✓ |
| Dispersão | — | — | — | ✓ |
