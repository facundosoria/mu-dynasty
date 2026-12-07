# 05 — Mediciones offline del daño PVE

> Cierra el **WP5** de `PLAN.md`. Generado por
> `OpenMU/tests/MUnique.OpenMU.Tests/Balance/PveBalanceHarness.cs`. **No editar a mano: regenerar** con
> `dotnet test OpenMU/tests/MUnique.OpenMU.Tests --filter FullyQualifiedName~PveBalanceHarness`.

## Qué mide y qué no

Cada número sale de `AttackableExtensions.CalculateDamageAsync` — el mismo pipeline que corre el
servidor — contra un monstruo real construido desde la configuración real. No hay una segunda
implementación de la fórmula acá que se pueda desincronizar.

- **Mide** daño por golpe, daño por uso de la skill, porcentaje de acierto y usos necesarios para matar.
- **No mide tiempo de muerte**: el ritmo de ataque lo marca la animación del cliente, no el servidor.
  Eso es el WP6, con el cliente real. Una skill que pega la mitad pero al doble de velocidad empata,
  y acá se lee como la mitad.
- **No mide el valor del área**: contra un solo monstruo, una skill de área rinde por un objetivo. En
  farmeo real rinde por todos los que alcanza, que es justo para lo que existe.
- **Fuera de alcance** (según `00-reglas.md`): armadura, alas, pets, excellent, ancient y el árbol de
  maestro. Las skills de maestro quedan excluidas del barrido por eso mismo.

Condiciones: nivel 400, 15 resets, presupuesto de 6,840 puntos igual para
todas las clases, arma T5 común. Monstruo de referencia: **Iron Wheel** (17,000 de vida,
215 de defensa). 20,000 ataques por combinación — el daño, el crítico y el acierto son aleatorios y no se
pueden sembrar, así que se promedian.

> ⚠️ **Los arquetipos son provisionales.** `01-builds.md` y `02-matriz-skills.md` se perdieron antes de
> commitearse, así que el reparto de puntos y la elección de skill principal de cada clase todavía no son
> decisiones tomadas. Cada arquetipo de acá se apoya en una ruta de escalado que sí existe en los
> `Class*.cs`, pero cuáles son oficialmente viables es el WP1. Se editan en `BalanceBuilds.cs`.

## Roster medido

| Clase | Arquetipo | Arma | Fue | Agi | Vit | Ene | Com |
|---|---|---|---|---|---|---|---|
| Blade Master | fuerza | Dark Breaker | 5,740 | 400 | 700 | 0 | — |
| Blade Master | energia | Dark Breaker | 3,524 | 400 | 700 | 2,216 | — |
| Blade Master | fuerza-agi | Dark Breaker | 3,524 | 2,616 | 700 | 0 | — |
| Grand Master | energia | Platina Staff | 200 | 400 | 700 | 5,540 | — |
| Grand Master | energia-agi | Platina Staff | 200 | 3,170 | 700 | 2,770 | — |
| High Elf | arqueria | Albatross Bow + Arrows | 1,862 | 4,278 | 700 | 0 | — |
| High Elf | arqueria-agi | Albatross Bow + Arrows | 200 | 5,940 | 700 | 0 | — |
| Duel Master | fuerza | Rune Blade | 5,740 | 400 | 700 | 0 | — |
| Duel Master | energia | Rune Blade | 200 | 400 | 700 | 5,540 | — |
| Duel Master | hibrida | Rune Blade | 2,970 | 400 | 700 | 2,770 | — |
| Duel Master | fuerza-agi | Rune Blade | 3,524 | 2,616 | 700 | 0 | — |
| Duel Master | energia-agi | Rune Blade | 200 | 2,616 | 700 | 3,324 | — |
| Lord Emperor | fuerza | Shining Scepter | 4,078 | 400 | 700 | 0 | 1,662 |
| Lord Emperor | comando | Shining Scepter | 2,416 | 400 | 700 | 0 | 3,324 |
| Lord Emperor | fuerza-agi | Shining Scepter | 3,524 | 2,616 | 700 | 0 | — |
| Dimension Master | energia | Storm Blitz Stick | 200 | 400 | 700 | 5,540 | — |
| Fist Master | fuerza | Piercing Blade Glove | 5,740 | 400 | 700 | 0 | — |
| Fist Master | vitalidad | Piercing Blade Glove | 200 | 400 | 6,240 | 0 | — |
| Fist Master | energia | Piercing Blade Glove | 3,524 | 400 | 700 | 2,216 | — |
| Fist Master | fuerza-agi | Piercing Blade Glove | 2,416 | 3,724 | 700 | 0 | — |

Piso fijo antes del reparto: 700 de Vitalidad y 400 de Agilidad para sobrevivir, más
200 de Fuerza, que no es una decisión de diseño sino el requisito de las armas T5.

## Comparación entre clases — mejor skill de cada arquetipo

### Arma +6

| Clase | Arquetipo | Skill | Impactos | Acierto | Daño/golpe | Daño/uso | Usos para matar | Δ mediana |
|---|---|---|---|---|---|---|---|---|
| Fist Master | vitalidad | Killing Blow | 4 | 91.8 % | 3,623 | 13,305 | 1.3 | +380.5 % |
| Fist Master | energia | Dragon Roar | 4 | 93.4 % | 1,973 | 7,375 | 2.3 | +166.3 % |
| Fist Master | fuerza | Phoenix Shot | 4 | 94.4 % | 1,440 | 5,437 | 3.1 | +96.3 % |
| Blade Master | energia | Strike of Destruction | 1 | 95.9 % | 4,342 | 4,163 | 4.1 | +50.3 % |
| Lord Emperor | fuerza | Earthshake | 1 | 96.2 % | 3,816 | 3,671 | 4.6 | +32.6 % |
| Lord Emperor | comando | Earthshake | 1 | 96.1 % | 3,529 | 3,389 | 5.0 | +22.4 % |
| High Elf | arqueria-agi | Starfall | 1 | 98.6 % | 3,238 | 3,192 | 5.3 | +15.3 % |
| Duel Master | fuerza | Flame Strike | 1 | 96.1 % | 3,205 | 3,082 | 5.5 | +11.3 % |
| Blade Master | fuerza | Strike of Destruction | 1 | 96.2 % | 3,183 | 3,062 | 5.6 | +10.6 % |
| High Elf | arqueria | Starfall | 1 | 98.1 % | 2,847 | 2,794 | 6.1 | +0.9 % |
| Fist Master | fuerza-agi | Dark Side | 1 | 97.7 % | 2,810 | 2,744 | 6.2 | -0.9 % |
| Duel Master | energia | Doppelganger Self Explosion | 1 | 94.8 % | 2,765 | 2,620 | 6.5 | -5.4 % |
| Lord Emperor | fuerza-agi | Earthshake | 1 | 98.5 % | 2,654 | 2,614 | 6.5 | -5.6 % |
| Duel Master | hibrida | Flame Strike | 1 | 95.4 % | 2,510 | 2,395 | 7.1 | -13.5 % |
| Duel Master | fuerza-agi | Flame Strike | 1 | 97.6 % | 2,097 | 2,047 | 8.3 | -26.1 % |
| Blade Master | fuerza-agi | Strike of Destruction | 1 | 97.7 % | 2,068 | 2,021 | 8.4 | -27.0 % |
| Duel Master | energia-agi | Doppelganger Self Explosion | 1 | 97.7 % | 1,683 | 1,645 | 10.3 | -40.6 % |
| Grand Master | energia | Hellfire | 1 | 94.7 % | 1,353 | 1,281 | 13.3 | -53.7 % |
| Dimension Master | energia | Lightning Shock | 1 | 94.5 % | 1,307 | 1,235 | 13.8 | -55.4 % |
| Grand Master | energia-agi | Hellfire | 1 | 98.0 % | 673 | 659 | 25.8 | -76.2 % |

Mediana: 2,769 de daño por uso. Dispersión: 1,919.3 %.

### Arma +9

| Clase | Arquetipo | Skill | Impactos | Acierto | Daño/golpe | Daño/uso | Usos para matar | Δ mediana |
|---|---|---|---|---|---|---|---|---|
| Fist Master | vitalidad | Killing Blow | 4 | 91.6 % | 3,856 | 14,121 | 1.2 | +383.3 % |
| Fist Master | energia | Dragon Roar | 4 | 93.4 % | 2,079 | 7,770 | 2.2 | +165.9 % |
| Fist Master | fuerza | Chain Drive | 4 | 94.5 % | 1,509 | 5,701 | 3.0 | +95.1 % |
| Blade Master | energia | Strike of Destruction | 1 | 96.0 % | 4,555 | 4,372 | 3.9 | +49.6 % |
| Lord Emperor | fuerza | Earthshake | 1 | 96.4 % | 3,967 | 3,823 | 4.4 | +30.9 % |
| Lord Emperor | comando | Earthshake | 1 | 95.9 % | 3,674 | 3,525 | 4.8 | +20.6 % |
| High Elf | arqueria-agi | Starfall | 1 | 98.6 % | 3,373 | 3,325 | 5.1 | +13.8 % |
| Duel Master | fuerza | Flame Strike | 1 | 96.4 % | 3,340 | 3,221 | 5.3 | +10.2 % |
| Blade Master | fuerza | Strike of Destruction | 1 | 96.3 % | 3,312 | 3,190 | 5.3 | +9.2 % |
| Fist Master | fuerza-agi | Dark Side | 1 | 97.5 % | 2,998 | 2,923 | 5.8 | 0.0 % |
| High Elf | arqueria | Starfall | 1 | 98.4 % | 2,970 | 2,921 | 5.8 | 0.0 % |
| Duel Master | energia | Doppelganger Self Explosion | 1 | 94.7 % | 2,914 | 2,758 | 6.2 | -5.6 % |
| Lord Emperor | fuerza-agi | Earthshake | 1 | 98.4 % | 2,770 | 2,725 | 6.2 | -6.7 % |
| Duel Master | hibrida | Flame Strike | 1 | 95.6 % | 2,625 | 2,510 | 6.8 | -14.1 % |
| Duel Master | fuerza-agi | Flame Strike | 1 | 97.8 % | 2,199 | 2,150 | 7.9 | -26.4 % |
| Blade Master | fuerza-agi | Strike of Destruction | 1 | 97.9 % | 2,166 | 2,120 | 8.0 | -27.5 % |
| Duel Master | energia-agi | Doppelganger Self Explosion | 1 | 97.5 % | 1,788 | 1,743 | 9.8 | -40.3 % |
| Grand Master | energia | Hellfire | 1 | 94.4 % | 1,422 | 1,343 | 12.7 | -54.0 % |
| Dimension Master | energia | Lightning Shock | 1 | 94.1 % | 1,376 | 1,295 | 13.1 | -55.7 % |
| Grand Master | energia-agi | Hellfire | 1 | 97.8 % | 716 | 700 | 24.3 | -76.0 % |

Mediana: 2,922 de daño por uso. Dispersión: 1,917.6 %.

### Arma +11

| Clase | Arquetipo | Skill | Impactos | Acierto | Daño/golpe | Daño/uso | Usos para matar | Δ mediana |
|---|---|---|---|---|---|---|---|---|
| Fist Master | vitalidad | Killing Blow | 4 | 91.8 % | 4,106 | 15,081 | 1.1 | +388.1 % |
| Fist Master | energia | Dragon Roar | 4 | 93.7 % | 2,201 | 8,251 | 2.1 | +167.0 % |
| Fist Master | fuerza | Killing Blow | 4 | 94.4 % | 1,580 | 5,966 | 2.8 | +93.1 % |
| Blade Master | energia | Strike of Destruction | 1 | 95.7 % | 4,779 | 4,575 | 3.7 | +48.1 % |
| Lord Emperor | fuerza | Earthshake | 1 | 95.8 % | 4,134 | 3,961 | 4.3 | +28.2 % |
| Lord Emperor | comando | Earthshake | 1 | 96.1 % | 3,828 | 3,678 | 4.6 | +19.0 % |
| High Elf | arqueria-agi | Starfall | 1 | 98.6 % | 3,520 | 3,471 | 4.9 | +12.3 % |
| Duel Master | fuerza | Flame Strike | 1 | 96.4 % | 3,482 | 3,357 | 5.1 | +8.7 % |
| Blade Master | fuerza | Strike of Destruction | 1 | 96.1 % | 3,463 | 3,327 | 5.1 | +7.7 % |
| Fist Master | fuerza-agi | Dark Side | 1 | 97.7 % | 3,205 | 3,132 | 5.4 | +1.4 % |
| High Elf | arqueria | Starfall | 1 | 98.3 % | 3,102 | 3,048 | 5.6 | -1.4 % |
| Duel Master | energia | Doppelganger Self Explosion | 1 | 94.4 % | 3,085 | 2,912 | 5.8 | -5.8 % |
| Lord Emperor | fuerza-agi | Earthshake | 1 | 98.4 % | 2,895 | 2,848 | 6.0 | -7.8 % |
| Duel Master | hibrida | Flame Strike | 1 | 95.7 % | 2,744 | 2,626 | 6.5 | -15.0 % |
| Duel Master | fuerza-agi | Flame Strike | 1 | 97.8 % | 2,304 | 2,252 | 7.5 | -27.1 % |
| Blade Master | fuerza-agi | Strike of Destruction | 1 | 97.8 % | 2,275 | 2,225 | 7.6 | -28.0 % |
| Duel Master | energia-agi | Doppelganger Self Explosion | 1 | 97.6 % | 1,890 | 1,844 | 9.2 | -40.3 % |
| Grand Master | energia | Hellfire | 1 | 94.2 % | 1,504 | 1,417 | 12.0 | -54.1 % |
| Dimension Master | energia | Lightning Shock | 1 | 94.2 % | 1,457 | 1,372 | 12.4 | -55.6 % |
| Grand Master | energia-agi | Hellfire | 1 | 97.9 % | 760 | 744 | 22.8 | -75.9 % |

Mediana: 3,090 de daño por uso. Dispersión: 1,926.6 %.

### Arma +13

| Clase | Arquetipo | Skill | Impactos | Acierto | Daño/golpe | Daño/uso | Usos para matar | Δ mediana |
|---|---|---|---|---|---|---|---|---|
| Fist Master | vitalidad | Phoenix Shot | 4 | 91.5 % | 4,479 | 16,395 | 1.0 | +392.2 % |
| Fist Master | energia | Dragon Roar | 4 | 93.8 % | 2,377 | 8,915 | 1.9 | +167.6 % |
| Fist Master | fuerza | Phoenix Shot | 4 | 94.5 % | 1,685 | 6,367 | 2.7 | +91.1 % |
| Blade Master | energia | Strike of Destruction | 1 | 95.5 % | 5,109 | 4,876 | 3.5 | +46.4 % |
| Lord Emperor | fuerza | Earthshake | 1 | 96.2 % | 4,380 | 4,212 | 4.0 | +26.4 % |
| Lord Emperor | comando | Earthshake | 1 | 96.1 % | 4,062 | 3,905 | 4.4 | +17.2 % |
| High Elf | arqueria-agi | Starfall | 1 | 98.8 % | 3,727 | 3,681 | 4.6 | +10.5 % |
| Duel Master | fuerza | Flame Strike | 1 | 96.4 % | 3,699 | 3,565 | 4.8 | +7.0 % |
| Blade Master | fuerza | Strike of Destruction | 1 | 96.2 % | 3,673 | 3,534 | 4.8 | +6.1 % |
| Fist Master | fuerza-agi | Dark Side | 1 | 97.3 % | 3,506 | 3,412 | 5.0 | +2.4 % |
| High Elf | arqueria | Starfall | 1 | 98.4 % | 3,302 | 3,250 | 5.2 | -2.4 % |
| Duel Master | energia | Doppelganger Self Explosion | 1 | 94.2 % | 3,331 | 3,136 | 5.4 | -5.9 % |
| Lord Emperor | fuerza-agi | Earthshake | 1 | 98.4 % | 3,085 | 3,035 | 5.6 | -8.9 % |
| Duel Master | hibrida | Flame Strike | 1 | 95.7 % | 2,923 | 2,797 | 6.1 | -16.0 % |
| Duel Master | fuerza-agi | Flame Strike | 1 | 97.8 % | 2,467 | 2,413 | 7.0 | -27.6 % |
| Blade Master | fuerza-agi | Strike of Destruction | 1 | 97.9 % | 2,431 | 2,379 | 7.1 | -28.6 % |
| Duel Master | energia-agi | Doppelganger Self Explosion | 1 | 97.4 % | 2,053 | 2,001 | 8.5 | -39.9 % |
| Grand Master | energia | Hellfire | 1 | 94.3 % | 1,624 | 1,531 | 11.1 | -54.0 % |
| Dimension Master | energia | Lightning Shock | 1 | 94.4 % | 1,570 | 1,482 | 11.5 | -55.5 % |
| Grand Master | energia-agi | Hellfire | 1 | 97.7 % | 830 | 811 | 21.0 | -75.6 % |

Mediana: 3,331 de daño por uso. Dispersión: 1,920.9 %.

## Velocidad de ataque

El servidor **no marca el ritmo**: lo marca la animación del cliente. Lo único que impone el
servidor es un intervalo mínimo de `max(60; 450 − velocidad × 1.2)` ms
([SpeedHackDetectConfiguration.cs](../../OpenMU/src/GameLogic/PlugIns/SpeedHackDetectConfiguration.cs)),
o sea un **techo**, no el ritmo real. La columna de golpes por segundo de acá es ese techo:
sirve para ver quién está limitado por el servidor y quién por su animación, no para predecir el
tiempo de muerte. Eso es el WP6.

| Clase | Arquetipo | Vel. ataque | Vel. magia | Techo golpes/s | Tasa de ataque |
|---|---|---|---|---|---|
| Blade Master | fuerza | 68 | 61 | 2.7 | 4,072 |
| Blade Master | energia | 68 | 61 | 2.7 | 3,518 |
| Blade Master | fuerza-agi | 200 | 172 | 4.8 | 6,842 |
| Grand Master | energia | 51 | 72 | 2.7 | 2,682 |
| Grand Master | energia-agi | 189 | 200 | 4.8 | 6,836 |
| High Elf | arqueria | 131 | 131 | 3.4 | 8,926 |
| High Elf | arqueria-agi | 164 | 164 | 4.0 | 11,003 |
| Duel Master | fuerza | 63 | 56 | 2.7 | 4,080 |
| Duel Master | energia | 63 | 56 | 2.7 | 2,696 |
| Duel Master | hibrida | 63 | 56 | 2.7 | 3,388 |
| Duel Master | fuerza-agi | 200 | 167 | 4.8 | 6,850 |
| Duel Master | energia-agi | 200 | 167 | 4.8 | 6,020 |
| Lord Emperor | fuerza | 82 | 82 | 2.8 | 3,903 |
| Lord Emperor | comando | 82 | 82 | 2.8 | 3,792 |
| Lord Emperor | fuerza-agi | 200 | 200 | 4.8 | 9,184 |
| Dimension Master | energia | 51 | 51 | 2.6 | 2,687 |
| Fist Master | fuerza | 82 | 82 | 2.8 | 2,696 |
| Fist Master | vitalidad | 82 | 82 | 2.8 | 1,772 |
| Fist Master | energia | 82 | 82 | 2.8 | 2,326 |
| Fist Master | fuerza-agi | 200 | 200 | 4.8 | 6,297 |

## Detalle — toda skill de toda build

`Alcance` es la distancia máxima en casillas y `Golpes` cuántos impactos declara la skill por uso.
Una skill de área pega a varios objetivos a la vez: contra un solo monstruo su daño se lee bajo,
contra un grupo es lo contrario.

| Clase | Arquetipo | Skill | Tipo | Alcance | Área | Impactos | +Ref | Acierto | Daño/golpe | Daño/uso | Usos para matar |
|---|---|---|---|---|---|---|---|---|---|---|---|
| Blade Master | energia | Falling Slash | Physical | 3 | no | 1 | +6 | 95.7 % | 3,648 | 3,492 | 4.9 |
| Blade Master | energia | Falling Slash | Physical | 3 | no | 1 | +9 | 95.7 % | 3,835 | 3,670 | 4.6 |
| Blade Master | energia | Falling Slash | Physical | 3 | no | 1 | +11 | 95.7 % | 4,039 | 3,867 | 4.4 |
| Blade Master | energia | Falling Slash | Physical | 3 | no | 1 | +13 | 95.8 % | 4,337 | 4,156 | 4.1 |
| Blade Master | energia | Lunge | Physical | 2 | no | 1 | +6 | 95.7 % | 3,650 | 3,494 | 4.9 |
| Blade Master | energia | Lunge | Physical | 2 | no | 1 | +9 | 96.0 % | 3,837 | 3,681 | 4.6 |
| Blade Master | energia | Lunge | Physical | 2 | no | 1 | +11 | 96.0 % | 4,038 | 3,876 | 4.4 |
| Blade Master | energia | Lunge | Physical | 2 | no | 1 | +13 | 95.5 % | 4,345 | 4,148 | 4.1 |
| Blade Master | energia | Uppercut | Physical | 2 | no | 1 | +6 | 95.6 % | 3,646 | 3,486 | 4.9 |
| Blade Master | energia | Uppercut | Physical | 2 | no | 1 | +9 | 95.9 % | 3,837 | 3,680 | 4.6 |
| Blade Master | energia | Uppercut | Physical | 2 | no | 1 | +11 | 95.5 % | 4,031 | 3,851 | 4.4 |
| Blade Master | energia | Uppercut | Physical | 2 | no | 1 | +13 | 95.9 % | 4,339 | 4,159 | 4.1 |
| Blade Master | energia | Cyclone | Physical | 2 | no | 1 | +6 | 95.8 % | 3,648 | 3,494 | 4.9 |
| Blade Master | energia | Cyclone | Physical | 2 | no | 1 | +9 | 95.8 % | 3,838 | 3,678 | 4.6 |
| Blade Master | energia | Cyclone | Physical | 2 | no | 1 | +11 | 95.8 % | 4,035 | 3,866 | 4.4 |
| Blade Master | energia | Cyclone | Physical | 2 | no | 1 | +13 | 95.7 % | 4,344 | 4,159 | 4.1 |
| Blade Master | energia | Slash | Physical | 2 | no | 1 | +6 | 95.9 % | 3,651 | 3,501 | 4.9 |
| Blade Master | energia | Slash | Physical | 2 | no | 1 | +9 | 95.6 % | 3,834 | 3,667 | 4.6 |
| Blade Master | energia | Slash | Physical | 2 | no | 1 | +11 | 95.7 % | 4,039 | 3,867 | 4.4 |
| Blade Master | energia | Slash | Physical | 2 | no | 1 | +13 | 95.5 % | 4,341 | 4,144 | 4.1 |
| Blade Master | energia | Twisting Slash | Physical | 2 | sí | 1 | +6 | 95.8 % | 3,649 | 3,496 | 4.9 |
| Blade Master | energia | Twisting Slash | Physical | 2 | sí | 1 | +9 | 95.7 % | 3,833 | 3,669 | 4.6 |
| Blade Master | energia | Twisting Slash | Physical | 2 | sí | 1 | +11 | 95.8 % | 4,039 | 3,869 | 4.4 |
| Blade Master | energia | Twisting Slash | Physical | 2 | sí | 1 | +13 | 95.7 % | 4,341 | 4,156 | 4.1 |
| Blade Master | energia | Rageful Blow | Physical | 3 | sí | 1 | +6 | 95.9 % | 4,029 | 3,864 | 4.4 |
| Blade Master | energia | Rageful Blow | Physical | 3 | sí | 1 | +9 | 95.7 % | 4,226 | 4,043 | 4.2 |
| Blade Master | energia | Rageful Blow | Physical | 3 | sí | 1 | +11 | 95.9 % | 4,446 | 4,264 | 4.0 |
| Blade Master | energia | Rageful Blow | Physical | 3 | sí | 1 | +13 | 95.7 % | 4,762 | 4,556 | 3.7 |
| Blade Master | energia | Death Stab | Physical | 2 | no | 1 | +6 | 95.6 % | 4,083 | 3,904 | 4.4 |
| Blade Master | energia | Death Stab | Physical | 2 | no | 1 | +9 | 95.6 % | 4,294 | 4,106 | 4.1 |
| Blade Master | energia | Death Stab | Physical | 2 | no | 1 | +11 | 95.7 % | 4,505 | 4,312 | 3.9 |
| Blade Master | energia | Death Stab | Physical | 2 | no | 1 | +13 | 95.8 % | 4,831 | 4,625 | 3.7 |
| Blade Master | energia | Crescent Moon Slash | Physical | 4 | no | 1 | +6 | 95.8 % | 4,220 | 4,041 | 4.2 |
| Blade Master | energia | Crescent Moon Slash | Physical | 4 | no | 1 | +9 | 95.6 % | 4,423 | 4,230 | 4.0 |
| Blade Master | energia | Crescent Moon Slash | Physical | 4 | no | 1 | +11 | 95.9 % | 4,648 | 4,456 | 3.8 |
| Blade Master | energia | Crescent Moon Slash | Physical | 4 | no | 1 | +13 | 95.8 % | 4,971 | 4,763 | 3.6 |
| Blade Master | energia | Impale | Physical | 3 | no | 1 | +6 | 95.6 % | 3,743 | 3,580 | 4.7 |
| Blade Master | energia | Impale | Physical | 3 | no | 1 | +9 | 95.4 % | 3,928 | 3,747 | 4.5 |
| Blade Master | energia | Impale | Physical | 3 | no | 1 | +11 | 95.8 % | 4,130 | 3,957 | 4.3 |
| Blade Master | energia | Impale | Physical | 3 | no | 1 | +13 | 95.6 % | 4,446 | 4,249 | 4.0 |
| Blade Master | energia | Fire Breath | Physical | 3 | no | 1 | +6 | 95.6 % | 3,835 | 3,664 | 4.6 |
| Blade Master | energia | Fire Breath | Physical | 3 | no | 1 | +9 | 95.7 % | 4,033 | 3,860 | 4.4 |
| Blade Master | energia | Fire Breath | Physical | 3 | no | 1 | +11 | 95.7 % | 4,242 | 4,061 | 4.2 |
| Blade Master | energia | Fire Breath | Physical | 3 | no | 1 | +13 | 95.6 % | 4,554 | 4,354 | 3.9 |
| Blade Master | energia | Strike of Destruction | Physical | 5 | sí | 1 | +6 | 95.9 % | 4,342 | 4,163 | 4.1 |
| Blade Master | energia | Strike of Destruction | Physical | 5 | sí | 1 | +9 | 96.0 % | 4,555 | 4,372 | 3.9 |
| Blade Master | energia | Strike of Destruction | Physical | 5 | sí | 1 | +11 | 95.7 % | 4,779 | 4,575 | 3.7 |
| Blade Master | energia | Strike of Destruction | Physical | 5 | sí | 1 | +13 | 95.5 % | 5,109 | 4,876 | 3.5 |
| Blade Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +6 | 96.2 % | 2,846 | 2,738 | 6.2 |
| Blade Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +9 | 96.6 % | 2,972 | 2,870 | 5.9 |
| Blade Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +11 | 96.2 % | 3,111 | 2,993 | 5.7 |
| Blade Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +13 | 96.3 % | 3,303 | 3,181 | 5.3 |
| Blade Master | fuerza | Lunge | Physical | 2 | no | 1 | +6 | 96.5 % | 2,852 | 2,751 | 6.2 |
| Blade Master | fuerza | Lunge | Physical | 2 | no | 1 | +9 | 96.6 % | 2,977 | 2,874 | 5.9 |
| Blade Master | fuerza | Lunge | Physical | 2 | no | 1 | +11 | 96.2 % | 3,107 | 2,990 | 5.7 |
| Blade Master | fuerza | Lunge | Physical | 2 | no | 1 | +13 | 96.3 % | 3,301 | 3,179 | 5.3 |
| Blade Master | fuerza | Uppercut | Physical | 2 | no | 1 | +6 | 96.2 % | 2,844 | 2,736 | 6.2 |
| Blade Master | fuerza | Uppercut | Physical | 2 | no | 1 | +9 | 96.5 % | 2,967 | 2,862 | 5.9 |
| Blade Master | fuerza | Uppercut | Physical | 2 | no | 1 | +11 | 96.3 % | 3,101 | 2,985 | 5.7 |
| Blade Master | fuerza | Uppercut | Physical | 2 | no | 1 | +13 | 96.5 % | 3,303 | 3,186 | 5.3 |
| Blade Master | fuerza | Cyclone | Physical | 2 | no | 1 | +6 | 96.5 % | 2,844 | 2,744 | 6.2 |
| Blade Master | fuerza | Cyclone | Physical | 2 | no | 1 | +9 | 96.2 % | 2,970 | 2,858 | 5.9 |
| Blade Master | fuerza | Cyclone | Physical | 2 | no | 1 | +11 | 96.3 % | 3,105 | 2,991 | 5.7 |
| Blade Master | fuerza | Cyclone | Physical | 2 | no | 1 | +13 | 96.6 % | 3,304 | 3,190 | 5.3 |
| Blade Master | fuerza | Slash | Physical | 2 | no | 1 | +6 | 96.2 % | 2,849 | 2,740 | 6.2 |
| Blade Master | fuerza | Slash | Physical | 2 | no | 1 | +9 | 96.2 % | 2,972 | 2,860 | 5.9 |
| Blade Master | fuerza | Slash | Physical | 2 | no | 1 | +11 | 96.5 % | 3,106 | 2,996 | 5.7 |
| Blade Master | fuerza | Slash | Physical | 2 | no | 1 | +13 | 96.6 % | 3,302 | 3,191 | 5.3 |
| Blade Master | fuerza | Twisting Slash | Physical | 2 | sí | 1 | +6 | 96.4 % | 2,849 | 2,746 | 6.2 |
| Blade Master | fuerza | Twisting Slash | Physical | 2 | sí | 1 | +9 | 96.3 % | 2,973 | 2,862 | 5.9 |
| Blade Master | fuerza | Twisting Slash | Physical | 2 | sí | 1 | +11 | 96.5 % | 3,105 | 2,995 | 5.7 |
| Blade Master | fuerza | Twisting Slash | Physical | 2 | sí | 1 | +13 | 96.6 % | 3,300 | 3,188 | 5.3 |
| Blade Master | fuerza | Rageful Blow | Physical | 3 | sí | 1 | +6 | 96.3 % | 3,028 | 2,918 | 5.8 |
| Blade Master | fuerza | Rageful Blow | Physical | 3 | sí | 1 | +9 | 96.3 % | 3,157 | 3,041 | 5.6 |
| Blade Master | fuerza | Rageful Blow | Physical | 3 | sí | 1 | +11 | 96.2 % | 3,294 | 3,169 | 5.4 |
| Blade Master | fuerza | Rageful Blow | Physical | 3 | sí | 1 | +13 | 96.2 % | 3,505 | 3,372 | 5.0 |
| Blade Master | fuerza | Death Stab | Physical | 2 | no | 1 | +6 | 96.3 % | 3,058 | 2,943 | 5.8 |
| Blade Master | fuerza | Death Stab | Physical | 2 | no | 1 | +9 | 96.2 % | 3,189 | 3,069 | 5.5 |
| Blade Master | fuerza | Death Stab | Physical | 2 | no | 1 | +11 | 96.4 % | 3,332 | 3,212 | 5.3 |
| Blade Master | fuerza | Death Stab | Physical | 2 | no | 1 | +13 | 96.4 % | 3,538 | 3,410 | 5.0 |
| Blade Master | fuerza | Crescent Moon Slash | Physical | 4 | no | 1 | +6 | 96.2 % | 3,119 | 3,000 | 5.7 |
| Blade Master | fuerza | Crescent Moon Slash | Physical | 4 | no | 1 | +9 | 96.3 % | 3,251 | 3,131 | 5.4 |
| Blade Master | fuerza | Crescent Moon Slash | Physical | 4 | no | 1 | +11 | 96.3 % | 3,398 | 3,272 | 5.2 |
| Blade Master | fuerza | Crescent Moon Slash | Physical | 4 | no | 1 | +13 | 96.2 % | 3,611 | 3,474 | 4.9 |
| Blade Master | fuerza | Impale | Physical | 3 | no | 1 | +6 | 96.1 % | 2,892 | 2,778 | 6.1 |
| Blade Master | fuerza | Impale | Physical | 3 | no | 1 | +9 | 96.2 % | 3,021 | 2,906 | 5.9 |
| Blade Master | fuerza | Impale | Physical | 3 | no | 1 | +11 | 96.3 % | 3,151 | 3,033 | 5.6 |
| Blade Master | fuerza | Impale | Physical | 3 | no | 1 | +13 | 96.2 % | 3,357 | 3,230 | 5.3 |
| Blade Master | fuerza | Fire Breath | Physical | 3 | no | 1 | +6 | 96.5 % | 2,937 | 2,833 | 6.0 |
| Blade Master | fuerza | Fire Breath | Physical | 3 | no | 1 | +9 | 96.4 % | 3,066 | 2,955 | 5.8 |
| Blade Master | fuerza | Fire Breath | Physical | 3 | no | 1 | +11 | 96.1 % | 3,197 | 3,071 | 5.5 |
| Blade Master | fuerza | Fire Breath | Physical | 3 | no | 1 | +13 | 96.2 % | 3,410 | 3,281 | 5.2 |
| Blade Master | fuerza | Strike of Destruction | Physical | 5 | sí | 1 | +6 | 96.2 % | 3,183 | 3,062 | 5.6 |
| Blade Master | fuerza | Strike of Destruction | Physical | 5 | sí | 1 | +9 | 96.3 % | 3,312 | 3,190 | 5.3 |
| Blade Master | fuerza | Strike of Destruction | Physical | 5 | sí | 1 | +11 | 96.1 % | 3,463 | 3,327 | 5.1 |
| Blade Master | fuerza | Strike of Destruction | Physical | 5 | sí | 1 | +13 | 96.2 % | 3,673 | 3,534 | 4.8 |
| Blade Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +6 | 97.9 % | 1,732 | 1,695 | 10.0 |
| Blade Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +9 | 97.8 % | 1,824 | 1,784 | 9.5 |
| Blade Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +11 | 98.0 % | 1,920 | 1,882 | 9.0 |
| Blade Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +13 | 97.7 % | 2,061 | 2,014 | 8.4 |
| Blade Master | fuerza-agi | Lunge | Physical | 2 | no | 1 | +6 | 97.7 % | 1,736 | 1,696 | 10.0 |
| Blade Master | fuerza-agi | Lunge | Physical | 2 | no | 1 | +9 | 97.9 % | 1,824 | 1,786 | 9.5 |
| Blade Master | fuerza-agi | Lunge | Physical | 2 | no | 1 | +11 | 97.6 % | 1,920 | 1,875 | 9.1 |
| Blade Master | fuerza-agi | Lunge | Physical | 2 | no | 1 | +13 | 97.7 % | 2,063 | 2,017 | 8.4 |
| Blade Master | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +6 | 97.8 % | 1,735 | 1,697 | 10.0 |
| Blade Master | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +9 | 97.9 % | 1,822 | 1,783 | 9.5 |
| Blade Master | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +11 | 97.9 % | 1,922 | 1,881 | 9.0 |
| Blade Master | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +13 | 97.8 % | 2,063 | 2,016 | 8.4 |
| Blade Master | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +6 | 97.9 % | 1,733 | 1,697 | 10.0 |
| Blade Master | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +9 | 97.8 % | 1,825 | 1,785 | 9.5 |
| Blade Master | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +11 | 97.8 % | 1,919 | 1,876 | 9.1 |
| Blade Master | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +13 | 97.7 % | 2,066 | 2,019 | 8.4 |
| Blade Master | fuerza-agi | Slash | Physical | 2 | no | 1 | +6 | 98.0 % | 1,733 | 1,698 | 10.0 |
| Blade Master | fuerza-agi | Slash | Physical | 2 | no | 1 | +9 | 97.8 % | 1,823 | 1,783 | 9.5 |
| Blade Master | fuerza-agi | Slash | Physical | 2 | no | 1 | +11 | 97.8 % | 1,921 | 1,878 | 9.1 |
| Blade Master | fuerza-agi | Slash | Physical | 2 | no | 1 | +13 | 98.0 % | 2,064 | 2,023 | 8.4 |
| Blade Master | fuerza-agi | Twisting Slash | Physical | 2 | sí | 1 | +6 | 97.7 % | 1,735 | 1,695 | 10.0 |
| Blade Master | fuerza-agi | Twisting Slash | Physical | 2 | sí | 1 | +9 | 97.8 % | 1,824 | 1,785 | 9.5 |
| Blade Master | fuerza-agi | Twisting Slash | Physical | 2 | sí | 1 | +11 | 97.8 % | 1,920 | 1,878 | 9.1 |
| Blade Master | fuerza-agi | Twisting Slash | Physical | 2 | sí | 1 | +13 | 97.6 % | 2,064 | 2,014 | 8.4 |
| Blade Master | fuerza-agi | Rageful Blow | Physical | 3 | sí | 1 | +6 | 97.6 % | 1,919 | 1,873 | 9.1 |
| Blade Master | fuerza-agi | Rageful Blow | Physical | 3 | sí | 1 | +9 | 98.0 % | 2,010 | 1,969 | 8.6 |
| Blade Master | fuerza-agi | Rageful Blow | Physical | 3 | sí | 1 | +11 | 97.6 % | 2,108 | 2,058 | 8.3 |
| Blade Master | fuerza-agi | Rageful Blow | Physical | 3 | sí | 1 | +13 | 97.7 % | 2,264 | 2,213 | 7.7 |
| Blade Master | fuerza-agi | Death Stab | Physical | 2 | no | 1 | +6 | 97.9 % | 1,946 | 1,905 | 8.9 |
| Blade Master | fuerza-agi | Death Stab | Physical | 2 | no | 1 | +9 | 97.8 % | 2,042 | 1,998 | 8.5 |
| Blade Master | fuerza-agi | Death Stab | Physical | 2 | no | 1 | +11 | 97.7 % | 2,143 | 2,093 | 8.1 |
| Blade Master | fuerza-agi | Death Stab | Physical | 2 | no | 1 | +13 | 97.8 % | 2,301 | 2,251 | 7.6 |
| Blade Master | fuerza-agi | Crescent Moon Slash | Physical | 4 | no | 1 | +6 | 97.8 % | 2,006 | 1,961 | 8.7 |
| Blade Master | fuerza-agi | Crescent Moon Slash | Physical | 4 | no | 1 | +9 | 97.9 % | 2,103 | 2,059 | 8.3 |
| Blade Master | fuerza-agi | Crescent Moon Slash | Physical | 4 | no | 1 | +11 | 98.0 % | 2,209 | 2,165 | 7.9 |
| Blade Master | fuerza-agi | Crescent Moon Slash | Physical | 4 | no | 1 | +13 | 97.8 % | 2,362 | 2,310 | 7.4 |
| Blade Master | fuerza-agi | Impale | Physical | 3 | no | 1 | +6 | 97.6 % | 1,780 | 1,738 | 9.8 |
| Blade Master | fuerza-agi | Impale | Physical | 3 | no | 1 | +9 | 97.9 % | 1,869 | 1,830 | 9.3 |
| Blade Master | fuerza-agi | Impale | Physical | 3 | no | 1 | +11 | 97.9 % | 1,969 | 1,928 | 8.8 |
| Blade Master | fuerza-agi | Impale | Physical | 3 | no | 1 | +13 | 97.8 % | 2,114 | 2,067 | 8.2 |
| Blade Master | fuerza-agi | Fire Breath | Physical | 3 | no | 1 | +6 | 98.0 % | 1,823 | 1,786 | 9.5 |
| Blade Master | fuerza-agi | Fire Breath | Physical | 3 | no | 1 | +9 | 97.7 % | 1,916 | 1,872 | 9.1 |
| Blade Master | fuerza-agi | Fire Breath | Physical | 3 | no | 1 | +11 | 98.0 % | 2,018 | 1,978 | 8.6 |
| Blade Master | fuerza-agi | Fire Breath | Physical | 3 | no | 1 | +13 | 97.7 % | 2,164 | 2,115 | 8.0 |
| Blade Master | fuerza-agi | Strike of Destruction | Physical | 5 | sí | 1 | +6 | 97.7 % | 2,068 | 2,021 | 8.4 |
| Blade Master | fuerza-agi | Strike of Destruction | Physical | 5 | sí | 1 | +9 | 97.9 % | 2,166 | 2,120 | 8.0 |
| Blade Master | fuerza-agi | Strike of Destruction | Physical | 5 | sí | 1 | +11 | 97.8 % | 2,275 | 2,225 | 7.6 |
| Blade Master | fuerza-agi | Strike of Destruction | Physical | 5 | sí | 1 | +13 | 97.9 % | 2,431 | 2,379 | 7.1 |
| Dimension Master | energia | Meteorite | Wizardry | 6 | no | 1 | +6 | 94.3 % | 1,180 | 1,113 | 15.3 |
| Dimension Master | energia | Meteorite | Wizardry | 6 | no | 1 | +9 | 94.5 % | 1,245 | 1,176 | 14.5 |
| Dimension Master | energia | Meteorite | Wizardry | 6 | no | 1 | +11 | 94.2 % | 1,323 | 1,247 | 13.6 |
| Dimension Master | energia | Meteorite | Wizardry | 6 | no | 1 | +13 | 94.4 % | 1,428 | 1,348 | 12.6 |
| Dimension Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +6 | 94.6 % | 1,159 | 1,096 | 15.5 |
| Dimension Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +9 | 94.3 % | 1,222 | 1,152 | 14.8 |
| Dimension Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +11 | 94.7 % | 1,296 | 1,226 | 13.9 |
| Dimension Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +13 | 94.5 % | 1,399 | 1,322 | 12.9 |
| Dimension Master | energia | Ice | Wizardry | 6 | no | 1 | +6 | 94.4 % | 1,159 | 1,094 | 15.5 |
| Dimension Master | energia | Ice | Wizardry | 6 | no | 1 | +9 | 94.5 % | 1,229 | 1,161 | 14.6 |
| Dimension Master | energia | Ice | Wizardry | 6 | no | 1 | +11 | 94.5 % | 1,295 | 1,224 | 13.9 |
| Dimension Master | energia | Ice | Wizardry | 6 | no | 1 | +13 | 94.4 % | 1,404 | 1,325 | 12.8 |
| Dimension Master | energia | Power Wave | Wizardry | 6 | no | 1 | +6 | 94.2 % | 1,170 | 1,102 | 15.4 |
| Dimension Master | energia | Power Wave | Wizardry | 6 | no | 1 | +9 | 94.3 % | 1,236 | 1,166 | 14.6 |
| Dimension Master | energia | Power Wave | Wizardry | 6 | no | 1 | +11 | 94.5 % | 1,309 | 1,236 | 13.8 |
| Dimension Master | energia | Power Wave | Wizardry | 6 | no | 1 | +13 | 94.2 % | 1,416 | 1,334 | 12.7 |
| Dimension Master | energia | Lance | Wizardry | 6 | no | 1 | +6 | 94.7 % | 1,296 | 1,227 | 13.9 |
| Dimension Master | energia | Lance | Wizardry | 6 | no | 1 | +9 | 94.6 % | 1,369 | 1,294 | 13.1 |
| Dimension Master | energia | Lance | Wizardry | 6 | no | 1 | +11 | 94.5 % | 1,451 | 1,371 | 12.4 |
| Dimension Master | energia | Lance | Wizardry | 6 | no | 1 | +13 | 94.3 % | 1,561 | 1,472 | 11.5 |
| Dimension Master | energia | Drain Life | Wizardry | 6 | sí | 1 | +6 | 94.2 % | 1,204 | 1,134 | 15.0 |
| Dimension Master | energia | Drain Life | Wizardry | 6 | sí | 1 | +9 | 94.5 % | 1,272 | 1,202 | 14.1 |
| Dimension Master | energia | Drain Life | Wizardry | 6 | sí | 1 | +11 | 94.4 % | 1,345 | 1,271 | 13.4 |
| Dimension Master | energia | Drain Life | Wizardry | 6 | sí | 1 | +13 | 94.6 % | 1,450 | 1,371 | 12.4 |
| Dimension Master | energia | Chain Lightning | Wizardry | 6 | sí | 1 | +6 | 94.4 % | 1,263 | 1,192 | 14.3 |
| Dimension Master | energia | Chain Lightning | Wizardry | 6 | sí | 1 | +9 | 94.5 % | 1,331 | 1,258 | 13.5 |
| Dimension Master | energia | Chain Lightning | Wizardry | 6 | sí | 1 | +11 | 94.2 % | 1,410 | 1,328 | 12.8 |
| Dimension Master | energia | Chain Lightning | Wizardry | 6 | sí | 1 | +13 | 94.2 % | 1,527 | 1,439 | 11.8 |
| Dimension Master | energia | Explosion | Curse | 6 | sí | 1 | +6 | 94.8 % | 839 | 795 | 21.4 |
| Dimension Master | energia | Explosion | Curse | 6 | sí | 1 | +9 | 94.5 % | 837 | 791 | 21.5 |
| Dimension Master | energia | Explosion | Curse | 6 | sí | 1 | +11 | 94.7 % | 837 | 792 | 21.5 |
| Dimension Master | energia | Explosion | Curse | 6 | sí | 1 | +13 | 94.4 % | 837 | 790 | 21.5 |
| Dimension Master | energia | Requiem | Curse | 6 | sí | 1 | +6 | 94.5 % | 868 | 820 | 20.7 |
| Dimension Master | energia | Requiem | Curse | 6 | sí | 1 | +9 | 94.3 % | 871 | 822 | 20.7 |
| Dimension Master | energia | Requiem | Curse | 6 | sí | 1 | +11 | 94.6 % | 870 | 823 | 20.7 |
| Dimension Master | energia | Requiem | Curse | 6 | sí | 1 | +13 | 94.5 % | 872 | 825 | 20.6 |
| Dimension Master | energia | Pollution | Curse | 6 | sí | 1 | +6 | 94.5 % | 887 | 838 | 20.3 |
| Dimension Master | energia | Pollution | Curse | 6 | sí | 1 | +9 | 94.4 % | 889 | 839 | 20.3 |
| Dimension Master | energia | Pollution | Curse | 6 | sí | 1 | +11 | 94.2 % | 887 | 835 | 20.4 |
| Dimension Master | energia | Pollution | Curse | 6 | sí | 1 | +13 | 94.6 % | 889 | 841 | 20.2 |
| Dimension Master | energia | Lightning Shock | Wizardry | 6 | sí | 1 | +6 | 94.5 % | 1,307 | 1,235 | 13.8 |
| Dimension Master | energia | Lightning Shock | Wizardry | 6 | sí | 1 | +9 | 94.1 % | 1,376 | 1,295 | 13.1 |
| Dimension Master | energia | Lightning Shock | Wizardry | 6 | sí | 1 | +11 | 94.2 % | 1,457 | 1,372 | 12.4 |
| Dimension Master | energia | Lightning Shock | Wizardry | 6 | sí | 1 | +13 | 94.4 % | 1,570 | 1,482 | 11.5 |
| Duel Master | energia | Poison | Wizardry | 6 | no | 1 | +6 | 94.3 % | 2,329 | 2,196 | 7.7 |
| Duel Master | energia | Poison | Wizardry | 6 | no | 1 | +9 | 94.3 % | 2,461 | 2,322 | 7.3 |
| Duel Master | energia | Poison | Wizardry | 6 | no | 1 | +11 | 94.6 % | 2,615 | 2,473 | 6.9 |
| Duel Master | energia | Poison | Wizardry | 6 | no | 1 | +13 | 94.4 % | 2,821 | 2,663 | 6.4 |
| Duel Master | energia | Meteorite | Wizardry | 6 | no | 1 | +6 | 94.4 % | 2,361 | 2,230 | 7.6 |
| Duel Master | energia | Meteorite | Wizardry | 6 | no | 1 | +9 | 94.4 % | 2,496 | 2,357 | 7.2 |
| Duel Master | energia | Meteorite | Wizardry | 6 | no | 1 | +11 | 94.1 % | 2,634 | 2,479 | 6.9 |
| Duel Master | energia | Meteorite | Wizardry | 6 | no | 1 | +13 | 94.3 % | 2,846 | 2,684 | 6.3 |
| Duel Master | energia | Lightning | Wizardry | 6 | no | 1 | +6 | 94.3 % | 2,350 | 2,216 | 7.7 |
| Duel Master | energia | Lightning | Wizardry | 6 | no | 1 | +9 | 94.6 % | 2,475 | 2,341 | 7.3 |
| Duel Master | energia | Lightning | Wizardry | 6 | no | 1 | +11 | 94.4 % | 2,627 | 2,480 | 6.9 |
| Duel Master | energia | Lightning | Wizardry | 6 | no | 1 | +13 | 94.5 % | 2,837 | 2,680 | 6.3 |
| Duel Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +6 | 94.7 % | 2,320 | 2,198 | 7.7 |
| Duel Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +9 | 94.5 % | 2,440 | 2,305 | 7.4 |
| Duel Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +11 | 94.3 % | 2,593 | 2,445 | 7.0 |
| Duel Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +13 | 94.4 % | 2,807 | 2,649 | 6.4 |
| Duel Master | energia | Flame | Wizardry | 6 | sí | 1 | +6 | 94.2 % | 2,368 | 2,231 | 7.6 |
| Duel Master | energia | Flame | Wizardry | 6 | sí | 1 | +9 | 94.5 % | 2,515 | 2,376 | 7.2 |
| Duel Master | energia | Flame | Wizardry | 6 | sí | 1 | +11 | 94.7 % | 2,655 | 2,514 | 6.8 |
| Duel Master | energia | Flame | Wizardry | 6 | sí | 1 | +13 | 94.6 % | 2,869 | 2,714 | 6.3 |
| Duel Master | energia | Ice | Wizardry | 6 | no | 1 | +6 | 94.3 % | 2,334 | 2,201 | 7.7 |
| Duel Master | energia | Ice | Wizardry | 6 | no | 1 | +9 | 94.6 % | 2,454 | 2,322 | 7.3 |
| Duel Master | energia | Ice | Wizardry | 6 | no | 1 | +11 | 94.6 % | 2,604 | 2,463 | 6.9 |
| Duel Master | energia | Ice | Wizardry | 6 | no | 1 | +13 | 94.5 % | 2,815 | 2,659 | 6.4 |
| Duel Master | energia | Twister | Wizardry | 6 | sí | 1 | +6 | 94.4 % | 2,410 | 2,275 | 7.5 |
| Duel Master | energia | Twister | Wizardry | 6 | sí | 1 | +9 | 94.7 % | 2,551 | 2,416 | 7.0 |
| Duel Master | energia | Twister | Wizardry | 6 | sí | 1 | +11 | 94.5 % | 2,690 | 2,543 | 6.7 |
| Duel Master | energia | Twister | Wizardry | 6 | sí | 1 | +13 | 94.3 % | 2,904 | 2,738 | 6.2 |
| Duel Master | energia | Evil Spirit | Wizardry | 7 | sí | 1 | +6 | 94.4 % | 2,452 | 2,315 | 7.3 |
| Duel Master | energia | Evil Spirit | Wizardry | 7 | sí | 1 | +9 | 94.4 % | 2,572 | 2,428 | 7.0 |
| Duel Master | energia | Evil Spirit | Wizardry | 7 | sí | 1 | +11 | 94.5 % | 2,737 | 2,585 | 6.6 |
| Duel Master | energia | Evil Spirit | Wizardry | 7 | sí | 1 | +13 | 94.4 % | 2,952 | 2,786 | 6.1 |
| Duel Master | energia | Hellfire | Wizardry | 4 | sí | 1 | +6 | 94.6 % | 2,701 | 2,554 | 6.7 |
| Duel Master | energia | Hellfire | Wizardry | 4 | sí | 1 | +9 | 94.5 % | 2,852 | 2,696 | 6.3 |
| Duel Master | energia | Hellfire | Wizardry | 4 | sí | 1 | +11 | 94.5 % | 3,010 | 2,843 | 6.0 |
| Duel Master | energia | Hellfire | Wizardry | 4 | sí | 1 | +13 | 94.7 % | 3,260 | 3,087 | 5.5 |
| Duel Master | energia | Power Wave | Wizardry | 6 | no | 1 | +6 | 94.3 % | 2,343 | 2,210 | 7.7 |
| Duel Master | energia | Power Wave | Wizardry | 6 | no | 1 | +9 | 94.5 % | 2,475 | 2,338 | 7.3 |
| Duel Master | energia | Power Wave | Wizardry | 6 | no | 1 | +11 | 94.8 % | 2,607 | 2,471 | 6.9 |
| Duel Master | energia | Power Wave | Wizardry | 6 | no | 1 | +13 | 94.6 % | 2,823 | 2,671 | 6.4 |
| Duel Master | energia | Aqua Beam | Wizardry | 6 | sí | 1 | +6 | 94.4 % | 2,554 | 2,410 | 7.1 |
| Duel Master | energia | Aqua Beam | Wizardry | 6 | sí | 1 | +9 | 94.6 % | 2,701 | 2,554 | 6.7 |
| Duel Master | energia | Aqua Beam | Wizardry | 6 | sí | 1 | +11 | 94.6 % | 2,868 | 2,712 | 6.3 |
| Duel Master | energia | Aqua Beam | Wizardry | 6 | sí | 1 | +13 | 94.4 % | 3,092 | 2,919 | 5.8 |
| Duel Master | energia | Cometfall | Wizardry | 3 | sí | 1 | +6 | 94.3 % | 2,532 | 2,388 | 7.1 |
| Duel Master | energia | Cometfall | Wizardry | 3 | sí | 1 | +9 | 94.6 % | 2,677 | 2,532 | 6.7 |
| Duel Master | energia | Cometfall | Wizardry | 3 | sí | 1 | +11 | 94.5 % | 2,828 | 2,671 | 6.4 |
| Duel Master | energia | Cometfall | Wizardry | 3 | sí | 1 | +13 | 94.5 % | 3,053 | 2,885 | 5.9 |
| Duel Master | energia | Inferno | Wizardry | 4 | sí | 1 | +6 | 94.6 % | 2,635 | 2,493 | 6.8 |
| Duel Master | energia | Inferno | Wizardry | 4 | sí | 1 | +9 | 94.5 % | 2,775 | 2,621 | 6.5 |
| Duel Master | energia | Inferno | Wizardry | 4 | sí | 1 | +11 | 94.7 % | 2,943 | 2,786 | 6.1 |
| Duel Master | energia | Inferno | Wizardry | 4 | sí | 1 | +13 | 94.7 % | 3,168 | 3,001 | 5.7 |
| Duel Master | energia | Energy Ball | Wizardry | 6 | no | 1 | +6 | 94.7 % | 2,298 | 2,175 | 7.8 |
| Duel Master | energia | Energy Ball | Wizardry | 6 | no | 1 | +9 | 94.1 % | 2,430 | 2,288 | 7.4 |
| Duel Master | energia | Energy Ball | Wizardry | 6 | no | 1 | +11 | 94.2 % | 2,569 | 2,421 | 7.0 |
| Duel Master | energia | Energy Ball | Wizardry | 6 | no | 1 | +13 | 94.4 % | 2,790 | 2,634 | 6.5 |
| Duel Master | energia | Falling Slash | Physical | 3 | no | 1 | +6 | 94.6 % | 1,397 | 1,322 | 12.9 |
| Duel Master | energia | Falling Slash | Physical | 3 | no | 1 | +9 | 94.6 % | 1,478 | 1,398 | 12.2 |
| Duel Master | energia | Falling Slash | Physical | 3 | no | 1 | +11 | 94.7 % | 1,561 | 1,478 | 11.5 |
| Duel Master | energia | Falling Slash | Physical | 3 | no | 1 | +13 | 94.6 % | 1,691 | 1,600 | 10.6 |
| Duel Master | energia | Lunge | Physical | 2 | no | 1 | +6 | 94.2 % | 1,397 | 1,316 | 12.9 |
| Duel Master | energia | Lunge | Physical | 2 | no | 1 | +9 | 94.3 % | 1,476 | 1,392 | 12.2 |
| Duel Master | energia | Lunge | Physical | 2 | no | 1 | +11 | 94.2 % | 1,561 | 1,471 | 11.6 |
| Duel Master | energia | Lunge | Physical | 2 | no | 1 | +13 | 94.5 % | 1,691 | 1,598 | 10.6 |
| Duel Master | energia | Uppercut | Physical | 2 | no | 1 | +6 | 94.6 % | 1,400 | 1,324 | 12.8 |
| Duel Master | energia | Uppercut | Physical | 2 | no | 1 | +9 | 94.5 % | 1,475 | 1,395 | 12.2 |
| Duel Master | energia | Uppercut | Physical | 2 | no | 1 | +11 | 94.7 % | 1,559 | 1,476 | 11.5 |
| Duel Master | energia | Uppercut | Physical | 2 | no | 1 | +13 | 94.2 % | 1,690 | 1,591 | 10.7 |
| Duel Master | energia | Cyclone | Physical | 2 | no | 1 | +6 | 94.2 % | 1,398 | 1,317 | 12.9 |
| Duel Master | energia | Cyclone | Physical | 2 | no | 1 | +9 | 94.3 % | 1,475 | 1,391 | 12.2 |
| Duel Master | energia | Cyclone | Physical | 2 | no | 1 | +11 | 94.5 % | 1,561 | 1,475 | 11.5 |
| Duel Master | energia | Cyclone | Physical | 2 | no | 1 | +13 | 94.6 % | 1,689 | 1,598 | 10.6 |
| Duel Master | energia | Slash | Physical | 2 | no | 1 | +6 | 94.3 % | 1,398 | 1,317 | 12.9 |
| Duel Master | energia | Slash | Physical | 2 | no | 1 | +9 | 94.1 % | 1,480 | 1,393 | 12.2 |
| Duel Master | energia | Slash | Physical | 2 | no | 1 | +11 | 94.2 % | 1,563 | 1,472 | 11.6 |
| Duel Master | energia | Slash | Physical | 2 | no | 1 | +13 | 94.4 % | 1,687 | 1,593 | 10.7 |
| Duel Master | energia | Twisting Slash | Physical | 2 | sí | 1 | +6 | 94.8 % | 1,399 | 1,326 | 12.8 |
| Duel Master | energia | Twisting Slash | Physical | 2 | sí | 1 | +9 | 94.2 % | 1,477 | 1,392 | 12.2 |
| Duel Master | energia | Twisting Slash | Physical | 2 | sí | 1 | +11 | 94.2 % | 1,561 | 1,471 | 11.6 |
| Duel Master | energia | Twisting Slash | Physical | 2 | sí | 1 | +13 | 94.7 % | 1,690 | 1,601 | 10.6 |
| Duel Master | energia | Impale | Physical | 3 | no | 1 | +6 | 94.5 % | 1,441 | 1,362 | 12.5 |
| Duel Master | energia | Impale | Physical | 3 | no | 1 | +9 | 94.5 % | 1,525 | 1,441 | 11.8 |
| Duel Master | energia | Impale | Physical | 3 | no | 1 | +11 | 94.8 % | 1,610 | 1,526 | 11.1 |
| Duel Master | energia | Impale | Physical | 3 | no | 1 | +13 | 94.7 % | 1,737 | 1,646 | 10.3 |
| Duel Master | energia | Fire Slash | Physical | 2 | sí | 1 | +6 | 94.2 % | 1,640 | 1,545 | 11.0 |
| Duel Master | energia | Fire Slash | Physical | 2 | sí | 1 | +9 | 94.7 % | 1,722 | 1,630 | 10.4 |
| Duel Master | energia | Fire Slash | Physical | 2 | sí | 1 | +11 | 94.5 % | 1,816 | 1,716 | 9.9 |
| Duel Master | energia | Fire Slash | Physical | 2 | sí | 1 | +13 | 94.5 % | 1,956 | 1,848 | 9.2 |
| Duel Master | energia | Power Slash | Physical | 5 | sí | 1 | +6 | 94.5 % | 1,398 | 1,321 | 12.9 |
| Duel Master | energia | Power Slash | Physical | 5 | sí | 1 | +9 | 94.3 % | 1,478 | 1,394 | 12.2 |
| Duel Master | energia | Power Slash | Physical | 5 | sí | 1 | +11 | 94.3 % | 1,560 | 1,471 | 11.6 |
| Duel Master | energia | Power Slash | Physical | 5 | sí | 1 | +13 | 94.1 % | 1,690 | 1,590 | 10.7 |
| Duel Master | energia | Spiral Slash | Physical | 5 | no | 1 | +6 | 94.5 % | 1,625 | 1,535 | 11.1 |
| Duel Master | energia | Spiral Slash | Physical | 5 | no | 1 | +9 | 94.5 % | 1,710 | 1,616 | 10.5 |
| Duel Master | energia | Spiral Slash | Physical | 5 | no | 1 | +11 | 94.7 % | 1,802 | 1,706 | 10.0 |
| Duel Master | energia | Spiral Slash | Physical | 5 | no | 1 | +13 | 94.2 % | 1,935 | 1,823 | 9.3 |
| Duel Master | energia | Mana Rays | Wizardry | 6 | no | 1 | +6 | 94.6 % | 2,581 | 2,441 | 7.0 |
| Duel Master | energia | Mana Rays | Wizardry | 6 | no | 1 | +9 | 94.4 % | 2,733 | 2,579 | 6.6 |
| Duel Master | energia | Mana Rays | Wizardry | 6 | no | 1 | +11 | 95.0 % | 2,877 | 2,732 | 6.2 |
| Duel Master | energia | Mana Rays | Wizardry | 6 | no | 1 | +13 | 94.2 % | 3,105 | 2,925 | 5.8 |
| Duel Master | energia | Flame Strike | Physical | 3 | sí | 1 | +6 | 94.3 % | 1,816 | 1,713 | 9.9 |
| Duel Master | energia | Flame Strike | Physical | 3 | sí | 1 | +9 | 94.6 % | 1,911 | 1,808 | 9.4 |
| Duel Master | energia | Flame Strike | Physical | 3 | sí | 1 | +11 | 94.5 % | 2,009 | 1,898 | 9.0 |
| Duel Master | energia | Flame Strike | Physical | 3 | sí | 1 | +13 | 94.4 % | 2,158 | 2,037 | 8.3 |
| Duel Master | energia | Gigantic Storm | Wizardry | 6 | sí | 1 | +6 | 94.5 % | 2,662 | 2,516 | 6.8 |
| Duel Master | energia | Gigantic Storm | Wizardry | 6 | sí | 1 | +9 | 94.5 % | 2,824 | 2,668 | 6.4 |
| Duel Master | energia | Gigantic Storm | Wizardry | 6 | sí | 1 | +11 | 94.6 % | 2,964 | 2,803 | 6.1 |
| Duel Master | energia | Gigantic Storm | Wizardry | 6 | sí | 1 | +13 | 94.4 % | 3,218 | 3,036 | 5.6 |
| Duel Master | energia | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +6 | 94.8 % | 2,765 | 2,620 | 6.5 |
| Duel Master | energia | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +9 | 94.7 % | 2,914 | 2,758 | 6.2 |
| Duel Master | energia | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +11 | 94.4 % | 3,085 | 2,912 | 5.8 |
| Duel Master | energia | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +13 | 94.2 % | 3,331 | 3,136 | 5.4 |
| Duel Master | energia-agi | Poison | Wizardry | 6 | no | 1 | +6 | 97.5 % | 1,252 | 1,221 | 13.9 |
| Duel Master | energia-agi | Poison | Wizardry | 6 | no | 1 | +9 | 97.4 % | 1,328 | 1,294 | 13.1 |
| Duel Master | energia-agi | Poison | Wizardry | 6 | no | 1 | +11 | 97.6 % | 1,413 | 1,379 | 12.3 |
| Duel Master | energia-agi | Poison | Wizardry | 6 | no | 1 | +13 | 97.6 % | 1,540 | 1,504 | 11.3 |
| Duel Master | energia-agi | Meteorite | Wizardry | 6 | no | 1 | +6 | 97.4 % | 1,279 | 1,246 | 13.6 |
| Duel Master | energia-agi | Meteorite | Wizardry | 6 | no | 1 | +9 | 97.5 % | 1,359 | 1,325 | 12.8 |
| Duel Master | energia-agi | Meteorite | Wizardry | 6 | no | 1 | +11 | 97.6 % | 1,446 | 1,410 | 12.1 |
| Duel Master | energia-agi | Meteorite | Wizardry | 6 | no | 1 | +13 | 97.6 % | 1,580 | 1,542 | 11.0 |
| Duel Master | energia-agi | Lightning | Wizardry | 6 | no | 1 | +6 | 97.7 % | 1,262 | 1,233 | 13.8 |
| Duel Master | energia-agi | Lightning | Wizardry | 6 | no | 1 | +9 | 97.5 % | 1,343 | 1,310 | 13.0 |
| Duel Master | energia-agi | Lightning | Wizardry | 6 | no | 1 | +11 | 97.5 % | 1,434 | 1,399 | 12.2 |
| Duel Master | energia-agi | Lightning | Wizardry | 6 | no | 1 | +13 | 97.5 % | 1,557 | 1,518 | 11.2 |
| Duel Master | energia-agi | Fire Ball | Wizardry | 6 | no | 1 | +6 | 97.7 % | 1,230 | 1,202 | 14.1 |
| Duel Master | energia-agi | Fire Ball | Wizardry | 6 | no | 1 | +9 | 97.5 % | 1,313 | 1,280 | 13.3 |
| Duel Master | energia-agi | Fire Ball | Wizardry | 6 | no | 1 | +11 | 97.5 % | 1,400 | 1,365 | 12.5 |
| Duel Master | energia-agi | Fire Ball | Wizardry | 6 | no | 1 | +13 | 97.6 % | 1,529 | 1,492 | 11.4 |
| Duel Master | energia-agi | Flame | Wizardry | 6 | sí | 1 | +6 | 97.4 % | 1,286 | 1,253 | 13.6 |
| Duel Master | energia-agi | Flame | Wizardry | 6 | sí | 1 | +9 | 97.3 % | 1,368 | 1,331 | 12.8 |
| Duel Master | energia-agi | Flame | Wizardry | 6 | sí | 1 | +11 | 97.5 % | 1,465 | 1,429 | 11.9 |
| Duel Master | energia-agi | Flame | Wizardry | 6 | sí | 1 | +13 | 97.5 % | 1,595 | 1,555 | 10.9 |
| Duel Master | energia-agi | Ice | Wizardry | 6 | no | 1 | +6 | 97.3 % | 1,241 | 1,208 | 14.1 |
| Duel Master | energia-agi | Ice | Wizardry | 6 | no | 1 | +9 | 97.4 % | 1,321 | 1,287 | 13.2 |
| Duel Master | energia-agi | Ice | Wizardry | 6 | no | 1 | +11 | 97.6 % | 1,408 | 1,375 | 12.4 |
| Duel Master | energia-agi | Ice | Wizardry | 6 | no | 1 | +13 | 97.6 % | 1,534 | 1,497 | 11.4 |
| Duel Master | energia-agi | Twister | Wizardry | 6 | sí | 1 | +6 | 97.6 % | 1,324 | 1,292 | 13.2 |
| Duel Master | energia-agi | Twister | Wizardry | 6 | sí | 1 | +9 | 97.6 % | 1,411 | 1,376 | 12.4 |
| Duel Master | energia-agi | Twister | Wizardry | 6 | sí | 1 | +11 | 97.3 % | 1,498 | 1,458 | 11.7 |
| Duel Master | energia-agi | Twister | Wizardry | 6 | sí | 1 | +13 | 97.4 % | 1,637 | 1,595 | 10.7 |
| Duel Master | energia-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +6 | 97.6 % | 1,361 | 1,328 | 12.8 |
| Duel Master | energia-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +9 | 97.5 % | 1,445 | 1,409 | 12.1 |
| Duel Master | energia-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +11 | 97.5 % | 1,538 | 1,499 | 11.3 |
| Duel Master | energia-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +13 | 97.1 % | 1,669 | 1,621 | 10.5 |
| Duel Master | energia-agi | Hellfire | Wizardry | 4 | sí | 1 | +6 | 97.5 % | 1,612 | 1,573 | 10.8 |
| Duel Master | energia-agi | Hellfire | Wizardry | 4 | sí | 1 | +9 | 97.6 % | 1,710 | 1,668 | 10.2 |
| Duel Master | energia-agi | Hellfire | Wizardry | 4 | sí | 1 | +11 | 97.4 % | 1,819 | 1,772 | 9.6 |
| Duel Master | energia-agi | Hellfire | Wizardry | 4 | sí | 1 | +13 | 97.5 % | 1,972 | 1,922 | 8.8 |
| Duel Master | energia-agi | Power Wave | Wizardry | 6 | no | 1 | +6 | 97.3 % | 1,250 | 1,216 | 14.0 |
| Duel Master | energia-agi | Power Wave | Wizardry | 6 | no | 1 | +9 | 97.6 % | 1,334 | 1,302 | 13.1 |
| Duel Master | energia-agi | Power Wave | Wizardry | 6 | no | 1 | +11 | 97.6 % | 1,418 | 1,384 | 12.3 |
| Duel Master | energia-agi | Power Wave | Wizardry | 6 | no | 1 | +13 | 97.6 % | 1,558 | 1,521 | 11.2 |
| Duel Master | energia-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +6 | 97.3 % | 1,479 | 1,439 | 11.8 |
| Duel Master | energia-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +9 | 97.8 % | 1,570 | 1,536 | 11.1 |
| Duel Master | energia-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +11 | 97.4 % | 1,665 | 1,622 | 10.5 |
| Duel Master | energia-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +13 | 97.4 % | 1,817 | 1,770 | 9.6 |
| Duel Master | energia-agi | Cometfall | Wizardry | 3 | sí | 1 | +6 | 97.6 % | 1,439 | 1,405 | 12.1 |
| Duel Master | energia-agi | Cometfall | Wizardry | 3 | sí | 1 | +9 | 97.7 % | 1,534 | 1,498 | 11.3 |
| Duel Master | energia-agi | Cometfall | Wizardry | 3 | sí | 1 | +11 | 97.5 % | 1,636 | 1,594 | 10.7 |
| Duel Master | energia-agi | Cometfall | Wizardry | 3 | sí | 1 | +13 | 97.5 % | 1,781 | 1,737 | 9.8 |
| Duel Master | energia-agi | Inferno | Wizardry | 4 | sí | 1 | +6 | 97.6 % | 1,546 | 1,509 | 11.3 |
| Duel Master | energia-agi | Inferno | Wizardry | 4 | sí | 1 | +9 | 97.6 % | 1,638 | 1,598 | 10.6 |
| Duel Master | energia-agi | Inferno | Wizardry | 4 | sí | 1 | +11 | 97.6 % | 1,746 | 1,704 | 10.0 |
| Duel Master | energia-agi | Inferno | Wizardry | 4 | sí | 1 | +13 | 97.3 % | 1,896 | 1,846 | 9.2 |
| Duel Master | energia-agi | Energy Ball | Wizardry | 6 | no | 1 | +6 | 97.5 % | 1,218 | 1,188 | 14.3 |
| Duel Master | energia-agi | Energy Ball | Wizardry | 6 | no | 1 | +9 | 97.5 % | 1,293 | 1,261 | 13.5 |
| Duel Master | energia-agi | Energy Ball | Wizardry | 6 | no | 1 | +11 | 97.5 % | 1,376 | 1,341 | 12.7 |
| Duel Master | energia-agi | Energy Ball | Wizardry | 6 | no | 1 | +13 | 97.5 % | 1,510 | 1,472 | 11.5 |
| Duel Master | energia-agi | Falling Slash | Physical | 3 | no | 1 | +6 | 97.4 % | 845 | 823 | 20.7 |
| Duel Master | energia-agi | Falling Slash | Physical | 3 | no | 1 | +9 | 97.5 % | 904 | 882 | 19.3 |
| Duel Master | energia-agi | Falling Slash | Physical | 3 | no | 1 | +11 | 97.4 % | 970 | 946 | 18.0 |
| Duel Master | energia-agi | Falling Slash | Physical | 3 | no | 1 | +13 | 97.6 % | 1,071 | 1,045 | 16.3 |
| Duel Master | energia-agi | Lunge | Physical | 2 | no | 1 | +6 | 97.4 % | 845 | 823 | 20.6 |
| Duel Master | energia-agi | Lunge | Physical | 2 | no | 1 | +9 | 97.3 % | 905 | 881 | 19.3 |
| Duel Master | energia-agi | Lunge | Physical | 2 | no | 1 | +11 | 97.5 % | 971 | 947 | 18.0 |
| Duel Master | energia-agi | Lunge | Physical | 2 | no | 1 | +13 | 97.6 % | 1,073 | 1,047 | 16.2 |
| Duel Master | energia-agi | Uppercut | Physical | 2 | no | 1 | +6 | 97.6 % | 844 | 824 | 20.6 |
| Duel Master | energia-agi | Uppercut | Physical | 2 | no | 1 | +9 | 97.6 % | 906 | 885 | 19.2 |
| Duel Master | energia-agi | Uppercut | Physical | 2 | no | 1 | +11 | 97.5 % | 971 | 947 | 18.0 |
| Duel Master | energia-agi | Uppercut | Physical | 2 | no | 1 | +13 | 97.5 % | 1,071 | 1,044 | 16.3 |
| Duel Master | energia-agi | Cyclone | Physical | 2 | no | 1 | +6 | 97.6 % | 844 | 824 | 20.6 |
| Duel Master | energia-agi | Cyclone | Physical | 2 | no | 1 | +9 | 97.6 % | 904 | 883 | 19.3 |
| Duel Master | energia-agi | Cyclone | Physical | 2 | no | 1 | +11 | 97.7 % | 970 | 947 | 17.9 |
| Duel Master | energia-agi | Cyclone | Physical | 2 | no | 1 | +13 | 97.5 % | 1,068 | 1,041 | 16.3 |
| Duel Master | energia-agi | Slash | Physical | 2 | no | 1 | +6 | 97.3 % | 844 | 821 | 20.7 |
| Duel Master | energia-agi | Slash | Physical | 2 | no | 1 | +9 | 97.3 % | 905 | 881 | 19.3 |
| Duel Master | energia-agi | Slash | Physical | 2 | no | 1 | +11 | 97.7 % | 972 | 950 | 17.9 |
| Duel Master | energia-agi | Slash | Physical | 2 | no | 1 | +13 | 97.3 % | 1,070 | 1,042 | 16.3 |
| Duel Master | energia-agi | Twisting Slash | Physical | 2 | sí | 1 | +6 | 97.5 % | 844 | 823 | 20.7 |
| Duel Master | energia-agi | Twisting Slash | Physical | 2 | sí | 1 | +9 | 97.6 % | 905 | 883 | 19.3 |
| Duel Master | energia-agi | Twisting Slash | Physical | 2 | sí | 1 | +11 | 97.6 % | 973 | 950 | 17.9 |
| Duel Master | energia-agi | Twisting Slash | Physical | 2 | sí | 1 | +13 | 97.6 % | 1,071 | 1,045 | 16.3 |
| Duel Master | energia-agi | Impale | Physical | 3 | no | 1 | +6 | 97.5 % | 890 | 867 | 19.6 |
| Duel Master | energia-agi | Impale | Physical | 3 | no | 1 | +9 | 97.4 % | 951 | 926 | 18.4 |
| Duel Master | energia-agi | Impale | Physical | 3 | no | 1 | +11 | 97.5 % | 1,018 | 992 | 17.1 |
| Duel Master | energia-agi | Impale | Physical | 3 | no | 1 | +13 | 97.5 % | 1,121 | 1,093 | 15.6 |
| Duel Master | energia-agi | Fire Slash | Physical | 2 | sí | 1 | +6 | 97.5 % | 1,085 | 1,058 | 16.1 |
| Duel Master | energia-agi | Fire Slash | Physical | 2 | sí | 1 | +9 | 97.5 % | 1,152 | 1,123 | 15.1 |
| Duel Master | energia-agi | Fire Slash | Physical | 2 | sí | 1 | +11 | 97.5 % | 1,228 | 1,197 | 14.2 |
| Duel Master | energia-agi | Fire Slash | Physical | 2 | sí | 1 | +13 | 97.6 % | 1,339 | 1,307 | 13.0 |
| Duel Master | energia-agi | Power Slash | Physical | 5 | sí | 1 | +6 | 97.4 % | 844 | 823 | 20.7 |
| Duel Master | energia-agi | Power Slash | Physical | 5 | sí | 1 | +9 | 97.5 % | 904 | 882 | 19.3 |
| Duel Master | energia-agi | Power Slash | Physical | 5 | sí | 1 | +11 | 97.6 % | 971 | 948 | 17.9 |
| Duel Master | energia-agi | Power Slash | Physical | 5 | sí | 1 | +13 | 97.7 % | 1,070 | 1,045 | 16.3 |
| Duel Master | energia-agi | Spiral Slash | Physical | 5 | no | 1 | +6 | 97.6 % | 1,069 | 1,043 | 16.3 |
| Duel Master | energia-agi | Spiral Slash | Physical | 5 | no | 1 | +9 | 97.6 % | 1,135 | 1,108 | 15.3 |
| Duel Master | energia-agi | Spiral Slash | Physical | 5 | no | 1 | +11 | 97.5 % | 1,209 | 1,179 | 14.4 |
| Duel Master | energia-agi | Spiral Slash | Physical | 5 | no | 1 | +13 | 97.5 % | 1,321 | 1,288 | 13.2 |
| Duel Master | energia-agi | Mana Rays | Wizardry | 6 | no | 1 | +6 | 97.6 % | 1,498 | 1,463 | 11.6 |
| Duel Master | energia-agi | Mana Rays | Wizardry | 6 | no | 1 | +9 | 97.6 % | 1,591 | 1,553 | 10.9 |
| Duel Master | energia-agi | Mana Rays | Wizardry | 6 | no | 1 | +11 | 97.6 % | 1,687 | 1,646 | 10.3 |
| Duel Master | energia-agi | Mana Rays | Wizardry | 6 | no | 1 | +13 | 97.4 % | 1,836 | 1,788 | 9.5 |
| Duel Master | energia-agi | Flame Strike | Physical | 3 | sí | 1 | +6 | 97.6 % | 1,264 | 1,234 | 13.8 |
| Duel Master | energia-agi | Flame Strike | Physical | 3 | sí | 1 | +9 | 97.5 % | 1,338 | 1,304 | 13.0 |
| Duel Master | energia-agi | Flame Strike | Physical | 3 | sí | 1 | +11 | 97.3 % | 1,420 | 1,381 | 12.3 |
| Duel Master | energia-agi | Flame Strike | Physical | 3 | sí | 1 | +13 | 97.6 % | 1,539 | 1,502 | 11.3 |
| Duel Master | energia-agi | Gigantic Storm | Wizardry | 6 | sí | 1 | +6 | 97.5 % | 1,583 | 1,543 | 11.0 |
| Duel Master | energia-agi | Gigantic Storm | Wizardry | 6 | sí | 1 | +9 | 97.5 % | 1,676 | 1,635 | 10.4 |
| Duel Master | energia-agi | Gigantic Storm | Wizardry | 6 | sí | 1 | +11 | 97.6 % | 1,778 | 1,734 | 9.8 |
| Duel Master | energia-agi | Gigantic Storm | Wizardry | 6 | sí | 1 | +13 | 97.6 % | 1,940 | 1,893 | 9.0 |
| Duel Master | energia-agi | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +6 | 97.7 % | 1,683 | 1,645 | 10.3 |
| Duel Master | energia-agi | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +9 | 97.5 % | 1,788 | 1,743 | 9.8 |
| Duel Master | energia-agi | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +11 | 97.6 % | 1,890 | 1,844 | 9.2 |
| Duel Master | energia-agi | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +13 | 97.4 % | 2,053 | 2,001 | 8.5 |
| Duel Master | fuerza | Poison | Wizardry | 6 | no | 1 | +6 | 96.5 % | 80 | 77 | 220.2 |
| Duel Master | fuerza | Poison | Wizardry | 6 | no | 1 | +9 | 96.5 % | 80 | 77 | 220.2 |
| Duel Master | fuerza | Poison | Wizardry | 6 | no | 1 | +11 | 96.6 % | 80 | 77 | 220.1 |
| Duel Master | fuerza | Poison | Wizardry | 6 | no | 1 | +13 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Meteorite | Wizardry | 6 | no | 1 | +6 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Meteorite | Wizardry | 6 | no | 1 | +9 | 96.5 % | 80 | 77 | 220.2 |
| Duel Master | fuerza | Meteorite | Wizardry | 6 | no | 1 | +11 | 96.3 % | 80 | 77 | 220.6 |
| Duel Master | fuerza | Meteorite | Wizardry | 6 | no | 1 | +13 | 96.1 % | 80 | 77 | 221.0 |
| Duel Master | fuerza | Lightning | Wizardry | 6 | no | 1 | +6 | 96.4 % | 80 | 77 | 220.4 |
| Duel Master | fuerza | Lightning | Wizardry | 6 | no | 1 | +9 | 96.3 % | 80 | 77 | 220.6 |
| Duel Master | fuerza | Lightning | Wizardry | 6 | no | 1 | +11 | 96.2 % | 80 | 77 | 220.8 |
| Duel Master | fuerza | Lightning | Wizardry | 6 | no | 1 | +13 | 96.5 % | 80 | 77 | 220.3 |
| Duel Master | fuerza | Fire Ball | Wizardry | 6 | no | 1 | +6 | 96.3 % | 80 | 77 | 220.6 |
| Duel Master | fuerza | Fire Ball | Wizardry | 6 | no | 1 | +9 | 96.3 % | 80 | 77 | 220.6 |
| Duel Master | fuerza | Fire Ball | Wizardry | 6 | no | 1 | +11 | 96.3 % | 80 | 77 | 220.6 |
| Duel Master | fuerza | Fire Ball | Wizardry | 6 | no | 1 | +13 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Flame | Wizardry | 6 | sí | 1 | +6 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Flame | Wizardry | 6 | sí | 1 | +9 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Flame | Wizardry | 6 | sí | 1 | +11 | 96.3 % | 80 | 77 | 220.6 |
| Duel Master | fuerza | Flame | Wizardry | 6 | sí | 1 | +13 | 96.1 % | 80 | 77 | 221.0 |
| Duel Master | fuerza | Ice | Wizardry | 6 | no | 1 | +6 | 96.0 % | 80 | 77 | 221.4 |
| Duel Master | fuerza | Ice | Wizardry | 6 | no | 1 | +9 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Ice | Wizardry | 6 | no | 1 | +11 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Ice | Wizardry | 6 | no | 1 | +13 | 96.3 % | 80 | 77 | 220.8 |
| Duel Master | fuerza | Twister | Wizardry | 6 | sí | 1 | +6 | 96.5 % | 80 | 77 | 220.3 |
| Duel Master | fuerza | Twister | Wizardry | 6 | sí | 1 | +9 | 96.6 % | 80 | 77 | 220.0 |
| Duel Master | fuerza | Twister | Wizardry | 6 | sí | 1 | +11 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Twister | Wizardry | 6 | sí | 1 | +13 | 96.4 % | 80 | 77 | 220.4 |
| Duel Master | fuerza | Evil Spirit | Wizardry | 7 | sí | 1 | +6 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Evil Spirit | Wizardry | 7 | sí | 1 | +9 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Evil Spirit | Wizardry | 7 | sí | 1 | +11 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Evil Spirit | Wizardry | 7 | sí | 1 | +13 | 96.2 % | 80 | 77 | 221.0 |
| Duel Master | fuerza | Hellfire | Wizardry | 4 | sí | 1 | +6 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Hellfire | Wizardry | 4 | sí | 1 | +9 | 96.4 % | 81 | 78 | 218.3 |
| Duel Master | fuerza | Hellfire | Wizardry | 4 | sí | 1 | +11 | 96.5 % | 85 | 82 | 207.7 |
| Duel Master | fuerza | Hellfire | Wizardry | 4 | sí | 1 | +13 | 96.4 % | 97 | 94 | 181.8 |
| Duel Master | fuerza | Power Wave | Wizardry | 6 | no | 1 | +6 | 96.2 % | 80 | 77 | 220.8 |
| Duel Master | fuerza | Power Wave | Wizardry | 6 | no | 1 | +9 | 96.2 % | 80 | 77 | 220.8 |
| Duel Master | fuerza | Power Wave | Wizardry | 6 | no | 1 | +11 | 96.2 % | 80 | 77 | 220.9 |
| Duel Master | fuerza | Power Wave | Wizardry | 6 | no | 1 | +13 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Aqua Beam | Wizardry | 6 | sí | 1 | +6 | 96.5 % | 80 | 77 | 220.2 |
| Duel Master | fuerza | Aqua Beam | Wizardry | 6 | sí | 1 | +9 | 96.3 % | 80 | 77 | 220.6 |
| Duel Master | fuerza | Aqua Beam | Wizardry | 6 | sí | 1 | +11 | 96.4 % | 80 | 77 | 220.4 |
| Duel Master | fuerza | Aqua Beam | Wizardry | 6 | sí | 1 | +13 | 96.2 % | 80 | 77 | 220.9 |
| Duel Master | fuerza | Cometfall | Wizardry | 3 | sí | 1 | +6 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Cometfall | Wizardry | 3 | sí | 1 | +9 | 96.4 % | 80 | 77 | 220.4 |
| Duel Master | fuerza | Cometfall | Wizardry | 3 | sí | 1 | +11 | 96.2 % | 80 | 77 | 220.9 |
| Duel Master | fuerza | Cometfall | Wizardry | 3 | sí | 1 | +13 | 96.5 % | 80 | 77 | 220.3 |
| Duel Master | fuerza | Inferno | Wizardry | 4 | sí | 1 | +6 | 96.2 % | 80 | 77 | 221.0 |
| Duel Master | fuerza | Inferno | Wizardry | 4 | sí | 1 | +9 | 96.5 % | 80 | 77 | 220.3 |
| Duel Master | fuerza | Inferno | Wizardry | 4 | sí | 1 | +11 | 96.4 % | 80 | 77 | 220.4 |
| Duel Master | fuerza | Inferno | Wizardry | 4 | sí | 1 | +13 | 96.4 % | 80 | 77 | 220.3 |
| Duel Master | fuerza | Energy Ball | Wizardry | 6 | no | 1 | +6 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Energy Ball | Wizardry | 6 | no | 1 | +9 | 96.7 % | 80 | 77 | 219.8 |
| Duel Master | fuerza | Energy Ball | Wizardry | 6 | no | 1 | +11 | 96.6 % | 80 | 77 | 220.1 |
| Duel Master | fuerza | Energy Ball | Wizardry | 6 | no | 1 | +13 | 96.5 % | 80 | 77 | 220.2 |
| Duel Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +6 | 96.5 % | 2,786 | 2,688 | 6.3 |
| Duel Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +9 | 96.5 % | 2,909 | 2,806 | 6.1 |
| Duel Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +11 | 96.4 % | 3,032 | 2,923 | 5.8 |
| Duel Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +13 | 96.3 % | 3,233 | 3,113 | 5.5 |
| Duel Master | fuerza | Lunge | Physical | 2 | no | 1 | +6 | 96.4 % | 2,780 | 2,680 | 6.3 |
| Duel Master | fuerza | Lunge | Physical | 2 | no | 1 | +9 | 96.3 % | 2,904 | 2,796 | 6.1 |
| Duel Master | fuerza | Lunge | Physical | 2 | no | 1 | +11 | 96.2 % | 3,041 | 2,926 | 5.8 |
| Duel Master | fuerza | Lunge | Physical | 2 | no | 1 | +13 | 96.4 % | 3,229 | 3,114 | 5.5 |
| Duel Master | fuerza | Uppercut | Physical | 2 | no | 1 | +6 | 96.3 % | 2,781 | 2,678 | 6.3 |
| Duel Master | fuerza | Uppercut | Physical | 2 | no | 1 | +9 | 96.4 % | 2,907 | 2,802 | 6.1 |
| Duel Master | fuerza | Uppercut | Physical | 2 | no | 1 | +11 | 96.4 % | 3,039 | 2,928 | 5.8 |
| Duel Master | fuerza | Uppercut | Physical | 2 | no | 1 | +13 | 96.3 % | 3,227 | 3,108 | 5.5 |
| Duel Master | fuerza | Cyclone | Physical | 2 | no | 1 | +6 | 96.3 % | 2,783 | 2,680 | 6.3 |
| Duel Master | fuerza | Cyclone | Physical | 2 | no | 1 | +9 | 96.3 % | 2,907 | 2,800 | 6.1 |
| Duel Master | fuerza | Cyclone | Physical | 2 | no | 1 | +11 | 96.1 % | 3,031 | 2,912 | 5.8 |
| Duel Master | fuerza | Cyclone | Physical | 2 | no | 1 | +13 | 96.5 % | 3,231 | 3,120 | 5.4 |
| Duel Master | fuerza | Slash | Physical | 2 | no | 1 | +6 | 96.3 % | 2,778 | 2,674 | 6.4 |
| Duel Master | fuerza | Slash | Physical | 2 | no | 1 | +9 | 96.3 % | 2,905 | 2,798 | 6.1 |
| Duel Master | fuerza | Slash | Physical | 2 | no | 1 | +11 | 96.3 % | 3,036 | 2,923 | 5.8 |
| Duel Master | fuerza | Slash | Physical | 2 | no | 1 | +13 | 96.5 % | 3,230 | 3,116 | 5.5 |
| Duel Master | fuerza | Twisting Slash | Physical | 2 | sí | 1 | +6 | 96.4 % | 2,781 | 2,681 | 6.3 |
| Duel Master | fuerza | Twisting Slash | Physical | 2 | sí | 1 | +9 | 96.6 % | 2,907 | 2,807 | 6.1 |
| Duel Master | fuerza | Twisting Slash | Physical | 2 | sí | 1 | +11 | 96.3 % | 3,037 | 2,924 | 5.8 |
| Duel Master | fuerza | Twisting Slash | Physical | 2 | sí | 1 | +13 | 96.4 % | 3,230 | 3,114 | 5.5 |
| Duel Master | fuerza | Impale | Physical | 3 | no | 1 | +6 | 96.2 % | 2,829 | 2,721 | 6.2 |
| Duel Master | fuerza | Impale | Physical | 3 | no | 1 | +9 | 96.5 % | 2,950 | 2,846 | 6.0 |
| Duel Master | fuerza | Impale | Physical | 3 | no | 1 | +11 | 96.2 % | 3,083 | 2,967 | 5.7 |
| Duel Master | fuerza | Impale | Physical | 3 | no | 1 | +13 | 96.2 % | 3,283 | 3,159 | 5.4 |
| Duel Master | fuerza | Fire Slash | Physical | 2 | sí | 1 | +6 | 96.4 % | 3,023 | 2,913 | 5.8 |
| Duel Master | fuerza | Fire Slash | Physical | 2 | sí | 1 | +9 | 96.3 % | 3,148 | 3,030 | 5.6 |
| Duel Master | fuerza | Fire Slash | Physical | 2 | sí | 1 | +11 | 96.4 % | 3,287 | 3,170 | 5.4 |
| Duel Master | fuerza | Fire Slash | Physical | 2 | sí | 1 | +13 | 96.5 % | 3,500 | 3,377 | 5.0 |
| Duel Master | fuerza | Power Slash | Physical | 5 | sí | 1 | +6 | 96.5 % | 2,784 | 2,687 | 6.3 |
| Duel Master | fuerza | Power Slash | Physical | 5 | sí | 1 | +9 | 96.5 % | 2,907 | 2,805 | 6.1 |
| Duel Master | fuerza | Power Slash | Physical | 5 | sí | 1 | +11 | 96.3 % | 3,035 | 2,923 | 5.8 |
| Duel Master | fuerza | Power Slash | Physical | 5 | sí | 1 | +13 | 96.3 % | 3,233 | 3,114 | 5.5 |
| Duel Master | fuerza | Spiral Slash | Physical | 5 | no | 1 | +6 | 96.3 % | 3,010 | 2,899 | 5.9 |
| Duel Master | fuerza | Spiral Slash | Physical | 5 | no | 1 | +9 | 96.4 % | 3,136 | 3,023 | 5.6 |
| Duel Master | fuerza | Spiral Slash | Physical | 5 | no | 1 | +11 | 96.5 % | 3,273 | 3,159 | 5.4 |
| Duel Master | fuerza | Spiral Slash | Physical | 5 | no | 1 | +13 | 96.5 % | 3,475 | 3,355 | 5.1 |
| Duel Master | fuerza | Mana Rays | Wizardry | 6 | no | 1 | +6 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Mana Rays | Wizardry | 6 | no | 1 | +9 | 96.3 % | 80 | 77 | 220.7 |
| Duel Master | fuerza | Mana Rays | Wizardry | 6 | no | 1 | +11 | 96.4 % | 80 | 77 | 220.5 |
| Duel Master | fuerza | Mana Rays | Wizardry | 6 | no | 1 | +13 | 96.4 % | 80 | 77 | 220.4 |
| Duel Master | fuerza | Flame Strike | Physical | 3 | sí | 1 | +6 | 96.1 % | 3,205 | 3,082 | 5.5 |
| Duel Master | fuerza | Flame Strike | Physical | 3 | sí | 1 | +9 | 96.4 % | 3,340 | 3,221 | 5.3 |
| Duel Master | fuerza | Flame Strike | Physical | 3 | sí | 1 | +11 | 96.4 % | 3,482 | 3,357 | 5.1 |
| Duel Master | fuerza | Flame Strike | Physical | 3 | sí | 1 | +13 | 96.4 % | 3,699 | 3,565 | 4.8 |
| Duel Master | fuerza | Gigantic Storm | Wizardry | 6 | sí | 1 | +6 | 96.4 % | 80 | 77 | 220.4 |
| Duel Master | fuerza | Gigantic Storm | Wizardry | 6 | sí | 1 | +9 | 96.7 % | 80 | 77 | 219.7 |
| Duel Master | fuerza | Gigantic Storm | Wizardry | 6 | sí | 1 | +11 | 96.4 % | 80 | 77 | 220.4 |
| Duel Master | fuerza | Gigantic Storm | Wizardry | 6 | sí | 1 | +13 | 96.2 % | 83 | 80 | 212.3 |
| Duel Master | fuerza | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +6 | 96.1 % | 94 | 90 | 188.1 |
| Duel Master | fuerza | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +9 | 96.3 % | 105 | 101 | 168.6 |
| Duel Master | fuerza | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +11 | 96.4 % | 121 | 116 | 146.4 |
| Duel Master | fuerza | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +13 | 96.3 % | 147 | 142 | 119.9 |
| Duel Master | fuerza-agi | Poison | Wizardry | 6 | no | 1 | +6 | 97.9 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Poison | Wizardry | 6 | no | 1 | +9 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Poison | Wizardry | 6 | no | 1 | +11 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Poison | Wizardry | 6 | no | 1 | +13 | 98.0 % | 80 | 78 | 216.9 |
| Duel Master | fuerza-agi | Meteorite | Wizardry | 6 | no | 1 | +6 | 97.9 % | 80 | 78 | 217.0 |
| Duel Master | fuerza-agi | Meteorite | Wizardry | 6 | no | 1 | +9 | 97.8 % | 80 | 78 | 217.4 |
| Duel Master | fuerza-agi | Meteorite | Wizardry | 6 | no | 1 | +11 | 97.9 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Meteorite | Wizardry | 6 | no | 1 | +13 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Lightning | Wizardry | 6 | no | 1 | +6 | 97.9 % | 80 | 78 | 217.0 |
| Duel Master | fuerza-agi | Lightning | Wizardry | 6 | no | 1 | +9 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Lightning | Wizardry | 6 | no | 1 | +11 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Lightning | Wizardry | 6 | no | 1 | +13 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Fire Ball | Wizardry | 6 | no | 1 | +6 | 98.0 % | 80 | 78 | 216.9 |
| Duel Master | fuerza-agi | Fire Ball | Wizardry | 6 | no | 1 | +9 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Fire Ball | Wizardry | 6 | no | 1 | +11 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Fire Ball | Wizardry | 6 | no | 1 | +13 | 97.9 % | 80 | 78 | 217.1 |
| Duel Master | fuerza-agi | Flame | Wizardry | 6 | sí | 1 | +6 | 97.9 % | 80 | 78 | 217.1 |
| Duel Master | fuerza-agi | Flame | Wizardry | 6 | sí | 1 | +9 | 97.9 % | 80 | 78 | 217.0 |
| Duel Master | fuerza-agi | Flame | Wizardry | 6 | sí | 1 | +11 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Flame | Wizardry | 6 | sí | 1 | +13 | 97.5 % | 80 | 78 | 217.9 |
| Duel Master | fuerza-agi | Ice | Wizardry | 6 | no | 1 | +6 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Ice | Wizardry | 6 | no | 1 | +9 | 97.9 % | 80 | 78 | 217.0 |
| Duel Master | fuerza-agi | Ice | Wizardry | 6 | no | 1 | +11 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Ice | Wizardry | 6 | no | 1 | +13 | 97.9 % | 80 | 78 | 217.1 |
| Duel Master | fuerza-agi | Twister | Wizardry | 6 | sí | 1 | +6 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Twister | Wizardry | 6 | sí | 1 | +9 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Twister | Wizardry | 6 | sí | 1 | +11 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Twister | Wizardry | 6 | sí | 1 | +13 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +6 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +9 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +11 | 97.9 % | 80 | 78 | 217.0 |
| Duel Master | fuerza-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +13 | 97.7 % | 80 | 78 | 217.4 |
| Duel Master | fuerza-agi | Hellfire | Wizardry | 4 | sí | 1 | +6 | 98.0 % | 80 | 78 | 216.9 |
| Duel Master | fuerza-agi | Hellfire | Wizardry | 4 | sí | 1 | +9 | 97.9 % | 81 | 79 | 214.9 |
| Duel Master | fuerza-agi | Hellfire | Wizardry | 4 | sí | 1 | +11 | 97.8 % | 85 | 83 | 204.8 |
| Duel Master | fuerza-agi | Hellfire | Wizardry | 4 | sí | 1 | +13 | 97.9 % | 97 | 95 | 179.5 |
| Duel Master | fuerza-agi | Power Wave | Wizardry | 6 | no | 1 | +6 | 97.8 % | 80 | 78 | 217.4 |
| Duel Master | fuerza-agi | Power Wave | Wizardry | 6 | no | 1 | +9 | 97.8 % | 80 | 78 | 217.4 |
| Duel Master | fuerza-agi | Power Wave | Wizardry | 6 | no | 1 | +11 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Power Wave | Wizardry | 6 | no | 1 | +13 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +6 | 97.7 % | 80 | 78 | 217.4 |
| Duel Master | fuerza-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +9 | 97.9 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +11 | 97.9 % | 80 | 78 | 217.1 |
| Duel Master | fuerza-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +13 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Cometfall | Wizardry | 3 | sí | 1 | +6 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Cometfall | Wizardry | 3 | sí | 1 | +9 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Cometfall | Wizardry | 3 | sí | 1 | +11 | 97.7 % | 80 | 78 | 217.6 |
| Duel Master | fuerza-agi | Cometfall | Wizardry | 3 | sí | 1 | +13 | 97.7 % | 80 | 78 | 217.4 |
| Duel Master | fuerza-agi | Inferno | Wizardry | 4 | sí | 1 | +6 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Inferno | Wizardry | 4 | sí | 1 | +9 | 97.7 % | 80 | 78 | 217.4 |
| Duel Master | fuerza-agi | Inferno | Wizardry | 4 | sí | 1 | +11 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Inferno | Wizardry | 4 | sí | 1 | +13 | 98.0 % | 80 | 78 | 216.9 |
| Duel Master | fuerza-agi | Energy Ball | Wizardry | 6 | no | 1 | +6 | 97.9 % | 80 | 78 | 217.1 |
| Duel Master | fuerza-agi | Energy Ball | Wizardry | 6 | no | 1 | +9 | 97.7 % | 80 | 78 | 217.5 |
| Duel Master | fuerza-agi | Energy Ball | Wizardry | 6 | no | 1 | +11 | 97.7 % | 80 | 78 | 217.6 |
| Duel Master | fuerza-agi | Energy Ball | Wizardry | 6 | no | 1 | +13 | 98.0 % | 80 | 78 | 216.9 |
| Duel Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +6 | 97.7 % | 1,677 | 1,639 | 10.4 |
| Duel Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +9 | 98.0 % | 1,764 | 1,730 | 9.8 |
| Duel Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +11 | 97.7 % | 1,854 | 1,811 | 9.4 |
| Duel Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +13 | 97.6 % | 2,001 | 1,953 | 8.7 |
| Duel Master | fuerza-agi | Lunge | Physical | 2 | no | 1 | +6 | 97.8 % | 1,674 | 1,637 | 10.4 |
| Duel Master | fuerza-agi | Lunge | Physical | 2 | no | 1 | +9 | 97.8 % | 1,763 | 1,724 | 9.9 |
| Duel Master | fuerza-agi | Lunge | Physical | 2 | no | 1 | +11 | 97.8 % | 1,854 | 1,813 | 9.4 |
| Duel Master | fuerza-agi | Lunge | Physical | 2 | no | 1 | +13 | 97.9 % | 2,000 | 1,958 | 8.7 |
| Duel Master | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +6 | 97.7 % | 1,677 | 1,638 | 10.4 |
| Duel Master | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +9 | 97.8 % | 1,762 | 1,723 | 9.9 |
| Duel Master | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +11 | 97.8 % | 1,857 | 1,817 | 9.4 |
| Duel Master | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +13 | 97.8 % | 1,997 | 1,954 | 8.7 |
| Duel Master | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +6 | 97.8 % | 1,676 | 1,639 | 10.4 |
| Duel Master | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +9 | 97.7 % | 1,766 | 1,725 | 9.9 |
| Duel Master | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +11 | 97.8 % | 1,857 | 1,816 | 9.4 |
| Duel Master | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +13 | 97.8 % | 1,999 | 1,955 | 8.7 |
| Duel Master | fuerza-agi | Slash | Physical | 2 | no | 1 | +6 | 97.8 % | 1,672 | 1,635 | 10.4 |
| Duel Master | fuerza-agi | Slash | Physical | 2 | no | 1 | +9 | 97.8 % | 1,762 | 1,724 | 9.9 |
| Duel Master | fuerza-agi | Slash | Physical | 2 | no | 1 | +11 | 97.8 % | 1,857 | 1,817 | 9.4 |
| Duel Master | fuerza-agi | Slash | Physical | 2 | no | 1 | +13 | 97.7 % | 1,999 | 1,953 | 8.7 |
| Duel Master | fuerza-agi | Twisting Slash | Physical | 2 | sí | 1 | +6 | 98.0 % | 1,675 | 1,641 | 10.4 |
| Duel Master | fuerza-agi | Twisting Slash | Physical | 2 | sí | 1 | +9 | 97.5 % | 1,764 | 1,720 | 9.9 |
| Duel Master | fuerza-agi | Twisting Slash | Physical | 2 | sí | 1 | +11 | 97.7 % | 1,852 | 1,810 | 9.4 |
| Duel Master | fuerza-agi | Twisting Slash | Physical | 2 | sí | 1 | +13 | 97.9 % | 2,001 | 1,959 | 8.7 |
| Duel Master | fuerza-agi | Impale | Physical | 3 | no | 1 | +6 | 97.9 % | 1,719 | 1,683 | 10.1 |
| Duel Master | fuerza-agi | Impale | Physical | 3 | no | 1 | +9 | 97.7 % | 1,811 | 1,769 | 9.6 |
| Duel Master | fuerza-agi | Impale | Physical | 3 | no | 1 | +11 | 97.8 % | 1,902 | 1,860 | 9.1 |
| Duel Master | fuerza-agi | Impale | Physical | 3 | no | 1 | +13 | 97.8 % | 2,046 | 2,001 | 8.5 |
| Duel Master | fuerza-agi | Fire Slash | Physical | 2 | sí | 1 | +6 | 97.8 % | 1,915 | 1,873 | 9.1 |
| Duel Master | fuerza-agi | Fire Slash | Physical | 2 | sí | 1 | +9 | 97.8 % | 2,010 | 1,966 | 8.6 |
| Duel Master | fuerza-agi | Fire Slash | Physical | 2 | sí | 1 | +11 | 97.6 % | 2,114 | 2,064 | 8.2 |
| Duel Master | fuerza-agi | Fire Slash | Physical | 2 | sí | 1 | +13 | 97.9 % | 2,261 | 2,213 | 7.7 |
| Duel Master | fuerza-agi | Power Slash | Physical | 5 | sí | 1 | +6 | 97.8 % | 1,676 | 1,640 | 10.4 |
| Duel Master | fuerza-agi | Power Slash | Physical | 5 | sí | 1 | +9 | 97.7 % | 1,762 | 1,722 | 9.9 |
| Duel Master | fuerza-agi | Power Slash | Physical | 5 | sí | 1 | +11 | 97.8 % | 1,855 | 1,814 | 9.4 |
| Duel Master | fuerza-agi | Power Slash | Physical | 5 | sí | 1 | +13 | 97.8 % | 1,999 | 1,955 | 8.7 |
| Duel Master | fuerza-agi | Spiral Slash | Physical | 5 | no | 1 | +6 | 97.9 % | 1,898 | 1,858 | 9.2 |
| Duel Master | fuerza-agi | Spiral Slash | Physical | 5 | no | 1 | +9 | 97.7 % | 1,994 | 1,949 | 8.7 |
| Duel Master | fuerza-agi | Spiral Slash | Physical | 5 | no | 1 | +11 | 97.9 % | 2,094 | 2,050 | 8.3 |
| Duel Master | fuerza-agi | Spiral Slash | Physical | 5 | no | 1 | +13 | 98.0 % | 2,247 | 2,202 | 7.7 |
| Duel Master | fuerza-agi | Mana Rays | Wizardry | 6 | no | 1 | +6 | 97.8 % | 80 | 78 | 217.3 |
| Duel Master | fuerza-agi | Mana Rays | Wizardry | 6 | no | 1 | +9 | 98.0 % | 80 | 78 | 216.8 |
| Duel Master | fuerza-agi | Mana Rays | Wizardry | 6 | no | 1 | +11 | 97.6 % | 80 | 78 | 217.7 |
| Duel Master | fuerza-agi | Mana Rays | Wizardry | 6 | no | 1 | +13 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Flame Strike | Physical | 3 | sí | 1 | +6 | 97.6 % | 2,097 | 2,047 | 8.3 |
| Duel Master | fuerza-agi | Flame Strike | Physical | 3 | sí | 1 | +9 | 97.8 % | 2,199 | 2,150 | 7.9 |
| Duel Master | fuerza-agi | Flame Strike | Physical | 3 | sí | 1 | +11 | 97.8 % | 2,304 | 2,252 | 7.5 |
| Duel Master | fuerza-agi | Flame Strike | Physical | 3 | sí | 1 | +13 | 97.8 % | 2,467 | 2,413 | 7.0 |
| Duel Master | fuerza-agi | Gigantic Storm | Wizardry | 6 | sí | 1 | +6 | 97.8 % | 80 | 78 | 217.2 |
| Duel Master | fuerza-agi | Gigantic Storm | Wizardry | 6 | sí | 1 | +9 | 97.9 % | 80 | 78 | 217.1 |
| Duel Master | fuerza-agi | Gigantic Storm | Wizardry | 6 | sí | 1 | +11 | 97.7 % | 80 | 78 | 217.4 |
| Duel Master | fuerza-agi | Gigantic Storm | Wizardry | 6 | sí | 1 | +13 | 97.9 % | 83 | 81 | 208.9 |
| Duel Master | fuerza-agi | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +6 | 98.0 % | 94 | 92 | 184.2 |
| Duel Master | fuerza-agi | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +9 | 97.8 % | 105 | 103 | 165.3 |
| Duel Master | fuerza-agi | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +11 | 97.6 % | 120 | 118 | 144.7 |
| Duel Master | fuerza-agi | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +13 | 97.8 % | 148 | 145 | 117.5 |
| Duel Master | hibrida | Poison | Wizardry | 6 | no | 1 | +6 | 95.8 % | 979 | 938 | 18.1 |
| Duel Master | hibrida | Poison | Wizardry | 6 | no | 1 | +9 | 95.9 % | 1,044 | 1,001 | 17.0 |
| Duel Master | hibrida | Poison | Wizardry | 6 | no | 1 | +11 | 95.4 % | 1,118 | 1,067 | 15.9 |
| Duel Master | hibrida | Poison | Wizardry | 6 | no | 1 | +13 | 95.6 % | 1,219 | 1,166 | 14.6 |
| Duel Master | hibrida | Meteorite | Wizardry | 6 | no | 1 | +6 | 95.4 % | 1,007 | 960 | 17.7 |
| Duel Master | hibrida | Meteorite | Wizardry | 6 | no | 1 | +9 | 95.5 % | 1,074 | 1,025 | 16.6 |
| Duel Master | hibrida | Meteorite | Wizardry | 6 | no | 1 | +11 | 95.8 % | 1,150 | 1,101 | 15.4 |
| Duel Master | hibrida | Meteorite | Wizardry | 6 | no | 1 | +13 | 95.5 % | 1,259 | 1,203 | 14.1 |
| Duel Master | hibrida | Lightning | Wizardry | 6 | no | 1 | +6 | 95.6 % | 992 | 949 | 17.9 |
| Duel Master | hibrida | Lightning | Wizardry | 6 | no | 1 | +9 | 95.6 % | 1,064 | 1,018 | 16.7 |
| Duel Master | hibrida | Lightning | Wizardry | 6 | no | 1 | +11 | 95.5 % | 1,135 | 1,083 | 15.7 |
| Duel Master | hibrida | Lightning | Wizardry | 6 | no | 1 | +13 | 95.3 % | 1,246 | 1,187 | 14.3 |
| Duel Master | hibrida | Fire Ball | Wizardry | 6 | no | 1 | +6 | 95.5 % | 959 | 915 | 18.6 |
| Duel Master | hibrida | Fire Ball | Wizardry | 6 | no | 1 | +9 | 95.5 % | 1,030 | 984 | 17.3 |
| Duel Master | hibrida | Fire Ball | Wizardry | 6 | no | 1 | +11 | 95.5 % | 1,101 | 1,051 | 16.2 |
| Duel Master | hibrida | Fire Ball | Wizardry | 6 | no | 1 | +13 | 95.8 % | 1,203 | 1,153 | 14.7 |
| Duel Master | hibrida | Flame | Wizardry | 6 | sí | 1 | +6 | 95.4 % | 1,022 | 975 | 17.4 |
| Duel Master | hibrida | Flame | Wizardry | 6 | sí | 1 | +9 | 95.7 % | 1,093 | 1,047 | 16.2 |
| Duel Master | hibrida | Flame | Wizardry | 6 | sí | 1 | +11 | 95.7 % | 1,161 | 1,111 | 15.3 |
| Duel Master | hibrida | Flame | Wizardry | 6 | sí | 1 | +13 | 95.7 % | 1,279 | 1,224 | 13.9 |
| Duel Master | hibrida | Ice | Wizardry | 6 | no | 1 | +6 | 95.4 % | 970 | 925 | 18.4 |
| Duel Master | hibrida | Ice | Wizardry | 6 | no | 1 | +9 | 95.5 % | 1,036 | 989 | 17.2 |
| Duel Master | hibrida | Ice | Wizardry | 6 | no | 1 | +11 | 95.8 % | 1,112 | 1,065 | 16.0 |
| Duel Master | hibrida | Ice | Wizardry | 6 | no | 1 | +13 | 95.4 % | 1,215 | 1,160 | 14.7 |
| Duel Master | hibrida | Twister | Wizardry | 6 | sí | 1 | +6 | 95.4 % | 1,051 | 1,003 | 17.0 |
| Duel Master | hibrida | Twister | Wizardry | 6 | sí | 1 | +9 | 95.5 % | 1,125 | 1,074 | 15.8 |
| Duel Master | hibrida | Twister | Wizardry | 6 | sí | 1 | +11 | 95.7 % | 1,197 | 1,146 | 14.8 |
| Duel Master | hibrida | Twister | Wizardry | 6 | sí | 1 | +13 | 95.6 % | 1,319 | 1,261 | 13.5 |
| Duel Master | hibrida | Evil Spirit | Wizardry | 7 | sí | 1 | +6 | 95.5 % | 1,087 | 1,039 | 16.4 |
| Duel Master | hibrida | Evil Spirit | Wizardry | 7 | sí | 1 | +9 | 95.6 % | 1,165 | 1,113 | 15.3 |
| Duel Master | hibrida | Evil Spirit | Wizardry | 7 | sí | 1 | +11 | 95.6 % | 1,237 | 1,183 | 14.4 |
| Duel Master | hibrida | Evil Spirit | Wizardry | 7 | sí | 1 | +13 | 95.7 % | 1,355 | 1,297 | 13.1 |
| Duel Master | hibrida | Hellfire | Wizardry | 4 | sí | 1 | +6 | 95.6 % | 1,342 | 1,283 | 13.2 |
| Duel Master | hibrida | Hellfire | Wizardry | 4 | sí | 1 | +9 | 95.7 % | 1,423 | 1,362 | 12.5 |
| Duel Master | hibrida | Hellfire | Wizardry | 4 | sí | 1 | +11 | 95.2 % | 1,518 | 1,444 | 11.8 |
| Duel Master | hibrida | Hellfire | Wizardry | 4 | sí | 1 | +13 | 95.3 % | 1,656 | 1,579 | 10.8 |
| Duel Master | hibrida | Power Wave | Wizardry | 6 | no | 1 | +6 | 95.6 % | 984 | 941 | 18.1 |
| Duel Master | hibrida | Power Wave | Wizardry | 6 | no | 1 | +9 | 95.8 % | 1,053 | 1,008 | 16.9 |
| Duel Master | hibrida | Power Wave | Wizardry | 6 | no | 1 | +11 | 95.5 % | 1,123 | 1,073 | 15.9 |
| Duel Master | hibrida | Power Wave | Wizardry | 6 | no | 1 | +13 | 95.8 % | 1,236 | 1,184 | 14.4 |
| Duel Master | hibrida | Aqua Beam | Wizardry | 6 | sí | 1 | +6 | 95.8 % | 1,206 | 1,155 | 14.7 |
| Duel Master | hibrida | Aqua Beam | Wizardry | 6 | sí | 1 | +9 | 95.7 % | 1,291 | 1,235 | 13.8 |
| Duel Master | hibrida | Aqua Beam | Wizardry | 6 | sí | 1 | +11 | 95.4 % | 1,372 | 1,309 | 13.0 |
| Duel Master | hibrida | Aqua Beam | Wizardry | 6 | sí | 1 | +13 | 95.3 % | 1,493 | 1,423 | 11.9 |
| Duel Master | hibrida | Cometfall | Wizardry | 3 | sí | 1 | +6 | 95.7 % | 1,173 | 1,122 | 15.2 |
| Duel Master | hibrida | Cometfall | Wizardry | 3 | sí | 1 | +9 | 95.5 % | 1,253 | 1,197 | 14.2 |
| Duel Master | hibrida | Cometfall | Wizardry | 3 | sí | 1 | +11 | 95.6 % | 1,332 | 1,274 | 13.3 |
| Duel Master | hibrida | Cometfall | Wizardry | 3 | sí | 1 | +13 | 95.6 % | 1,454 | 1,390 | 12.2 |
| Duel Master | hibrida | Inferno | Wizardry | 4 | sí | 1 | +6 | 95.5 % | 1,276 | 1,219 | 13.9 |
| Duel Master | hibrida | Inferno | Wizardry | 4 | sí | 1 | +9 | 95.7 % | 1,359 | 1,301 | 13.1 |
| Duel Master | hibrida | Inferno | Wizardry | 4 | sí | 1 | +11 | 95.5 % | 1,444 | 1,378 | 12.3 |
| Duel Master | hibrida | Inferno | Wizardry | 4 | sí | 1 | +13 | 95.6 % | 1,577 | 1,508 | 11.3 |
| Duel Master | hibrida | Energy Ball | Wizardry | 6 | no | 1 | +6 | 95.4 % | 950 | 906 | 18.8 |
| Duel Master | hibrida | Energy Ball | Wizardry | 6 | no | 1 | +9 | 95.3 % | 1,007 | 960 | 17.7 |
| Duel Master | hibrida | Energy Ball | Wizardry | 6 | no | 1 | +11 | 95.4 % | 1,083 | 1,033 | 16.5 |
| Duel Master | hibrida | Energy Ball | Wizardry | 6 | no | 1 | +13 | 95.6 % | 1,187 | 1,135 | 15.0 |
| Duel Master | hibrida | Falling Slash | Physical | 3 | no | 1 | +6 | 95.6 % | 2,091 | 1,998 | 8.5 |
| Duel Master | hibrida | Falling Slash | Physical | 3 | no | 1 | +9 | 95.6 % | 2,195 | 2,098 | 8.1 |
| Duel Master | hibrida | Falling Slash | Physical | 3 | no | 1 | +11 | 95.2 % | 2,296 | 2,186 | 7.8 |
| Duel Master | hibrida | Falling Slash | Physical | 3 | no | 1 | +13 | 95.8 % | 2,458 | 2,353 | 7.2 |
| Duel Master | hibrida | Lunge | Physical | 2 | no | 1 | +6 | 95.5 % | 2,093 | 1,999 | 8.5 |
| Duel Master | hibrida | Lunge | Physical | 2 | no | 1 | +9 | 95.7 % | 2,189 | 2,094 | 8.1 |
| Duel Master | hibrida | Lunge | Physical | 2 | no | 1 | +11 | 95.4 % | 2,297 | 2,191 | 7.8 |
| Duel Master | hibrida | Lunge | Physical | 2 | no | 1 | +13 | 95.5 % | 2,457 | 2,346 | 7.2 |
| Duel Master | hibrida | Uppercut | Physical | 2 | no | 1 | +6 | 95.4 % | 2,094 | 1,997 | 8.5 |
| Duel Master | hibrida | Uppercut | Physical | 2 | no | 1 | +9 | 95.5 % | 2,188 | 2,089 | 8.1 |
| Duel Master | hibrida | Uppercut | Physical | 2 | no | 1 | +11 | 95.5 % | 2,299 | 2,196 | 7.7 |
| Duel Master | hibrida | Uppercut | Physical | 2 | no | 1 | +13 | 95.7 % | 2,460 | 2,354 | 7.2 |
| Duel Master | hibrida | Cyclone | Physical | 2 | no | 1 | +6 | 95.4 % | 2,093 | 1,996 | 8.5 |
| Duel Master | hibrida | Cyclone | Physical | 2 | no | 1 | +9 | 95.7 % | 2,188 | 2,094 | 8.1 |
| Duel Master | hibrida | Cyclone | Physical | 2 | no | 1 | +11 | 95.7 % | 2,296 | 2,196 | 7.7 |
| Duel Master | hibrida | Cyclone | Physical | 2 | no | 1 | +13 | 95.4 % | 2,457 | 2,344 | 7.3 |
| Duel Master | hibrida | Slash | Physical | 2 | no | 1 | +6 | 95.5 % | 2,091 | 1,997 | 8.5 |
| Duel Master | hibrida | Slash | Physical | 2 | no | 1 | +9 | 95.4 % | 2,190 | 2,090 | 8.1 |
| Duel Master | hibrida | Slash | Physical | 2 | no | 1 | +11 | 95.7 % | 2,301 | 2,202 | 7.7 |
| Duel Master | hibrida | Slash | Physical | 2 | no | 1 | +13 | 95.5 % | 2,455 | 2,345 | 7.3 |
| Duel Master | hibrida | Twisting Slash | Physical | 2 | sí | 1 | +6 | 95.6 % | 2,090 | 1,999 | 8.5 |
| Duel Master | hibrida | Twisting Slash | Physical | 2 | sí | 1 | +9 | 95.4 % | 2,190 | 2,089 | 8.1 |
| Duel Master | hibrida | Twisting Slash | Physical | 2 | sí | 1 | +11 | 95.4 % | 2,300 | 2,195 | 7.7 |
| Duel Master | hibrida | Twisting Slash | Physical | 2 | sí | 1 | +13 | 95.2 % | 2,460 | 2,343 | 7.3 |
| Duel Master | hibrida | Impale | Physical | 3 | no | 1 | +6 | 95.6 % | 2,136 | 2,042 | 8.3 |
| Duel Master | hibrida | Impale | Physical | 3 | no | 1 | +9 | 95.2 % | 2,236 | 2,129 | 8.0 |
| Duel Master | hibrida | Impale | Physical | 3 | no | 1 | +11 | 95.6 % | 2,343 | 2,241 | 7.6 |
| Duel Master | hibrida | Impale | Physical | 3 | no | 1 | +13 | 95.7 % | 2,509 | 2,400 | 7.1 |
| Duel Master | hibrida | Fire Slash | Physical | 2 | sí | 1 | +6 | 95.7 % | 2,335 | 2,235 | 7.6 |
| Duel Master | hibrida | Fire Slash | Physical | 2 | sí | 1 | +9 | 95.7 % | 2,435 | 2,330 | 7.3 |
| Duel Master | hibrida | Fire Slash | Physical | 2 | sí | 1 | +11 | 95.6 % | 2,556 | 2,443 | 7.0 |
| Duel Master | hibrida | Fire Slash | Physical | 2 | sí | 1 | +13 | 95.5 % | 2,725 | 2,602 | 6.5 |
| Duel Master | hibrida | Power Slash | Physical | 5 | sí | 1 | +6 | 95.8 % | 2,092 | 2,004 | 8.5 |
| Duel Master | hibrida | Power Slash | Physical | 5 | sí | 1 | +9 | 95.7 % | 2,191 | 2,097 | 8.1 |
| Duel Master | hibrida | Power Slash | Physical | 5 | sí | 1 | +11 | 95.2 % | 2,298 | 2,188 | 7.8 |
| Duel Master | hibrida | Power Slash | Physical | 5 | sí | 1 | +13 | 95.5 % | 2,459 | 2,348 | 7.2 |
| Duel Master | hibrida | Spiral Slash | Physical | 5 | no | 1 | +6 | 95.5 % | 2,315 | 2,210 | 7.7 |
| Duel Master | hibrida | Spiral Slash | Physical | 5 | no | 1 | +9 | 95.4 % | 2,423 | 2,311 | 7.4 |
| Duel Master | hibrida | Spiral Slash | Physical | 5 | no | 1 | +11 | 95.8 % | 2,536 | 2,429 | 7.0 |
| Duel Master | hibrida | Spiral Slash | Physical | 5 | no | 1 | +13 | 95.6 % | 2,711 | 2,592 | 6.6 |
| Duel Master | hibrida | Mana Rays | Wizardry | 6 | no | 1 | +6 | 95.8 % | 1,222 | 1,171 | 14.5 |
| Duel Master | hibrida | Mana Rays | Wizardry | 6 | no | 1 | +9 | 95.3 % | 1,303 | 1,242 | 13.7 |
| Duel Master | hibrida | Mana Rays | Wizardry | 6 | no | 1 | +11 | 95.6 % | 1,387 | 1,326 | 12.8 |
| Duel Master | hibrida | Mana Rays | Wizardry | 6 | no | 1 | +13 | 95.5 % | 1,516 | 1,448 | 11.7 |
| Duel Master | hibrida | Flame Strike | Physical | 3 | sí | 1 | +6 | 95.4 % | 2,510 | 2,395 | 7.1 |
| Duel Master | hibrida | Flame Strike | Physical | 3 | sí | 1 | +9 | 95.6 % | 2,625 | 2,510 | 6.8 |
| Duel Master | hibrida | Flame Strike | Physical | 3 | sí | 1 | +11 | 95.7 % | 2,744 | 2,626 | 6.5 |
| Duel Master | hibrida | Flame Strike | Physical | 3 | sí | 1 | +13 | 95.7 % | 2,923 | 2,797 | 6.1 |
| Duel Master | hibrida | Gigantic Storm | Wizardry | 6 | sí | 1 | +6 | 95.5 % | 1,308 | 1,249 | 13.6 |
| Duel Master | hibrida | Gigantic Storm | Wizardry | 6 | sí | 1 | +9 | 95.5 % | 1,390 | 1,327 | 12.8 |
| Duel Master | hibrida | Gigantic Storm | Wizardry | 6 | sí | 1 | +11 | 95.4 % | 1,481 | 1,414 | 12.0 |
| Duel Master | hibrida | Gigantic Storm | Wizardry | 6 | sí | 1 | +13 | 95.6 % | 1,612 | 1,540 | 11.0 |
| Duel Master | hibrida | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +6 | 95.3 % | 1,410 | 1,344 | 12.6 |
| Duel Master | hibrida | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +9 | 95.5 % | 1,497 | 1,430 | 11.9 |
| Duel Master | hibrida | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +11 | 95.6 % | 1,597 | 1,528 | 11.1 |
| Duel Master | hibrida | Doppelganger Self Explosion | Wizardry | 3 | no | 1 | +13 | 95.3 % | 1,735 | 1,653 | 10.3 |
| Fist Master | energia | Falling Slash | Physical | 3 | no | 1 | +6 | 93.8 % | 1,972 | 1,849 | 9.2 |
| Fist Master | energia | Falling Slash | Physical | 3 | no | 1 | +9 | 93.8 % | 2,081 | 1,951 | 8.7 |
| Fist Master | energia | Falling Slash | Physical | 3 | no | 1 | +11 | 93.3 % | 2,200 | 2,053 | 8.3 |
| Fist Master | energia | Falling Slash | Physical | 3 | no | 1 | +13 | 93.7 % | 2,379 | 2,229 | 7.6 |
| Fist Master | energia | Killing Blow | Physical | 2 | no | 4 | +6 | 93.5 % | 881 | 3,296 | 5.2 |
| Fist Master | energia | Killing Blow | Physical | 2 | no | 4 | +9 | 93.4 % | 931 | 3,479 | 4.9 |
| Fist Master | energia | Killing Blow | Physical | 2 | no | 4 | +11 | 93.3 % | 984 | 3,674 | 4.6 |
| Fist Master | energia | Killing Blow | Physical | 2 | no | 4 | +13 | 93.6 % | 1,063 | 3,980 | 4.3 |
| Fist Master | energia | Beast Uppercut | Physical | 2 | no | 2 | +6 | 93.6 % | 882 | 1,650 | 10.3 |
| Fist Master | energia | Beast Uppercut | Physical | 2 | no | 2 | +9 | 93.6 % | 931 | 1,743 | 9.8 |
| Fist Master | energia | Beast Uppercut | Physical | 2 | no | 2 | +11 | 93.2 % | 983 | 1,833 | 9.3 |
| Fist Master | energia | Beast Uppercut | Physical | 2 | no | 2 | +13 | 93.5 % | 1,063 | 1,989 | 8.5 |
| Fist Master | energia | Chain Drive | Physical | 4 | no | 4 | +6 | 93.6 % | 883 | 3,304 | 5.1 |
| Fist Master | energia | Chain Drive | Physical | 4 | no | 4 | +9 | 93.2 % | 932 | 3,473 | 4.9 |
| Fist Master | energia | Chain Drive | Physical | 4 | no | 4 | +11 | 93.6 % | 984 | 3,688 | 4.6 |
| Fist Master | energia | Chain Drive | Physical | 4 | no | 4 | +13 | 93.3 % | 1,064 | 3,969 | 4.3 |
| Fist Master | energia | Dark Side | Physical | 4 | no | 1 | +6 | 93.3 % | 2,717 | 2,536 | 6.7 |
| Fist Master | energia | Dark Side | Physical | 4 | no | 1 | +9 | 93.6 % | 2,865 | 2,682 | 6.3 |
| Fist Master | energia | Dark Side | Physical | 4 | no | 1 | +11 | 93.3 % | 3,030 | 2,826 | 6.0 |
| Fist Master | energia | Dark Side | Physical | 4 | no | 1 | +13 | 93.5 % | 3,272 | 3,059 | 5.6 |
| Fist Master | energia | Dragon Roar | Physical | 3 | sí | 4 | +6 | 93.4 % | 1,973 | 7,375 | 2.3 |
| Fist Master | energia | Dragon Roar | Physical | 3 | sí | 4 | +9 | 93.4 % | 2,079 | 7,770 | 2.2 |
| Fist Master | energia | Dragon Roar | Physical | 3 | sí | 4 | +11 | 93.7 % | 2,201 | 8,251 | 2.1 |
| Fist Master | energia | Dragon Roar | Physical | 3 | sí | 4 | +13 | 93.8 % | 2,377 | 8,915 | 1.9 |
| Fist Master | energia | Dragon Slasher | Physical | 4 | no | 1 | +6 | 93.7 % | 5,916 | 5,544 | 3.1 |
| Fist Master | energia | Dragon Slasher | Physical | 4 | no | 1 | +9 | 93.5 % | 6,239 | 5,834 | 2.9 |
| Fist Master | energia | Dragon Slasher | Physical | 4 | no | 1 | +11 | 93.5 % | 6,606 | 6,177 | 2.8 |
| Fist Master | energia | Dragon Slasher | Physical | 4 | no | 1 | +13 | 93.6 % | 7,123 | 6,668 | 2.5 |
| Fist Master | energia | Charge | Physical | 4 | no | 1 | +6 | 93.4 % | 1,048 | 979 | 17.4 |
| Fist Master | energia | Charge | Physical | 4 | no | 1 | +9 | 93.4 % | 1,102 | 1,029 | 16.5 |
| Fist Master | energia | Charge | Physical | 4 | no | 1 | +11 | 93.3 % | 1,162 | 1,084 | 15.7 |
| Fist Master | energia | Charge | Physical | 4 | no | 1 | +13 | 93.6 % | 1,247 | 1,167 | 14.6 |
| Fist Master | energia | Phoenix Shot | Physical | 4 | sí | 4 | +6 | 93.4 % | 883 | 3,298 | 5.2 |
| Fist Master | energia | Phoenix Shot | Physical | 4 | sí | 4 | +9 | 93.7 % | 931 | 3,490 | 4.9 |
| Fist Master | energia | Phoenix Shot | Physical | 4 | sí | 4 | +11 | 93.7 % | 984 | 3,687 | 4.6 |
| Fist Master | energia | Phoenix Shot | Physical | 4 | sí | 4 | +13 | 93.8 % | 1,064 | 3,990 | 4.3 |
| Fist Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +6 | 94.4 % | 2,352 | 2,221 | 7.7 |
| Fist Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +9 | 94.2 % | 2,460 | 2,318 | 7.3 |
| Fist Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +11 | 94.6 % | 2,580 | 2,441 | 7.0 |
| Fist Master | fuerza | Falling Slash | Physical | 3 | no | 1 | +13 | 94.5 % | 2,751 | 2,600 | 6.5 |
| Fist Master | fuerza | Killing Blow | Physical | 2 | no | 4 | +6 | 94.4 % | 1,440 | 5,436 | 3.1 |
| Fist Master | fuerza | Killing Blow | Physical | 2 | no | 4 | +9 | 94.3 % | 1,509 | 5,691 | 3.0 |
| Fist Master | fuerza | Killing Blow | Physical | 2 | no | 4 | +11 | 94.4 % | 1,580 | 5,966 | 2.8 |
| Fist Master | fuerza | Killing Blow | Physical | 2 | no | 4 | +13 | 94.2 % | 1,686 | 6,354 | 2.7 |
| Fist Master | fuerza | Beast Uppercut | Physical | 2 | no | 2 | +6 | 94.5 % | 1,442 | 2,724 | 6.2 |
| Fist Master | fuerza | Beast Uppercut | Physical | 2 | no | 2 | +9 | 94.4 % | 1,508 | 2,847 | 6.0 |
| Fist Master | fuerza | Beast Uppercut | Physical | 2 | no | 2 | +11 | 94.4 % | 1,578 | 2,980 | 5.7 |
| Fist Master | fuerza | Beast Uppercut | Physical | 2 | no | 2 | +13 | 94.4 % | 1,684 | 3,178 | 5.3 |
| Fist Master | fuerza | Chain Drive | Physical | 4 | no | 4 | +6 | 94.1 % | 1,443 | 5,427 | 3.1 |
| Fist Master | fuerza | Chain Drive | Physical | 4 | no | 4 | +9 | 94.5 % | 1,509 | 5,701 | 3.0 |
| Fist Master | fuerza | Chain Drive | Physical | 4 | no | 4 | +11 | 94.1 % | 1,579 | 5,948 | 2.9 |
| Fist Master | fuerza | Chain Drive | Physical | 4 | no | 4 | +13 | 94.2 % | 1,684 | 6,343 | 2.7 |
| Fist Master | fuerza | Dark Side | Physical | 4 | no | 1 | +6 | 94.2 % | 1,828 | 1,721 | 9.9 |
| Fist Master | fuerza | Dark Side | Physical | 4 | no | 1 | +9 | 94.4 % | 1,911 | 1,805 | 9.4 |
| Fist Master | fuerza | Dark Side | Physical | 4 | no | 1 | +11 | 94.4 % | 2,005 | 1,892 | 9.0 |
| Fist Master | fuerza | Dark Side | Physical | 4 | no | 1 | +13 | 94.5 % | 2,139 | 2,022 | 8.4 |
| Fist Master | fuerza | Dragon Roar | Physical | 3 | sí | 4 | +6 | 94.5 % | 612 | 2,313 | 7.3 |
| Fist Master | fuerza | Dragon Roar | Physical | 3 | sí | 4 | +9 | 94.4 % | 640 | 2,416 | 7.0 |
| Fist Master | fuerza | Dragon Roar | Physical | 3 | sí | 4 | +11 | 94.4 % | 669 | 2,527 | 6.7 |
| Fist Master | fuerza | Dragon Roar | Physical | 3 | sí | 4 | +13 | 94.2 % | 715 | 2,693 | 6.3 |
| Fist Master | fuerza | Dragon Slasher | Physical | 4 | no | 1 | +6 | 94.6 % | 1,835 | 1,737 | 9.8 |
| Fist Master | fuerza | Dragon Slasher | Physical | 4 | no | 1 | +9 | 94.9 % | 1,922 | 1,823 | 9.3 |
| Fist Master | fuerza | Dragon Slasher | Physical | 4 | no | 1 | +11 | 94.6 % | 2,012 | 1,904 | 8.9 |
| Fist Master | fuerza | Dragon Slasher | Physical | 4 | no | 1 | +13 | 94.6 % | 2,147 | 2,030 | 8.4 |
| Fist Master | fuerza | Charge | Physical | 4 | no | 1 | +6 | 94.2 % | 1,604 | 1,511 | 11.2 |
| Fist Master | fuerza | Charge | Physical | 4 | no | 1 | +9 | 94.6 % | 1,679 | 1,588 | 10.7 |
| Fist Master | fuerza | Charge | Physical | 4 | no | 1 | +11 | 94.6 % | 1,757 | 1,663 | 10.2 |
| Fist Master | fuerza | Charge | Physical | 4 | no | 1 | +13 | 94.6 % | 1,870 | 1,769 | 9.6 |
| Fist Master | fuerza | Phoenix Shot | Physical | 4 | sí | 4 | +6 | 94.4 % | 1,440 | 5,437 | 3.1 |
| Fist Master | fuerza | Phoenix Shot | Physical | 4 | sí | 4 | +9 | 94.6 % | 1,505 | 5,696 | 3.0 |
| Fist Master | fuerza | Phoenix Shot | Physical | 4 | sí | 4 | +11 | 94.4 % | 1,579 | 5,963 | 2.9 |
| Fist Master | fuerza | Phoenix Shot | Physical | 4 | sí | 4 | +13 | 94.5 % | 1,685 | 6,367 | 2.7 |
| Fist Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +6 | 97.5 % | 986 | 961 | 17.7 |
| Fist Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +9 | 97.8 % | 1,050 | 1,027 | 16.6 |
| Fist Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +11 | 97.6 % | 1,123 | 1,096 | 15.5 |
| Fist Master | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +13 | 97.6 % | 1,228 | 1,199 | 14.2 |
| Fist Master | fuerza-agi | Killing Blow | Physical | 2 | no | 4 | +6 | 97.6 % | 603 | 2,356 | 7.2 |
| Fist Master | fuerza-agi | Killing Blow | Physical | 2 | no | 4 | +9 | 97.5 % | 643 | 2,508 | 6.8 |
| Fist Master | fuerza-agi | Killing Blow | Physical | 2 | no | 4 | +11 | 97.4 % | 688 | 2,682 | 6.3 |
| Fist Master | fuerza-agi | Killing Blow | Physical | 2 | no | 4 | +13 | 97.7 % | 752 | 2,940 | 5.8 |
| Fist Master | fuerza-agi | Beast Uppercut | Physical | 2 | no | 2 | +6 | 97.6 % | 603 | 1,178 | 14.4 |
| Fist Master | fuerza-agi | Beast Uppercut | Physical | 2 | no | 2 | +9 | 97.6 % | 644 | 1,257 | 13.5 |
| Fist Master | fuerza-agi | Beast Uppercut | Physical | 2 | no | 2 | +11 | 97.5 % | 688 | 1,341 | 12.7 |
| Fist Master | fuerza-agi | Beast Uppercut | Physical | 2 | no | 2 | +13 | 97.6 % | 751 | 1,466 | 11.6 |
| Fist Master | fuerza-agi | Chain Drive | Physical | 4 | no | 4 | +6 | 97.7 % | 603 | 2,354 | 7.2 |
| Fist Master | fuerza-agi | Chain Drive | Physical | 4 | no | 4 | +9 | 97.7 % | 643 | 2,513 | 6.8 |
| Fist Master | fuerza-agi | Chain Drive | Physical | 4 | no | 4 | +11 | 97.7 % | 687 | 2,685 | 6.3 |
| Fist Master | fuerza-agi | Chain Drive | Physical | 4 | no | 4 | +13 | 97.8 % | 751 | 2,938 | 5.8 |
| Fist Master | fuerza-agi | Dark Side | Physical | 4 | no | 1 | +6 | 97.7 % | 2,810 | 2,744 | 6.2 |
| Fist Master | fuerza-agi | Dark Side | Physical | 4 | no | 1 | +9 | 97.5 % | 2,998 | 2,923 | 5.8 |
| Fist Master | fuerza-agi | Dark Side | Physical | 4 | no | 1 | +11 | 97.7 % | 3,205 | 3,132 | 5.4 |
| Fist Master | fuerza-agi | Dark Side | Physical | 4 | no | 1 | +13 | 97.3 % | 3,506 | 3,412 | 5.0 |
| Fist Master | fuerza-agi | Dragon Roar | Physical | 3 | sí | 4 | +6 | 97.7 % | 255 | 998 | 17.0 |
| Fist Master | fuerza-agi | Dragon Roar | Physical | 3 | sí | 4 | +9 | 97.6 % | 273 | 1,067 | 15.9 |
| Fist Master | fuerza-agi | Dragon Roar | Physical | 3 | sí | 4 | +11 | 97.6 % | 292 | 1,139 | 14.9 |
| Fist Master | fuerza-agi | Dragon Roar | Physical | 3 | sí | 4 | +13 | 97.7 % | 319 | 1,246 | 13.6 |
| Fist Master | fuerza-agi | Dragon Slasher | Physical | 4 | no | 1 | +6 | 97.8 % | 767 | 751 | 22.6 |
| Fist Master | fuerza-agi | Dragon Slasher | Physical | 4 | no | 1 | +9 | 97.6 % | 820 | 800 | 21.2 |
| Fist Master | fuerza-agi | Dragon Slasher | Physical | 4 | no | 1 | +11 | 97.7 % | 875 | 855 | 19.9 |
| Fist Master | fuerza-agi | Dragon Slasher | Physical | 4 | no | 1 | +13 | 97.6 % | 958 | 934 | 18.2 |
| Fist Master | fuerza-agi | Charge | Physical | 4 | no | 1 | +6 | 97.5 % | 768 | 749 | 22.7 |
| Fist Master | fuerza-agi | Charge | Physical | 4 | no | 1 | +9 | 97.5 % | 813 | 792 | 21.5 |
| Fist Master | fuerza-agi | Charge | Physical | 4 | no | 1 | +11 | 97.4 % | 863 | 841 | 20.2 |
| Fist Master | fuerza-agi | Charge | Physical | 4 | no | 1 | +13 | 97.4 % | 936 | 912 | 18.6 |
| Fist Master | fuerza-agi | Phoenix Shot | Physical | 4 | sí | 4 | +6 | 97.6 % | 603 | 2,353 | 7.2 |
| Fist Master | fuerza-agi | Phoenix Shot | Physical | 4 | sí | 4 | +9 | 97.7 % | 643 | 2,513 | 6.8 |
| Fist Master | fuerza-agi | Phoenix Shot | Physical | 4 | sí | 4 | +11 | 97.4 % | 687 | 2,677 | 6.3 |
| Fist Master | fuerza-agi | Phoenix Shot | Physical | 4 | sí | 4 | +13 | 97.6 % | 752 | 2,937 | 5.8 |
| Fist Master | vitalidad | Falling Slash | Physical | 3 | no | 1 | +6 | 91.5 % | 1,072 | 981 | 17.3 |
| Fist Master | vitalidad | Falling Slash | Physical | 3 | no | 1 | +9 | 91.3 % | 1,141 | 1,042 | 16.3 |
| Fist Master | vitalidad | Falling Slash | Physical | 3 | no | 1 | +11 | 91.9 % | 1,212 | 1,114 | 15.3 |
| Fist Master | vitalidad | Falling Slash | Physical | 3 | no | 1 | +13 | 91.8 % | 1,324 | 1,215 | 14.0 |
| Fist Master | vitalidad | Killing Blow | Physical | 2 | no | 4 | +6 | 91.8 % | 3,623 | 13,305 | 1.3 |
| Fist Master | vitalidad | Killing Blow | Physical | 2 | no | 4 | +9 | 91.6 % | 3,856 | 14,121 | 1.2 |
| Fist Master | vitalidad | Killing Blow | Physical | 2 | no | 4 | +11 | 91.8 % | 4,106 | 15,081 | 1.1 |
| Fist Master | vitalidad | Killing Blow | Physical | 2 | no | 4 | +13 | 91.2 % | 4,481 | 16,340 | 1.0 |
| Fist Master | vitalidad | Beast Uppercut | Physical | 2 | no | 2 | +6 | 91.8 % | 3,622 | 6,649 | 2.6 |
| Fist Master | vitalidad | Beast Uppercut | Physical | 2 | no | 2 | +9 | 91.4 % | 3,856 | 7,049 | 2.4 |
| Fist Master | vitalidad | Beast Uppercut | Physical | 2 | no | 2 | +11 | 91.7 % | 4,105 | 7,528 | 2.3 |
| Fist Master | vitalidad | Beast Uppercut | Physical | 2 | no | 2 | +13 | 91.8 % | 4,477 | 8,223 | 2.1 |
| Fist Master | vitalidad | Chain Drive | Physical | 4 | no | 4 | +6 | 91.6 % | 3,621 | 13,267 | 1.3 |
| Fist Master | vitalidad | Chain Drive | Physical | 4 | no | 4 | +9 | 91.6 % | 3,853 | 14,113 | 1.2 |
| Fist Master | vitalidad | Chain Drive | Physical | 4 | no | 4 | +11 | 91.3 % | 4,103 | 14,987 | 1.1 |
| Fist Master | vitalidad | Chain Drive | Physical | 4 | no | 4 | +13 | 91.0 % | 4,481 | 16,318 | 1.0 |
| Fist Master | vitalidad | Dark Side | Physical | 4 | no | 1 | +6 | 91.5 % | 831 | 760 | 22.4 |
| Fist Master | vitalidad | Dark Side | Physical | 4 | no | 1 | +9 | 91.5 % | 885 | 810 | 21.0 |
| Fist Master | vitalidad | Dark Side | Physical | 4 | no | 1 | +11 | 91.9 % | 942 | 866 | 19.6 |
| Fist Master | vitalidad | Dark Side | Physical | 4 | no | 1 | +13 | 91.3 % | 1,029 | 939 | 18.1 |
| Fist Master | vitalidad | Dragon Roar | Physical | 3 | sí | 4 | +6 | 91.7 % | 278 | 1,020 | 16.7 |
| Fist Master | vitalidad | Dragon Roar | Physical | 3 | sí | 4 | +9 | 91.6 % | 296 | 1,086 | 15.7 |
| Fist Master | vitalidad | Dragon Roar | Physical | 3 | sí | 4 | +11 | 91.5 % | 315 | 1,153 | 14.7 |
| Fist Master | vitalidad | Dragon Roar | Physical | 3 | sí | 4 | +13 | 91.4 % | 344 | 1,257 | 13.5 |
| Fist Master | vitalidad | Dragon Slasher | Physical | 4 | no | 1 | +6 | 91.7 % | 834 | 766 | 22.2 |
| Fist Master | vitalidad | Dragon Slasher | Physical | 4 | no | 1 | +9 | 91.7 % | 889 | 815 | 20.9 |
| Fist Master | vitalidad | Dragon Slasher | Physical | 4 | no | 1 | +11 | 91.6 % | 946 | 867 | 19.6 |
| Fist Master | vitalidad | Dragon Slasher | Physical | 4 | no | 1 | +13 | 91.6 % | 1,033 | 946 | 18.0 |
| Fist Master | vitalidad | Charge | Physical | 4 | no | 1 | +6 | 91.7 % | 4,540 | 4,164 | 4.1 |
| Fist Master | vitalidad | Charge | Physical | 4 | no | 1 | +9 | 91.5 % | 4,793 | 4,384 | 3.9 |
| Fist Master | vitalidad | Charge | Physical | 4 | no | 1 | +11 | 91.6 % | 5,073 | 4,645 | 3.7 |
| Fist Master | vitalidad | Charge | Physical | 4 | no | 1 | +13 | 91.4 % | 5,501 | 5,025 | 3.4 |
| Fist Master | vitalidad | Phoenix Shot | Physical | 4 | sí | 4 | +6 | 91.7 % | 3,625 | 13,298 | 1.3 |
| Fist Master | vitalidad | Phoenix Shot | Physical | 4 | sí | 4 | +9 | 91.5 % | 3,855 | 14,116 | 1.2 |
| Fist Master | vitalidad | Phoenix Shot | Physical | 4 | sí | 4 | +11 | 91.6 % | 4,107 | 15,051 | 1.1 |
| Fist Master | vitalidad | Phoenix Shot | Physical | 4 | sí | 4 | +13 | 91.5 % | 4,479 | 16,395 | 1.0 |
| Grand Master | energia | Poison | Wizardry | 6 | no | 1 | +6 | 94.4 % | 1,169 | 1,103 | 15.4 |
| Grand Master | energia | Poison | Wizardry | 6 | no | 1 | +9 | 94.5 % | 1,237 | 1,169 | 14.5 |
| Grand Master | energia | Poison | Wizardry | 6 | no | 1 | +11 | 94.4 % | 1,304 | 1,231 | 13.8 |
| Grand Master | energia | Poison | Wizardry | 6 | no | 1 | +13 | 94.3 % | 1,407 | 1,327 | 12.8 |
| Grand Master | energia | Meteorite | Wizardry | 6 | no | 1 | +6 | 94.7 % | 1,182 | 1,119 | 15.2 |
| Grand Master | energia | Meteorite | Wizardry | 6 | no | 1 | +9 | 94.4 % | 1,250 | 1,181 | 14.4 |
| Grand Master | energia | Meteorite | Wizardry | 6 | no | 1 | +11 | 94.1 % | 1,327 | 1,248 | 13.6 |
| Grand Master | energia | Meteorite | Wizardry | 6 | no | 1 | +13 | 94.1 % | 1,430 | 1,347 | 12.6 |
| Grand Master | energia | Lightning | Wizardry | 6 | no | 1 | +6 | 94.4 % | 1,174 | 1,108 | 15.3 |
| Grand Master | energia | Lightning | Wizardry | 6 | no | 1 | +9 | 94.4 % | 1,239 | 1,170 | 14.5 |
| Grand Master | energia | Lightning | Wizardry | 6 | no | 1 | +11 | 94.5 % | 1,315 | 1,242 | 13.7 |
| Grand Master | energia | Lightning | Wizardry | 6 | no | 1 | +13 | 94.2 % | 1,420 | 1,337 | 12.7 |
| Grand Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +6 | 94.5 % | 1,159 | 1,095 | 15.5 |
| Grand Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +9 | 94.5 % | 1,229 | 1,161 | 14.6 |
| Grand Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +11 | 94.5 % | 1,296 | 1,226 | 13.9 |
| Grand Master | energia | Fire Ball | Wizardry | 6 | no | 1 | +13 | 94.4 % | 1,407 | 1,328 | 12.8 |
| Grand Master | energia | Flame | Wizardry | 6 | sí | 1 | +6 | 94.4 % | 1,192 | 1,125 | 15.1 |
| Grand Master | energia | Flame | Wizardry | 6 | sí | 1 | +9 | 94.5 % | 1,260 | 1,191 | 14.3 |
| Grand Master | energia | Flame | Wizardry | 6 | sí | 1 | +11 | 94.9 % | 1,330 | 1,262 | 13.5 |
| Grand Master | energia | Flame | Wizardry | 6 | sí | 1 | +13 | 94.3 % | 1,433 | 1,352 | 12.6 |
| Grand Master | energia | Ice | Wizardry | 6 | no | 1 | +6 | 94.5 % | 1,163 | 1,099 | 15.5 |
| Grand Master | energia | Ice | Wizardry | 6 | no | 1 | +9 | 94.4 % | 1,228 | 1,159 | 14.7 |
| Grand Master | energia | Ice | Wizardry | 6 | no | 1 | +11 | 94.2 % | 1,299 | 1,224 | 13.9 |
| Grand Master | energia | Ice | Wizardry | 6 | no | 1 | +13 | 94.5 % | 1,406 | 1,329 | 12.8 |
| Grand Master | energia | Twister | Wizardry | 6 | sí | 1 | +6 | 94.3 % | 1,207 | 1,138 | 14.9 |
| Grand Master | energia | Twister | Wizardry | 6 | sí | 1 | +9 | 94.5 % | 1,270 | 1,200 | 14.2 |
| Grand Master | energia | Twister | Wizardry | 6 | sí | 1 | +11 | 94.5 % | 1,346 | 1,272 | 13.4 |
| Grand Master | energia | Twister | Wizardry | 6 | sí | 1 | +13 | 94.5 % | 1,458 | 1,378 | 12.3 |
| Grand Master | energia | Evil Spirit | Wizardry | 7 | sí | 1 | +6 | 94.6 % | 1,221 | 1,155 | 14.7 |
| Grand Master | energia | Evil Spirit | Wizardry | 7 | sí | 1 | +9 | 94.7 % | 1,287 | 1,218 | 14.0 |
| Grand Master | energia | Evil Spirit | Wizardry | 7 | sí | 1 | +11 | 94.4 % | 1,366 | 1,289 | 13.2 |
| Grand Master | energia | Evil Spirit | Wizardry | 7 | sí | 1 | +13 | 94.4 % | 1,480 | 1,396 | 12.2 |
| Grand Master | energia | Hellfire | Wizardry | 4 | sí | 1 | +6 | 94.7 % | 1,353 | 1,281 | 13.3 |
| Grand Master | energia | Hellfire | Wizardry | 4 | sí | 1 | +9 | 94.4 % | 1,422 | 1,343 | 12.7 |
| Grand Master | energia | Hellfire | Wizardry | 4 | sí | 1 | +11 | 94.2 % | 1,504 | 1,417 | 12.0 |
| Grand Master | energia | Hellfire | Wizardry | 4 | sí | 1 | +13 | 94.3 % | 1,624 | 1,531 | 11.1 |
| Grand Master | energia | Power Wave | Wizardry | 6 | no | 1 | +6 | 94.4 % | 1,170 | 1,104 | 15.4 |
| Grand Master | energia | Power Wave | Wizardry | 6 | no | 1 | +9 | 94.8 % | 1,238 | 1,173 | 14.5 |
| Grand Master | energia | Power Wave | Wizardry | 6 | no | 1 | +11 | 94.3 % | 1,307 | 1,233 | 13.8 |
| Grand Master | energia | Power Wave | Wizardry | 6 | no | 1 | +13 | 94.3 % | 1,411 | 1,331 | 12.8 |
| Grand Master | energia | Aqua Beam | Wizardry | 6 | sí | 1 | +6 | 94.5 % | 1,282 | 1,211 | 14.0 |
| Grand Master | energia | Aqua Beam | Wizardry | 6 | sí | 1 | +9 | 94.5 % | 1,357 | 1,282 | 13.3 |
| Grand Master | energia | Aqua Beam | Wizardry | 6 | sí | 1 | +11 | 94.4 % | 1,435 | 1,354 | 12.6 |
| Grand Master | energia | Aqua Beam | Wizardry | 6 | sí | 1 | +13 | 94.4 % | 1,551 | 1,464 | 11.6 |
| Grand Master | energia | Cometfall | Wizardry | 3 | sí | 1 | +6 | 94.4 % | 1,265 | 1,194 | 14.2 |
| Grand Master | energia | Cometfall | Wizardry | 3 | sí | 1 | +9 | 94.5 % | 1,338 | 1,265 | 13.4 |
| Grand Master | energia | Cometfall | Wizardry | 3 | sí | 1 | +11 | 94.6 % | 1,414 | 1,337 | 12.7 |
| Grand Master | energia | Cometfall | Wizardry | 3 | sí | 1 | +13 | 94.0 % | 1,522 | 1,430 | 11.9 |
| Grand Master | energia | Inferno | Wizardry | 4 | sí | 1 | +6 | 94.7 % | 1,317 | 1,248 | 13.6 |
| Grand Master | energia | Inferno | Wizardry | 4 | sí | 1 | +9 | 94.3 % | 1,395 | 1,316 | 12.9 |
| Grand Master | energia | Inferno | Wizardry | 4 | sí | 1 | +11 | 94.6 % | 1,468 | 1,388 | 12.2 |
| Grand Master | energia | Inferno | Wizardry | 4 | sí | 1 | +13 | 94.5 % | 1,586 | 1,499 | 11.3 |
| Grand Master | energia | Energy Ball | Wizardry | 6 | no | 1 | +6 | 94.6 % | 1,150 | 1,088 | 15.6 |
| Grand Master | energia | Energy Ball | Wizardry | 6 | no | 1 | +9 | 94.5 % | 1,217 | 1,149 | 14.8 |
| Grand Master | energia | Energy Ball | Wizardry | 6 | no | 1 | +11 | 94.3 % | 1,287 | 1,214 | 14.0 |
| Grand Master | energia | Energy Ball | Wizardry | 6 | no | 1 | +13 | 94.2 % | 1,390 | 1,310 | 13.0 |
| Grand Master | energia | Decay | Wizardry | 6 | sí | 1 | +6 | 94.6 % | 1,311 | 1,240 | 13.7 |
| Grand Master | energia | Decay | Wizardry | 6 | sí | 1 | +9 | 94.6 % | 1,382 | 1,308 | 13.0 |
| Grand Master | energia | Decay | Wizardry | 6 | sí | 1 | +11 | 94.5 % | 1,455 | 1,375 | 12.4 |
| Grand Master | energia | Decay | Wizardry | 6 | sí | 1 | +13 | 94.5 % | 1,574 | 1,487 | 11.4 |
| Grand Master | energia | Ice Storm | Wizardry | 6 | sí | 1 | +6 | 94.3 % | 1,286 | 1,212 | 14.0 |
| Grand Master | energia | Ice Storm | Wizardry | 6 | sí | 1 | +9 | 94.3 % | 1,353 | 1,276 | 13.3 |
| Grand Master | energia | Ice Storm | Wizardry | 6 | sí | 1 | +11 | 94.7 % | 1,433 | 1,357 | 12.5 |
| Grand Master | energia | Ice Storm | Wizardry | 6 | sí | 1 | +13 | 94.5 % | 1,545 | 1,460 | 11.6 |
| Grand Master | energia | Nova | Wizardry | 6 | no | 1 | +6 | 94.4 % | 1,293 | 1,221 | 13.9 |
| Grand Master | energia | Nova | Wizardry | 6 | no | 1 | +9 | 94.3 % | 1,368 | 1,290 | 13.2 |
| Grand Master | energia | Nova | Wizardry | 6 | no | 1 | +11 | 94.5 % | 1,449 | 1,369 | 12.4 |
| Grand Master | energia | Nova | Wizardry | 6 | no | 1 | +13 | 94.3 % | 1,564 | 1,476 | 11.5 |
| Grand Master | energia | Lance | Wizardry | 6 | no | 1 | +6 | 94.2 % | 1,300 | 1,225 | 13.9 |
| Grand Master | energia | Lance | Wizardry | 6 | no | 1 | +9 | 94.7 % | 1,374 | 1,301 | 13.1 |
| Grand Master | energia | Lance | Wizardry | 6 | no | 1 | +11 | 94.3 % | 1,445 | 1,362 | 12.5 |
| Grand Master | energia | Lance | Wizardry | 6 | no | 1 | +13 | 94.3 % | 1,569 | 1,480 | 11.5 |
| Grand Master | energia-agi | Poison | Wizardry | 6 | no | 1 | +6 | 97.8 % | 489 | 479 | 35.5 |
| Grand Master | energia-agi | Poison | Wizardry | 6 | no | 1 | +9 | 97.9 % | 522 | 511 | 33.3 |
| Grand Master | energia-agi | Poison | Wizardry | 6 | no | 1 | +11 | 97.8 % | 559 | 547 | 31.1 |
| Grand Master | energia-agi | Poison | Wizardry | 6 | no | 1 | +13 | 97.8 % | 614 | 600 | 28.3 |
| Grand Master | energia-agi | Meteorite | Wizardry | 6 | no | 1 | +6 | 98.0 % | 504 | 494 | 34.4 |
| Grand Master | energia-agi | Meteorite | Wizardry | 6 | no | 1 | +9 | 97.7 % | 538 | 526 | 32.3 |
| Grand Master | energia-agi | Meteorite | Wizardry | 6 | no | 1 | +11 | 97.7 % | 575 | 562 | 30.2 |
| Grand Master | energia-agi | Meteorite | Wizardry | 6 | no | 1 | +13 | 97.9 % | 632 | 618 | 27.5 |
| Grand Master | energia-agi | Lightning | Wizardry | 6 | no | 1 | +6 | 97.9 % | 496 | 485 | 35.0 |
| Grand Master | energia-agi | Lightning | Wizardry | 6 | no | 1 | +9 | 97.7 % | 532 | 520 | 32.7 |
| Grand Master | energia-agi | Lightning | Wizardry | 6 | no | 1 | +11 | 97.6 % | 571 | 558 | 30.5 |
| Grand Master | energia-agi | Lightning | Wizardry | 6 | no | 1 | +13 | 97.8 % | 625 | 611 | 27.8 |
| Grand Master | energia-agi | Fire Ball | Wizardry | 6 | no | 1 | +6 | 97.8 % | 481 | 470 | 36.2 |
| Grand Master | energia-agi | Fire Ball | Wizardry | 6 | no | 1 | +9 | 97.7 % | 516 | 504 | 33.7 |
| Grand Master | energia-agi | Fire Ball | Wizardry | 6 | no | 1 | +11 | 97.8 % | 553 | 541 | 31.4 |
| Grand Master | energia-agi | Fire Ball | Wizardry | 6 | no | 1 | +13 | 97.9 % | 604 | 591 | 28.7 |
| Grand Master | energia-agi | Flame | Wizardry | 6 | sí | 1 | +6 | 97.8 % | 510 | 499 | 34.0 |
| Grand Master | energia-agi | Flame | Wizardry | 6 | sí | 1 | +9 | 97.8 % | 545 | 533 | 31.9 |
| Grand Master | energia-agi | Flame | Wizardry | 6 | sí | 1 | +11 | 97.8 % | 583 | 570 | 29.8 |
| Grand Master | energia-agi | Flame | Wizardry | 6 | sí | 1 | +13 | 97.9 % | 637 | 623 | 27.3 |
| Grand Master | energia-agi | Ice | Wizardry | 6 | no | 1 | +6 | 97.9 % | 485 | 475 | 35.8 |
| Grand Master | energia-agi | Ice | Wizardry | 6 | no | 1 | +9 | 97.8 % | 520 | 509 | 33.4 |
| Grand Master | energia-agi | Ice | Wizardry | 6 | no | 1 | +11 | 97.9 % | 556 | 545 | 31.2 |
| Grand Master | energia-agi | Ice | Wizardry | 6 | no | 1 | +13 | 97.9 % | 607 | 594 | 28.6 |
| Grand Master | energia-agi | Twister | Wizardry | 6 | sí | 1 | +6 | 97.9 % | 529 | 518 | 32.8 |
| Grand Master | energia-agi | Twister | Wizardry | 6 | sí | 1 | +9 | 97.8 % | 562 | 550 | 30.9 |
| Grand Master | energia-agi | Twister | Wizardry | 6 | sí | 1 | +11 | 97.8 % | 603 | 589 | 28.8 |
| Grand Master | energia-agi | Twister | Wizardry | 6 | sí | 1 | +13 | 97.9 % | 660 | 647 | 26.3 |
| Grand Master | energia-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +6 | 97.8 % | 542 | 530 | 32.1 |
| Grand Master | energia-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +9 | 97.8 % | 583 | 570 | 29.8 |
| Grand Master | energia-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +11 | 97.7 % | 619 | 604 | 28.1 |
| Grand Master | energia-agi | Evil Spirit | Wizardry | 7 | sí | 1 | +13 | 97.9 % | 679 | 665 | 25.6 |
| Grand Master | energia-agi | Hellfire | Wizardry | 4 | sí | 1 | +6 | 98.0 % | 673 | 659 | 25.8 |
| Grand Master | energia-agi | Hellfire | Wizardry | 4 | sí | 1 | +9 | 97.8 % | 716 | 700 | 24.3 |
| Grand Master | energia-agi | Hellfire | Wizardry | 4 | sí | 1 | +11 | 97.9 % | 760 | 744 | 22.8 |
| Grand Master | energia-agi | Hellfire | Wizardry | 4 | sí | 1 | +13 | 97.7 % | 830 | 811 | 21.0 |
| Grand Master | energia-agi | Power Wave | Wizardry | 6 | no | 1 | +6 | 97.8 % | 494 | 483 | 35.2 |
| Grand Master | energia-agi | Power Wave | Wizardry | 6 | no | 1 | +9 | 97.8 % | 527 | 516 | 33.0 |
| Grand Master | energia-agi | Power Wave | Wizardry | 6 | no | 1 | +11 | 97.9 % | 563 | 551 | 30.8 |
| Grand Master | energia-agi | Power Wave | Wizardry | 6 | no | 1 | +13 | 97.6 % | 617 | 603 | 28.2 |
| Grand Master | energia-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +6 | 97.9 % | 603 | 591 | 28.8 |
| Grand Master | energia-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +9 | 97.7 % | 642 | 627 | 27.1 |
| Grand Master | energia-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +11 | 97.7 % | 688 | 673 | 25.3 |
| Grand Master | energia-agi | Aqua Beam | Wizardry | 6 | sí | 1 | +13 | 97.9 % | 753 | 737 | 23.1 |
| Grand Master | energia-agi | Cometfall | Wizardry | 3 | sí | 1 | +6 | 98.0 % | 585 | 574 | 29.6 |
| Grand Master | energia-agi | Cometfall | Wizardry | 3 | sí | 1 | +9 | 97.7 % | 626 | 611 | 27.8 |
| Grand Master | energia-agi | Cometfall | Wizardry | 3 | sí | 1 | +11 | 97.7 % | 668 | 652 | 26.1 |
| Grand Master | energia-agi | Cometfall | Wizardry | 3 | sí | 1 | +13 | 97.8 % | 731 | 715 | 23.8 |
| Grand Master | energia-agi | Inferno | Wizardry | 4 | sí | 1 | +6 | 97.8 % | 637 | 623 | 27.3 |
| Grand Master | energia-agi | Inferno | Wizardry | 4 | sí | 1 | +9 | 97.8 % | 679 | 664 | 25.6 |
| Grand Master | energia-agi | Inferno | Wizardry | 4 | sí | 1 | +11 | 97.7 % | 724 | 708 | 24.0 |
| Grand Master | energia-agi | Inferno | Wizardry | 4 | sí | 1 | +13 | 97.7 % | 790 | 771 | 22.0 |
| Grand Master | energia-agi | Energy Ball | Wizardry | 6 | no | 1 | +6 | 97.9 % | 475 | 465 | 36.6 |
| Grand Master | energia-agi | Energy Ball | Wizardry | 6 | no | 1 | +9 | 97.8 % | 506 | 494 | 34.4 |
| Grand Master | energia-agi | Energy Ball | Wizardry | 6 | no | 1 | +11 | 97.9 % | 543 | 532 | 32.0 |
| Grand Master | energia-agi | Energy Ball | Wizardry | 6 | no | 1 | +13 | 97.8 % | 596 | 583 | 29.2 |
| Grand Master | energia-agi | Decay | Wizardry | 6 | sí | 1 | +6 | 98.0 % | 629 | 617 | 27.6 |
| Grand Master | energia-agi | Decay | Wizardry | 6 | sí | 1 | +9 | 97.8 % | 668 | 653 | 26.0 |
| Grand Master | energia-agi | Decay | Wizardry | 6 | sí | 1 | +11 | 97.8 % | 713 | 697 | 24.4 |
| Grand Master | energia-agi | Decay | Wizardry | 6 | sí | 1 | +13 | 97.9 % | 780 | 764 | 22.3 |
| Grand Master | energia-agi | Ice Storm | Wizardry | 6 | sí | 1 | +6 | 97.8 % | 603 | 590 | 28.8 |
| Grand Master | energia-agi | Ice Storm | Wizardry | 6 | sí | 1 | +9 | 97.7 % | 644 | 629 | 27.0 |
| Grand Master | energia-agi | Ice Storm | Wizardry | 6 | sí | 1 | +11 | 97.7 % | 684 | 668 | 25.4 |
| Grand Master | energia-agi | Ice Storm | Wizardry | 6 | sí | 1 | +13 | 97.8 % | 751 | 734 | 23.1 |
| Grand Master | energia-agi | Nova | Wizardry | 6 | no | 1 | +6 | 97.8 % | 617 | 604 | 28.2 |
| Grand Master | energia-agi | Nova | Wizardry | 6 | no | 1 | +9 | 97.9 % | 655 | 641 | 26.5 |
| Grand Master | energia-agi | Nova | Wizardry | 6 | no | 1 | +11 | 97.9 % | 698 | 684 | 24.9 |
| Grand Master | energia-agi | Nova | Wizardry | 6 | no | 1 | +13 | 98.0 % | 763 | 748 | 22.7 |
| Grand Master | energia-agi | Lance | Wizardry | 6 | no | 1 | +6 | 97.9 % | 620 | 607 | 28.0 |
| Grand Master | energia-agi | Lance | Wizardry | 6 | no | 1 | +9 | 97.8 % | 661 | 646 | 26.3 |
| Grand Master | energia-agi | Lance | Wizardry | 6 | no | 1 | +11 | 97.9 % | 703 | 689 | 24.7 |
| Grand Master | energia-agi | Lance | Wizardry | 6 | no | 1 | +13 | 97.9 % | 769 | 753 | 22.6 |
| High Elf | arqueria | Triple Shot | Physical | 6 | sí | 1 | +6 | 98.4 % | 1,242 | 1,223 | 13.9 |
| High Elf | arqueria | Triple Shot | Physical | 6 | sí | 1 | +9 | 98.2 % | 1,299 | 1,275 | 13.3 |
| High Elf | arqueria | Triple Shot | Physical | 6 | sí | 1 | +11 | 98.4 % | 1,358 | 1,336 | 12.7 |
| High Elf | arqueria | Triple Shot | Physical | 6 | sí | 1 | +13 | 98.5 % | 1,448 | 1,426 | 11.9 |
| High Elf | arqueria | Starfall | Physical | 8 | no | 1 | +6 | 98.1 % | 2,847 | 2,794 | 6.1 |
| High Elf | arqueria | Starfall | Physical | 8 | no | 1 | +9 | 98.4 % | 2,970 | 2,921 | 5.8 |
| High Elf | arqueria | Starfall | Physical | 8 | no | 1 | +11 | 98.3 % | 3,102 | 3,048 | 5.6 |
| High Elf | arqueria | Starfall | Physical | 8 | no | 1 | +13 | 98.4 % | 3,302 | 3,250 | 5.2 |
| High Elf | arqueria | Ice Arrow | Physical | 8 | no | 1 | +6 | 98.4 % | 2,794 | 2,750 | 6.2 |
| High Elf | arqueria | Ice Arrow | Physical | 8 | no | 1 | +9 | 98.4 % | 2,923 | 2,875 | 5.9 |
| High Elf | arqueria | Ice Arrow | Physical | 8 | no | 1 | +11 | 98.2 % | 3,055 | 3,000 | 5.7 |
| High Elf | arqueria | Ice Arrow | Physical | 8 | no | 1 | +13 | 98.3 % | 3,243 | 3,189 | 5.3 |
| High Elf | arqueria | Penetration | Physical | 6 | sí | 1 | +6 | 98.4 % | 2,693 | 2,650 | 6.4 |
| High Elf | arqueria | Penetration | Physical | 6 | sí | 1 | +9 | 98.4 % | 2,810 | 2,765 | 6.1 |
| High Elf | arqueria | Penetration | Physical | 6 | sí | 1 | +11 | 98.2 % | 2,947 | 2,893 | 5.9 |
| High Elf | arqueria | Penetration | Physical | 6 | sí | 1 | +13 | 98.5 % | 3,139 | 3,093 | 5.5 |
| High Elf | arqueria | Multi-Shot | Physical | 6 | sí | 1 | +6 | 98.3 % | 1,292 | 1,271 | 13.4 |
| High Elf | arqueria | Multi-Shot | Physical | 6 | sí | 1 | +9 | 98.3 % | 1,349 | 1,326 | 12.8 |
| High Elf | arqueria | Multi-Shot | Physical | 6 | sí | 1 | +11 | 98.4 % | 1,412 | 1,389 | 12.2 |
| High Elf | arqueria | Multi-Shot | Physical | 6 | sí | 1 | +13 | 98.4 % | 1,503 | 1,479 | 11.5 |
| High Elf | arqueria-agi | Triple Shot | Physical | 6 | sí | 1 | +6 | 98.7 % | 1,439 | 1,421 | 12.0 |
| High Elf | arqueria-agi | Triple Shot | Physical | 6 | sí | 1 | +9 | 98.5 % | 1,501 | 1,479 | 11.5 |
| High Elf | arqueria-agi | Triple Shot | Physical | 6 | sí | 1 | +11 | 98.6 % | 1,571 | 1,549 | 11.0 |
| High Elf | arqueria-agi | Triple Shot | Physical | 6 | sí | 1 | +13 | 98.6 % | 1,665 | 1,642 | 10.4 |
| High Elf | arqueria-agi | Starfall | Physical | 8 | no | 1 | +6 | 98.6 % | 3,238 | 3,192 | 5.3 |
| High Elf | arqueria-agi | Starfall | Physical | 8 | no | 1 | +9 | 98.6 % | 3,373 | 3,325 | 5.1 |
| High Elf | arqueria-agi | Starfall | Physical | 8 | no | 1 | +11 | 98.6 % | 3,520 | 3,471 | 4.9 |
| High Elf | arqueria-agi | Starfall | Physical | 8 | no | 1 | +13 | 98.8 % | 3,727 | 3,681 | 4.6 |
| High Elf | arqueria-agi | Ice Arrow | Physical | 8 | no | 1 | +6 | 98.6 % | 3,193 | 3,148 | 5.4 |
| High Elf | arqueria-agi | Ice Arrow | Physical | 8 | no | 1 | +9 | 98.6 % | 3,322 | 3,276 | 5.2 |
| High Elf | arqueria-agi | Ice Arrow | Physical | 8 | no | 1 | +11 | 98.6 % | 3,470 | 3,422 | 5.0 |
| High Elf | arqueria-agi | Ice Arrow | Physical | 8 | no | 1 | +13 | 98.8 % | 3,682 | 3,638 | 4.7 |
| High Elf | arqueria-agi | Penetration | Physical | 6 | sí | 1 | +6 | 98.6 % | 3,085 | 3,043 | 5.6 |
| High Elf | arqueria-agi | Penetration | Physical | 6 | sí | 1 | +9 | 98.8 % | 3,225 | 3,187 | 5.3 |
| High Elf | arqueria-agi | Penetration | Physical | 6 | sí | 1 | +11 | 98.6 % | 3,357 | 3,311 | 5.1 |
| High Elf | arqueria-agi | Penetration | Physical | 6 | sí | 1 | +13 | 98.7 % | 3,571 | 3,523 | 4.8 |
| High Elf | arqueria-agi | Multi-Shot | Physical | 6 | sí | 1 | +6 | 98.7 % | 1,488 | 1,469 | 11.6 |
| High Elf | arqueria-agi | Multi-Shot | Physical | 6 | sí | 1 | +9 | 98.8 % | 1,549 | 1,529 | 11.1 |
| High Elf | arqueria-agi | Multi-Shot | Physical | 6 | sí | 1 | +11 | 98.6 % | 1,618 | 1,596 | 10.6 |
| High Elf | arqueria-agi | Multi-Shot | Physical | 6 | sí | 1 | +13 | 98.7 % | 1,722 | 1,699 | 10.0 |
| Lord Emperor | comando | Falling Slash | Physical | 3 | no | 1 | +6 | 96.0 % | 875 | 840 | 20.2 |
| Lord Emperor | comando | Falling Slash | Physical | 3 | no | 1 | +9 | 95.9 % | 937 | 899 | 18.9 |
| Lord Emperor | comando | Falling Slash | Physical | 3 | no | 1 | +11 | 96.2 % | 1,004 | 966 | 17.6 |
| Lord Emperor | comando | Falling Slash | Physical | 3 | no | 1 | +13 | 96.1 % | 1,103 | 1,060 | 16.0 |
| Lord Emperor | comando | Lunge | Physical | 2 | no | 1 | +6 | 96.1 % | 875 | 841 | 20.2 |
| Lord Emperor | comando | Lunge | Physical | 2 | no | 1 | +9 | 95.9 % | 939 | 900 | 18.9 |
| Lord Emperor | comando | Lunge | Physical | 2 | no | 1 | +11 | 96.1 % | 1,006 | 967 | 17.6 |
| Lord Emperor | comando | Lunge | Physical | 2 | no | 1 | +13 | 96.1 % | 1,106 | 1,063 | 16.0 |
| Lord Emperor | comando | Uppercut | Physical | 2 | no | 1 | +6 | 95.9 % | 876 | 841 | 20.2 |
| Lord Emperor | comando | Uppercut | Physical | 2 | no | 1 | +9 | 96.0 % | 938 | 901 | 18.9 |
| Lord Emperor | comando | Uppercut | Physical | 2 | no | 1 | +11 | 96.1 % | 1,004 | 965 | 17.6 |
| Lord Emperor | comando | Uppercut | Physical | 2 | no | 1 | +13 | 96.1 % | 1,104 | 1,061 | 16.0 |
| Lord Emperor | comando | Cyclone | Physical | 2 | no | 1 | +6 | 96.4 % | 875 | 844 | 20.1 |
| Lord Emperor | comando | Cyclone | Physical | 2 | no | 1 | +9 | 95.9 % | 938 | 900 | 18.9 |
| Lord Emperor | comando | Cyclone | Physical | 2 | no | 1 | +11 | 96.0 % | 1,004 | 963 | 17.7 |
| Lord Emperor | comando | Cyclone | Physical | 2 | no | 1 | +13 | 96.2 % | 1,107 | 1,065 | 16.0 |
| Lord Emperor | comando | Slash | Physical | 2 | no | 1 | +6 | 95.9 % | 876 | 840 | 20.2 |
| Lord Emperor | comando | Slash | Physical | 2 | no | 1 | +9 | 96.2 % | 939 | 903 | 18.8 |
| Lord Emperor | comando | Slash | Physical | 2 | no | 1 | +11 | 95.9 % | 1,004 | 963 | 17.7 |
| Lord Emperor | comando | Slash | Physical | 2 | no | 1 | +13 | 96.0 % | 1,105 | 1,061 | 16.0 |
| Lord Emperor | comando | Force | Physical | 4 | no | 1 | +6 | 96.2 % | 1,137 | 1,094 | 15.5 |
| Lord Emperor | comando | Force | Physical | 4 | no | 1 | +9 | 95.9 % | 1,207 | 1,157 | 14.7 |
| Lord Emperor | comando | Force | Physical | 4 | no | 1 | +11 | 96.0 % | 1,286 | 1,234 | 13.8 |
| Lord Emperor | comando | Force | Physical | 4 | no | 1 | +13 | 96.1 % | 1,401 | 1,346 | 12.6 |
| Lord Emperor | comando | Fire Burst | Physical | 6 | no | 1 | +6 | 96.0 % | 1,411 | 1,354 | 12.6 |
| Lord Emperor | comando | Fire Burst | Physical | 6 | no | 1 | +9 | 96.2 % | 1,490 | 1,432 | 11.9 |
| Lord Emperor | comando | Fire Burst | Physical | 6 | no | 1 | +11 | 95.9 % | 1,574 | 1,510 | 11.3 |
| Lord Emperor | comando | Fire Burst | Physical | 6 | no | 1 | +13 | 96.1 % | 1,702 | 1,635 | 10.4 |
| Lord Emperor | comando | Earthshake | Physical | 10 | sí | 1 | +6 | 96.1 % | 3,529 | 3,389 | 5.0 |
| Lord Emperor | comando | Earthshake | Physical | 10 | sí | 1 | +9 | 95.9 % | 3,674 | 3,525 | 4.8 |
| Lord Emperor | comando | Earthshake | Physical | 10 | sí | 1 | +11 | 96.1 % | 3,828 | 3,678 | 4.6 |
| Lord Emperor | comando | Earthshake | Physical | 10 | sí | 1 | +13 | 96.1 % | 4,062 | 3,905 | 4.4 |
| Lord Emperor | comando | Electric Spike | Physical | 10 | sí | 1 | +6 | 96.2 % | 2,436 | 2,342 | 7.3 |
| Lord Emperor | comando | Electric Spike | Physical | 10 | sí | 1 | +9 | 96.0 % | 2,546 | 2,446 | 7.0 |
| Lord Emperor | comando | Electric Spike | Physical | 10 | sí | 1 | +11 | 96.2 % | 2,662 | 2,561 | 6.6 |
| Lord Emperor | comando | Electric Spike | Physical | 10 | sí | 1 | +13 | 96.2 % | 2,842 | 2,734 | 6.2 |
| Lord Emperor | comando | Force Wave | Physical | 4 | no | 1 | +6 | 96.1 % | 1,261 | 1,211 | 14.0 |
| Lord Emperor | comando | Force Wave | Physical | 4 | no | 1 | +9 | 96.0 % | 1,335 | 1,282 | 13.3 |
| Lord Emperor | comando | Force Wave | Physical | 4 | no | 1 | +11 | 96.2 % | 1,414 | 1,360 | 12.5 |
| Lord Emperor | comando | Force Wave | Physical | 4 | no | 1 | +13 | 96.2 % | 1,536 | 1,477 | 11.5 |
| Lord Emperor | comando | Fire Blast | Physical | 6 | no | 1 | +6 | 96.2 % | 1,562 | 1,502 | 11.3 |
| Lord Emperor | comando | Fire Blast | Physical | 6 | no | 1 | +9 | 96.1 % | 1,644 | 1,579 | 10.8 |
| Lord Emperor | comando | Fire Blast | Physical | 6 | no | 1 | +11 | 96.0 % | 1,735 | 1,666 | 10.2 |
| Lord Emperor | comando | Fire Blast | Physical | 6 | no | 1 | +13 | 96.1 % | 1,870 | 1,797 | 9.5 |
| Lord Emperor | comando | Fire Scream | Physical | 6 | sí | 1 | +6 | 96.0 % | 1,500 | 1,440 | 11.8 |
| Lord Emperor | comando | Fire Scream | Physical | 6 | sí | 1 | +9 | 96.2 % | 1,582 | 1,521 | 11.2 |
| Lord Emperor | comando | Fire Scream | Physical | 6 | sí | 1 | +11 | 96.3 % | 1,672 | 1,610 | 10.6 |
| Lord Emperor | comando | Fire Scream | Physical | 6 | sí | 1 | +13 | 96.0 % | 1,803 | 1,732 | 9.8 |
| Lord Emperor | comando | Explosion | Physical | 2 | no | 1 | +6 | 96.0 % | 874 | 840 | 20.2 |
| Lord Emperor | comando | Explosion | Physical | 2 | no | 1 | +9 | 96.2 % | 937 | 902 | 18.9 |
| Lord Emperor | comando | Explosion | Physical | 2 | no | 1 | +11 | 96.1 % | 1,004 | 965 | 17.6 |
| Lord Emperor | comando | Explosion | Physical | 2 | no | 1 | +13 | 96.2 % | 1,106 | 1,063 | 16.0 |
| Lord Emperor | comando | Chaotic Diseier | Physical | 6 | sí | 1 | +6 | 95.8 % | 1,314 | 1,259 | 13.5 |
| Lord Emperor | comando | Chaotic Diseier | Physical | 6 | sí | 1 | +9 | 96.1 % | 1,382 | 1,328 | 12.8 |
| Lord Emperor | comando | Chaotic Diseier | Physical | 6 | sí | 1 | +11 | 95.8 % | 1,457 | 1,396 | 12.2 |
| Lord Emperor | comando | Chaotic Diseier | Physical | 6 | sí | 1 | +13 | 95.9 % | 1,570 | 1,505 | 11.3 |
| Lord Emperor | fuerza | Falling Slash | Physical | 3 | no | 1 | +6 | 96.1 % | 1,562 | 1,501 | 11.3 |
| Lord Emperor | fuerza | Falling Slash | Physical | 3 | no | 1 | +9 | 96.1 % | 1,644 | 1,581 | 10.8 |
| Lord Emperor | fuerza | Falling Slash | Physical | 3 | no | 1 | +11 | 96.2 % | 1,735 | 1,669 | 10.2 |
| Lord Emperor | fuerza | Falling Slash | Physical | 3 | no | 1 | +13 | 96.1 % | 1,873 | 1,801 | 9.4 |
| Lord Emperor | fuerza | Lunge | Physical | 2 | no | 1 | +6 | 96.0 % | 1,561 | 1,497 | 11.4 |
| Lord Emperor | fuerza | Lunge | Physical | 2 | no | 1 | +9 | 96.2 % | 1,648 | 1,586 | 10.7 |
| Lord Emperor | fuerza | Lunge | Physical | 2 | no | 1 | +11 | 96.1 % | 1,737 | 1,670 | 10.2 |
| Lord Emperor | fuerza | Lunge | Physical | 2 | no | 1 | +13 | 96.5 % | 1,871 | 1,805 | 9.4 |
| Lord Emperor | fuerza | Uppercut | Physical | 2 | no | 1 | +6 | 96.3 % | 1,561 | 1,502 | 11.3 |
| Lord Emperor | fuerza | Uppercut | Physical | 2 | no | 1 | +9 | 95.9 % | 1,645 | 1,579 | 10.8 |
| Lord Emperor | fuerza | Uppercut | Physical | 2 | no | 1 | +11 | 96.1 % | 1,737 | 1,670 | 10.2 |
| Lord Emperor | fuerza | Uppercut | Physical | 2 | no | 1 | +13 | 96.1 % | 1,874 | 1,802 | 9.4 |
| Lord Emperor | fuerza | Cyclone | Physical | 2 | no | 1 | +6 | 96.1 % | 1,563 | 1,502 | 11.3 |
| Lord Emperor | fuerza | Cyclone | Physical | 2 | no | 1 | +9 | 96.2 % | 1,645 | 1,583 | 10.7 |
| Lord Emperor | fuerza | Cyclone | Physical | 2 | no | 1 | +11 | 96.1 % | 1,736 | 1,668 | 10.2 |
| Lord Emperor | fuerza | Cyclone | Physical | 2 | no | 1 | +13 | 96.0 % | 1,872 | 1,797 | 9.5 |
| Lord Emperor | fuerza | Slash | Physical | 2 | no | 1 | +6 | 95.9 % | 1,562 | 1,498 | 11.3 |
| Lord Emperor | fuerza | Slash | Physical | 2 | no | 1 | +9 | 96.3 % | 1,645 | 1,584 | 10.7 |
| Lord Emperor | fuerza | Slash | Physical | 2 | no | 1 | +11 | 96.1 % | 1,737 | 1,670 | 10.2 |
| Lord Emperor | fuerza | Slash | Physical | 2 | no | 1 | +13 | 96.2 % | 1,872 | 1,801 | 9.4 |
| Lord Emperor | fuerza | Force | Physical | 4 | no | 1 | +6 | 96.2 % | 1,986 | 1,910 | 8.9 |
| Lord Emperor | fuerza | Force | Physical | 4 | no | 1 | +9 | 96.2 % | 2,083 | 2,005 | 8.5 |
| Lord Emperor | fuerza | Force | Physical | 4 | no | 1 | +11 | 96.1 % | 2,188 | 2,103 | 8.1 |
| Lord Emperor | fuerza | Force | Physical | 4 | no | 1 | +13 | 95.8 % | 2,342 | 2,244 | 7.6 |
| Lord Emperor | fuerza | Fire Burst | Physical | 6 | no | 1 | +6 | 96.2 % | 2,259 | 2,172 | 7.8 |
| Lord Emperor | fuerza | Fire Burst | Physical | 6 | no | 1 | +9 | 96.2 % | 2,364 | 2,274 | 7.5 |
| Lord Emperor | fuerza | Fire Burst | Physical | 6 | no | 1 | +11 | 96.2 % | 2,477 | 2,384 | 7.1 |
| Lord Emperor | fuerza | Fire Burst | Physical | 6 | no | 1 | +13 | 96.0 % | 2,649 | 2,544 | 6.7 |
| Lord Emperor | fuerza | Earthshake | Physical | 10 | sí | 1 | +6 | 96.2 % | 3,816 | 3,671 | 4.6 |
| Lord Emperor | fuerza | Earthshake | Physical | 10 | sí | 1 | +9 | 96.4 % | 3,967 | 3,823 | 4.4 |
| Lord Emperor | fuerza | Earthshake | Physical | 10 | sí | 1 | +11 | 95.8 % | 4,134 | 3,961 | 4.3 |
| Lord Emperor | fuerza | Earthshake | Physical | 10 | sí | 1 | +13 | 96.2 % | 4,380 | 4,212 | 4.0 |
| Lord Emperor | fuerza | Electric Spike | Physical | 10 | sí | 1 | +6 | 96.1 % | 2,721 | 2,616 | 6.5 |
| Lord Emperor | fuerza | Electric Spike | Physical | 10 | sí | 1 | +9 | 96.1 % | 2,840 | 2,729 | 6.2 |
| Lord Emperor | fuerza | Electric Spike | Physical | 10 | sí | 1 | +11 | 96.0 % | 2,970 | 2,850 | 6.0 |
| Lord Emperor | fuerza | Electric Spike | Physical | 10 | sí | 1 | +13 | 96.2 % | 3,163 | 3,042 | 5.6 |
| Lord Emperor | fuerza | Force Wave | Physical | 4 | no | 1 | +6 | 95.9 % | 2,108 | 2,022 | 8.4 |
| Lord Emperor | fuerza | Force Wave | Physical | 4 | no | 1 | +9 | 96.4 % | 2,210 | 2,131 | 8.0 |
| Lord Emperor | fuerza | Force Wave | Physical | 4 | no | 1 | +11 | 96.3 % | 2,317 | 2,230 | 7.6 |
| Lord Emperor | fuerza | Force Wave | Physical | 4 | no | 1 | +13 | 96.1 % | 2,478 | 2,380 | 7.1 |
| Lord Emperor | fuerza | Fire Blast | Physical | 6 | no | 1 | +6 | 96.1 % | 2,409 | 2,314 | 7.3 |
| Lord Emperor | fuerza | Fire Blast | Physical | 6 | no | 1 | +9 | 96.4 % | 2,518 | 2,427 | 7.0 |
| Lord Emperor | fuerza | Fire Blast | Physical | 6 | no | 1 | +11 | 95.9 % | 2,635 | 2,526 | 6.7 |
| Lord Emperor | fuerza | Fire Blast | Physical | 6 | no | 1 | +13 | 96.0 % | 2,813 | 2,701 | 6.3 |
| Lord Emperor | fuerza | Fire Scream | Physical | 6 | sí | 1 | +6 | 96.1 % | 2,349 | 2,256 | 7.5 |
| Lord Emperor | fuerza | Fire Scream | Physical | 6 | sí | 1 | +9 | 96.2 % | 2,458 | 2,363 | 7.2 |
| Lord Emperor | fuerza | Fire Scream | Physical | 6 | sí | 1 | +11 | 96.0 % | 2,574 | 2,470 | 6.9 |
| Lord Emperor | fuerza | Fire Scream | Physical | 6 | sí | 1 | +13 | 96.3 % | 2,749 | 2,646 | 6.4 |
| Lord Emperor | fuerza | Explosion | Physical | 2 | no | 1 | +6 | 96.3 % | 1,561 | 1,503 | 11.3 |
| Lord Emperor | fuerza | Explosion | Physical | 2 | no | 1 | +9 | 96.3 % | 1,644 | 1,583 | 10.7 |
| Lord Emperor | fuerza | Explosion | Physical | 2 | no | 1 | +11 | 96.5 % | 1,733 | 1,673 | 10.2 |
| Lord Emperor | fuerza | Explosion | Physical | 2 | no | 1 | +13 | 96.3 % | 1,869 | 1,800 | 9.4 |
| Lord Emperor | fuerza | Chaotic Diseier | Physical | 6 | sí | 1 | +6 | 96.1 % | 1,970 | 1,893 | 9.0 |
| Lord Emperor | fuerza | Chaotic Diseier | Physical | 6 | sí | 1 | +9 | 96.0 % | 2,062 | 1,979 | 8.6 |
| Lord Emperor | fuerza | Chaotic Diseier | Physical | 6 | sí | 1 | +11 | 96.3 % | 2,157 | 2,078 | 8.2 |
| Lord Emperor | fuerza | Chaotic Diseier | Physical | 6 | sí | 1 | +13 | 95.7 % | 2,299 | 2,201 | 7.7 |
| Lord Emperor | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +6 | 98.4 % | 1,332 | 1,311 | 13.0 |
| Lord Emperor | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +9 | 98.4 % | 1,410 | 1,386 | 12.3 |
| Lord Emperor | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +11 | 98.5 % | 1,493 | 1,470 | 11.6 |
| Lord Emperor | fuerza-agi | Falling Slash | Physical | 3 | no | 1 | +13 | 98.5 % | 1,615 | 1,590 | 10.7 |
| Lord Emperor | fuerza-agi | Lunge | Physical | 2 | no | 1 | +6 | 98.4 % | 1,332 | 1,311 | 13.0 |
| Lord Emperor | fuerza-agi | Lunge | Physical | 2 | no | 1 | +9 | 98.3 % | 1,410 | 1,386 | 12.3 |
| Lord Emperor | fuerza-agi | Lunge | Physical | 2 | no | 1 | +11 | 98.4 % | 1,494 | 1,470 | 11.6 |
| Lord Emperor | fuerza-agi | Lunge | Physical | 2 | no | 1 | +13 | 98.2 % | 1,617 | 1,587 | 10.7 |
| Lord Emperor | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +6 | 98.3 % | 1,334 | 1,311 | 13.0 |
| Lord Emperor | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +9 | 98.3 % | 1,411 | 1,387 | 12.3 |
| Lord Emperor | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +11 | 98.4 % | 1,492 | 1,467 | 11.6 |
| Lord Emperor | fuerza-agi | Uppercut | Physical | 2 | no | 1 | +13 | 98.3 % | 1,615 | 1,588 | 10.7 |
| Lord Emperor | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +6 | 98.4 % | 1,332 | 1,311 | 13.0 |
| Lord Emperor | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +9 | 98.3 % | 1,409 | 1,386 | 12.3 |
| Lord Emperor | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +11 | 98.4 % | 1,492 | 1,468 | 11.6 |
| Lord Emperor | fuerza-agi | Cyclone | Physical | 2 | no | 1 | +13 | 98.4 % | 1,617 | 1,591 | 10.7 |
| Lord Emperor | fuerza-agi | Slash | Physical | 2 | no | 1 | +6 | 98.5 % | 1,335 | 1,314 | 12.9 |
| Lord Emperor | fuerza-agi | Slash | Physical | 2 | no | 1 | +9 | 98.4 % | 1,409 | 1,387 | 12.3 |
| Lord Emperor | fuerza-agi | Slash | Physical | 2 | no | 1 | +11 | 98.3 % | 1,494 | 1,468 | 11.6 |
| Lord Emperor | fuerza-agi | Slash | Physical | 2 | no | 1 | +13 | 98.3 % | 1,615 | 1,588 | 10.7 |
| Lord Emperor | fuerza-agi | Force | Physical | 4 | no | 1 | +6 | 98.4 % | 1,705 | 1,677 | 10.1 |
| Lord Emperor | fuerza-agi | Force | Physical | 4 | no | 1 | +9 | 98.4 % | 1,793 | 1,764 | 9.6 |
| Lord Emperor | fuerza-agi | Force | Physical | 4 | no | 1 | +11 | 98.4 % | 1,888 | 1,858 | 9.2 |
| Lord Emperor | fuerza-agi | Force | Physical | 4 | no | 1 | +13 | 98.4 % | 2,032 | 1,998 | 8.5 |
| Lord Emperor | fuerza-agi | Fire Burst | Physical | 6 | no | 1 | +6 | 98.5 % | 1,980 | 1,950 | 8.7 |
| Lord Emperor | fuerza-agi | Fire Burst | Physical | 6 | no | 1 | +9 | 98.3 % | 2,075 | 2,040 | 8.3 |
| Lord Emperor | fuerza-agi | Fire Burst | Physical | 6 | no | 1 | +11 | 98.3 % | 2,175 | 2,138 | 8.0 |
| Lord Emperor | fuerza-agi | Fire Burst | Physical | 6 | no | 1 | +13 | 98.3 % | 2,332 | 2,292 | 7.4 |
| Lord Emperor | fuerza-agi | Earthshake | Physical | 10 | sí | 1 | +6 | 98.5 % | 2,654 | 2,614 | 6.5 |
| Lord Emperor | fuerza-agi | Earthshake | Physical | 10 | sí | 1 | +9 | 98.4 % | 2,770 | 2,725 | 6.2 |
| Lord Emperor | fuerza-agi | Earthshake | Physical | 10 | sí | 1 | +11 | 98.4 % | 2,895 | 2,848 | 6.0 |
| Lord Emperor | fuerza-agi | Earthshake | Physical | 10 | sí | 1 | +13 | 98.4 % | 3,085 | 3,035 | 5.6 |
| Lord Emperor | fuerza-agi | Electric Spike | Physical | 10 | sí | 1 | +6 | 98.3 % | 2,091 | 2,056 | 8.3 |
| Lord Emperor | fuerza-agi | Electric Spike | Physical | 10 | sí | 1 | +9 | 98.4 % | 2,190 | 2,155 | 7.9 |
| Lord Emperor | fuerza-agi | Electric Spike | Physical | 10 | sí | 1 | +11 | 98.4 % | 2,297 | 2,260 | 7.5 |
| Lord Emperor | fuerza-agi | Electric Spike | Physical | 10 | sí | 1 | +13 | 98.4 % | 2,461 | 2,422 | 7.0 |
| Lord Emperor | fuerza-agi | Force Wave | Physical | 4 | no | 1 | +6 | 98.3 % | 1,827 | 1,795 | 9.5 |
| Lord Emperor | fuerza-agi | Force Wave | Physical | 4 | no | 1 | +9 | 98.4 % | 1,918 | 1,886 | 9.0 |
| Lord Emperor | fuerza-agi | Force Wave | Physical | 4 | no | 1 | +11 | 98.3 % | 2,018 | 1,983 | 8.6 |
| Lord Emperor | fuerza-agi | Force Wave | Physical | 4 | no | 1 | +13 | 98.4 % | 2,166 | 2,132 | 8.0 |
| Lord Emperor | fuerza-agi | Fire Blast | Physical | 6 | no | 1 | +6 | 98.3 % | 2,127 | 2,091 | 8.1 |
| Lord Emperor | fuerza-agi | Fire Blast | Physical | 6 | no | 1 | +9 | 98.3 % | 2,231 | 2,193 | 7.8 |
| Lord Emperor | fuerza-agi | Fire Blast | Physical | 6 | no | 1 | +11 | 98.4 % | 2,338 | 2,301 | 7.4 |
| Lord Emperor | fuerza-agi | Fire Blast | Physical | 6 | no | 1 | +13 | 98.3 % | 2,499 | 2,457 | 6.9 |
| Lord Emperor | fuerza-agi | Fire Scream | Physical | 6 | sí | 1 | +6 | 98.5 % | 2,067 | 2,036 | 8.4 |
| Lord Emperor | fuerza-agi | Fire Scream | Physical | 6 | sí | 1 | +9 | 98.5 % | 2,165 | 2,132 | 8.0 |
| Lord Emperor | fuerza-agi | Fire Scream | Physical | 6 | sí | 1 | +11 | 98.4 % | 2,275 | 2,238 | 7.6 |
| Lord Emperor | fuerza-agi | Fire Scream | Physical | 6 | sí | 1 | +13 | 98.4 % | 2,433 | 2,394 | 7.1 |
| Lord Emperor | fuerza-agi | Explosion | Physical | 2 | no | 1 | +6 | 98.5 % | 1,332 | 1,312 | 13.0 |
| Lord Emperor | fuerza-agi | Explosion | Physical | 2 | no | 1 | +9 | 98.5 % | 1,409 | 1,387 | 12.3 |
| Lord Emperor | fuerza-agi | Explosion | Physical | 2 | no | 1 | +11 | 98.2 % | 1,493 | 1,467 | 11.6 |
| Lord Emperor | fuerza-agi | Explosion | Physical | 2 | no | 1 | +13 | 98.2 % | 1,617 | 1,589 | 10.7 |
| Lord Emperor | fuerza-agi | Chaotic Diseier | Physical | 6 | sí | 1 | +6 | 98.4 % | 1,752 | 1,725 | 9.9 |
| Lord Emperor | fuerza-agi | Chaotic Diseier | Physical | 6 | sí | 1 | +9 | 98.4 % | 1,834 | 1,804 | 9.4 |
| Lord Emperor | fuerza-agi | Chaotic Diseier | Physical | 6 | sí | 1 | +11 | 98.4 % | 1,925 | 1,894 | 9.0 |
| Lord Emperor | fuerza-agi | Chaotic Diseier | Physical | 6 | sí | 1 | +13 | 98.5 % | 2,059 | 2,028 | 8.4 |

## Acantilado `Overrates`

Ninguna build cae en la penalización ×0,3 por tasa de ataque insuficiente.
