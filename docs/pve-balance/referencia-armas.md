# Referencia de armas: tiers, refinamiento +0 a +13 y versión excellent

> Generado por `Gen-WeaponTable.ps1` desde `Weapons.cs` y `SocketSystem.cs`.
> Documento de datos para el WP3 (curva de refinamiento). No editar a mano: regenerar.

> ⚠️ **Desactualizado: es la foto de *antes* del cambio.** Describe el estado previo a
> [`03-refinamiento.md`](03-refinamiento.md), que agregó el rise por tier a las armas físicas, movió
> las mágicas a la misma curva y cambió la fórmula del excellent. Se conserva como referencia del
> punto de partida — las columnas "% a 15rr" y "Exc." son justamente lo que se corrigió.
> `Gen-WeaponTable.ps1` todavía lee solo las tablas planas; hay que adaptarlo antes de regenerar.

## Cómo leer las tablas

- **Daño** — rango mín-máx que aporta el arma, con el bonus de refinamiento ya sumado. Es un valor
  **plano**: se suma al daño que el personaje saca de sus stats.
- **Rise** — porcentaje que aporta el arma mágica. **Multiplica** el daño del personaje.
- **Exc.** — lo que suma la versión excellent *además* del refinamiento (fórmula base de
  `ItemPowerUpFactory`). No incluye las opciones excellent aleatorias: ver el final.
- **% a 15rr** — cuánto sube el daño **final** el arma a +13, con ~4100 en el stat principal
  (daño base de referencia: 850). Es la columna comparable entre clases.

### Tiers

Asignados por nivel de drop, iguales para todas las clases — así un T3 de espada y un T3 de staff
son comparables, que es lo que hace falta para definir una curva justa.

| Tier | Nivel de drop | Zona aproximada |
|---|---|---|
| **T1** | 0-20 | inicio (Lorencia / Noria) |
| **T2** | 21-40 | Devias / Dungeon |
| **T3** | 41-60 | Lost Tower / Atlans |
| **T4** | 61-85 | Tarkan / Aida |
| **T5** | 86-110 | Icarus / Kanturu |
| **T6** | 111-140 | Raklion / alto |
| **T7** | 141+ | tope |

### Categorías

- **normal** — la progresión regular, la que define la curva.
- **archangel** — armas de evento, deliberadamente fuera de escala. Se listan aparte.
- **libro** — off-hand del Summoner: sin daño físico, solo porcentaje.
- Marcas: `lvl380` (requiere nivel 380) y `socket xN` (tiene N ranuras — **su daño base es más
  bajo a propósito**, la potencia viene de las seeds).

## Resumen: cuánto aporta la mejor arma de cada tier, por clase

Mejor arma **normal** disponible por tier y clase, a +13, medida como % de aumento del daño final.
Es la tabla que muestra el desbalance de un vistazo.

| Tier | DK | ELF | DW | MG | DL | SUM | RF |
|---|---|---|---|---|---|---|---|
| **T1** | **9 %**<br><sub>Halberd</sub> | **9 %**<br><sub>Halberd</sub> | **60 %**<br><sub>Angelic Staff</sub> | **60 %**<br><sub>Angelic Staff</sub> | **9 %**<br><sub>Gladius</sub> | **53 %**<br><sub>Skull Staff</sub> | **8 %**<br><sub>Tomahawk</sub> |
| **T2** | **12 %**<br><sub>Light Saber</sub> | **12 %**<br><sub>Light Saber</sub> | **67 %**<br><sub>Serpent Staff</sub> | **67 %**<br><sub>Serpent Staff</sub> | **11 %**<br><sub>Blade</sub> | **67 %**<br><sub>Mistery Stick</sub> | **12 %**<br><sub>Great Hammer</sub> |
| **T3** | **16 %**<br><sub>Heliacal Sword</sub> | **15 %**<br><sub>Great Scythe</sub> | **80 %**<br><sub>Legendary Staff</sub> | **80 %**<br><sub>Legendary Staff</sub> | **11 %**<br><sub>Battle Scepter</sub> | **80 %**<br><sub>Red Wing Stick</sub> | **12 %**<br><sub>Sacred Glove</sub> |
| **T4** | **19 %**<br><sub>Chaos Dragon Axe</sub> | **19 %**<br><sub>Saint Crossbow</sub> | **97 %**<br><sub>Chaos Lightning Staff</sub> | **97 %**<br><sub>Chaos Lightning Staff</sub> | **15 %**<br><sub>Great Scepter</sub> | **88 %**<br><sub>Ancient Stick</sub> | **17 %**<br><sub>Crystal Morning Star</sub> |
| **T5** | **22 %**<br><sub>Dark Breaker</sub> | **25 %**<br><sub>Albatross Bow</sub> | **110 %**<br><sub>Platina Staff</sub> | **102 %**<br><sub>Rune Blade</sub> | **18 %**<br><sub>Shining Scepter</sub> | **105 %**<br><sub>Storm Blitz Stick</sub> | **17 %**<br><sub>Piercing Blade Glove</sub> |
| **T6** | **29 %**<br><sub>Daybreak</sub> | **27 %**<br><sub>Arrow Viper Bow</sub> | **112 %**<br><sub>Imperial Staff</sub> | **113 %**<br><sub>Deadly Staff</sub> | **20 %**<br><sub>Absolute Scepter</sub> | — | — |
| **T7** | **30 %**<br><sub>Beuroba</sub> | **28 %**<br><sub>Sylph Wind Bow</sub> | **115 %**<br><sub>Grand Viper Staff</sub> | **117 %**<br><sub>Explosion Blade</sub> | **22 %**<br><sub>Soleil Scepter</sub> | **115 %**<br><sub>Raven Stick</sub> | **20 %**<br><sub>Phoenix Soul Star</sub> |

> El Dark Lord se mide solo por la parte plana de su cetro: el porcentaje del cetro va al cuervo,
> no a su golpe (ver advertencias más abajo).

## Tier 1 — inicio (Lorencia / Noria) · nivel de drop 0-20

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Short Sword | Espada | 3 | todas | 20 | 3-7 | 21-25 | 30-34 | 39-43 | 52-56 | +30 | +6,4 % |  |
| Kris | Espada | 6 | todas | 50 | 6-11 | 24-29 | 33-38 | 42-47 | 55-60 | +30 | +6,8 % |  |
| Rapier | Espada | 9 | DK ELF MG DL SUM | 40 | 9-15 | 27-33 | 36-42 | 45-51 | 58-64 | +30 | +7,2 % |  |
| Sword of Assassin | Espada | 12 | DK MG DL | 30 | 12-18 | 30-36 | 39-45 | 48-54 | 61-67 | +30 | +7,5 % |  |
| Katache | Espada | 16 | DK MG DL | 35 | 16-26 | 34-44 | 43-53 | 52-62 | 65-75 | +30 | +8,2 % |  |
| Gladius | Espada | 20 | DK ELF MG DL | 20 | 20-30 | 38-48 | 47-57 | 56-66 | 69-79 | +30 | +8,7 % |  |
| Small Axe | Hacha | 1 | todas | 20 | 1-6 | 19-24 | 28-33 | 37-42 | 50-55 | +30 | +6,2 % |  |
| Hand Axe | Hacha | 4 | todas | 30 | 4-9 | 22-27 | 31-36 | 40-45 | 53-58 | +30 | +6,5 % |  |
| Double Axe | Hacha | 14 | DK MG DL | 20 | 14-24 | 32-42 | 41-51 | 50-60 | 63-73 | +30 | +8,0 % |  |
| Tomahawk | Hacha | 18 | DK MG DL RF | 30 | 18-28 | 36-46 | 45-55 | 54-64 | 67-77 | +30 | +8,5 % |  |
| Mace | Cetro/Maza | 7 | DK MG DL RF | 15 | 7-13 | 25-31 | 34-40 | 43-49 | 56-62 | +30 | +6,9 % |  |
| Morning Star | Cetro/Maza | 13 | DK MG DL RF | 15 | 13-22 | 31-40 | 40-49 | 49-58 | 62-71 | +30 | +7,8 % |  |
| Double Poleaxe | Lanza | 13 | DK ELF MG | 30 | 19-31 | 37-49 | 46-58 | 55-67 | 68-80 | +41 | +8,7 % |  |
| Dragon Lance | Lanza | 15 | DK ELF MG | 30 | 21-33 | 39-51 | 48-60 | 57-69 | 70-82 | +40 | +8,9 % |  |
| Halberd | Lanza | 19 | DK ELF MG | 30 | 25-35 | 43-53 | 52-62 | 61-71 | 74-84 | +37 | +9,3 % |  |
| Short Bow | Arco | 2 | ELF | 30 | 3-5 | 21-23 | 30-32 | 39-41 | 52-54 | +42 | +6,2 % |  |
| Crossbow | Arco | 4 | ELF | 40 | 5-8 | 23-26 | 32-35 | 41-44 | 54-57 | +36 | +6,5 % |  |
| Bow | Arco | 8 | ELF | 30 | 9-13 | 27-31 | 36-40 | 45-49 | 58-62 | +33 | +7,1 % |  |
| Golden Crossbow | Arco | 12 | ELF | 40 | 13-19 | 31-37 | 40-46 | 49-55 | 62-68 | +32 | +7,6 % |  |
| Elven Bow | Arco | 16 | ELF | 30 | 17-24 | 35-42 | 44-51 | 53-60 | 66-73 | +31 | +8,2 % |  |
| Arquebus | Arco | 20 | ELF | 40 | 22-30 | 40-48 | 49-57 | 58-66 | 71-79 | +32 | +8,8 % |  |
| Skull Staff | Staff/Stick | 6 | DW MG SUM | 20 | 3-4 · 3 % | 21-22 · 24 % | 30-31 · 34 % | 39-40 · 43 % | 52-53 · 53 % | +17 · +15 % | +6,2 % · +53 % |  |
| Angelic Staff | Staff/Stick | 18 | DW MG | 25 | 10-12 · 10 % | 28-30 · 31 % | 37-39 · 41 % | 46-48 · 50 % | 59-61 · 60 % | +18 · +16 % | +7,1 % · +60 % |  |

## Tier 2 — Devias / Dungeon · nivel de drop 21-40

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Falchion | Espada | 24 | DK MG DL | 25 | 24-34 | 42-52 | 51-61 | 60-70 | 73-83 | +30 | +9,2 % |  |
| Serpent Sword | Espada | 30 | DK MG DL | 20 | 30-40 | 48-58 | 57-67 | 66-76 | 79-89 | +30 | +9,9 % |  |
| Sword of Salamander | Espada | 32 | DK MG | 30 | 32-46 | 50-64 | 59-73 | 68-82 | 81-95 | +30 | +10,4 % |  |
| Blade | Espada | 36 | DW DK ELF MG DL | 30 | 36-47 | 54-65 | 63-74 | 72-83 | 85-96 | +30 | +10,6 % |  |
| Light Saber | Espada | 40 | DK ELF MG | 25 | 47-61 | 65-79 | 74-88 | 83-97 | 96-110 | +34 | +12,1 % |  |
| Elven Axe | Hacha | 26 | DW ELF MG SUM | 40 | 26-38 | 44-56 | 53-65 | 62-74 | 75-87 | +30 | +9,5 % |  |
| Battle Axe | Hacha | 30 | DK ELF MG | 20 | 36-44 | 54-62 | 63-71 | 72-80 | 85-93 | +35 | +10,5 % |  |
| Nikkea Axe | Hacha | 34 | DK ELF MG | 30 | 38-50 | 56-68 | 65-77 | 74-86 | 87-99 | +32 | +10,9 % |  |
| Flail | Cetro/Maza | 22 | DK MG DL RF | 15 | 22-32 | 40-50 | 49-59 | 58-68 | 71-81 | +30 | +8,9 % |  |
| Great Hammer | Cetro/Maza | 38 | DK MG RF | 15 | 45-56 | 63-74 | 72-83 | 81-92 | 94-105 | +34 | +11,7 % |  |
| Spear | Lanza | 23 | DK ELF MG | 30 | 30-41 | 48-59 | 57-68 | 66-77 | 79-90 | +37 | +9,9 % |  |
| Giant Trident | Lanza | 29 | DK ELF MG | 25 | 35-43 | 53-61 | 62-70 | 71-79 | 84-92 | +35 | +10,4 % |  |
| Berdysh | Lanza | 37 | DK ELF MG | 30 | 42-54 | 60-72 | 69-81 | 78-90 | 91-103 | +33 | +11,4 % |  |
| Battle Bow | Arco | 26 | ELF | 30 | 28-37 | 46-55 | 55-64 | 64-73 | 77-86 | +31 | +9,6 % |  |
| Light Crossbow | Arco | 32 | ELF | 40 | 35-44 | 53-62 | 62-71 | 71-80 | 84-93 | +32 | +10,4 % |  |
| Tiger Bow | Arco | 40 | ELF | 30 | 42-52 | 60-70 | 69-79 | 78-88 | 91-101 | +31 | +11,3 % |  |
| Mistery Stick | Staff/Stick | 28 | SUM | 25 | 17-18 · 17 % | 35-36 · 38 % | 44-45 · 48 % | 53-54 · 57 % | 66-67 · 67 % | +20 · +17 % | +7,8 % · +67 % |  |
| Serpent Staff | Staff/Stick | 30 | DW MG | 25 | 17-18 · 17 % | 35-36 · 38 % | 44-45 · 48 % | 53-54 · 57 % | 66-67 · 67 % | +19 · +16 % | +7,8 % · +67 % |  |

## Tier 3 — Lost Tower / Atlans · nivel de drop 41-60

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Legendary Sword | Espada | 44 | DK MG | 20 | 56-72 | 74-90 | 83-99 | 92-108 | 105-121 | +36 | +13,3 % |  |
| Double Blade | Espada | 48 | DK ELF MG | 30 | 48-56 | 66-74 | 75-83 | 84-92 | 97-105 | +30 | +11,9 % |  |
| Giant Sword | Espada | 52 | DK MG | 20 | 60-85 | 78-103 | 87-112 | 96-121 | 109-134 | +33 | +14,3 % |  |
| Sacred Glove | Espada | 52 | RF | 25 | 52-58 | 70-76 | 79-85 | 88-94 | 101-107 | +30 | +12,2 % |  |
| Heliacal Sword | Espada | 56 | DK MG | 25 | 73-98 | 91-116 | 100-125 | 109-134 | 122-147 | +37 | +15,8 % |  |
| Lighting Sword | Espada | 59 | DK ELF MG | 30 | 59-67 | 77-85 | 86-94 | 95-103 | 108-116 | +30 | +13,2 % |  |
| Larkan Axe | Hacha | 46 | DK MG | 25 | 54-67 | 72-85 | 81-94 | 90-103 | 103-116 | +34 | +12,9 % |  |
| Crescent Axe | Hacha | 54 | DW DK MG | 30 | 69-89 | 87-107 | 96-116 | 105-125 | 118-138 | +36 | +15,1 % |  |
| Battle Scepter | Cetro/Maza | 54 | DL | 45 | 41-52 · 1 % | 59-70 · 10 % | 68-79 · 15 % | 77-88 · 19 % | 90-101 · 26 % | +23 · +2 % | +11,2 % · +26 % |  |
| Light Spear | Lanza | 42 | DK ELF MG | 25 | 50-63 | 68-81 | 77-90 | 86-99 | 99-112 | +34 | +12,4 % |  |
| Serpent Spear | Lanza | 46 | DK ELF MG | 20 | 58-80 | 76-98 | 85-107 | 94-116 | 107-129 | +36 | +13,9 % |  |
| Great Scythe | Lanza | 54 | DK ELF MG | 25 | 71-92 | 89-110 | 98-119 | 107-128 | 120-141 | +37 | +15,4 % |  |
| Serpent Crossbow | Arco | 48 | ELF | 40 | 50-61 | 68-79 | 77-88 | 86-97 | 99-110 | +31 | +12,3 % |  |
| Silver Bow | Arco | 56 | ELF | 40 | 59-71 | 77-89 | 86-98 | 95-107 | 108-120 | +31 | +13,4 % |  |
| Thunder Staff | Staff/Stick | 42 | DW MG | 25 | 23-25 · 23 % | 41-43 · 44 % | 50-52 · 54 % | 59-61 · 63 % | 72-74 · 73 % | +18 · +16 % | +8,6 % · +73 % |  |
| Violent Wind Stick | Staff/Stick | 42 | SUM | 25 | 23-25 · 23 % | 41-43 · 44 % | 50-52 · 54 % | 59-61 · 63 % | 72-74 · 73 % | +18 · +16 % | +8,6 % · +73 % |  |
| Gorgon Staff | Staff/Stick | 52 | DW MG | 25 | 29-32 · 29 % | 47-50 · 50 % | 56-59 · 60 % | 65-68 · 69 % | 78-81 · 79 % | +18 · +16 % | +9,4 % · +79 % |  |
| Legendary Staff | Staff/Stick | 59 | DW MG | 25 | 29-31 · 29 % | 47-49 · 50 % | 56-58 · 61 % | 65-67 · 69 % | 78-80 · 80 % | +17 · +14 % | +9,3 % · +80 % |  |
| Red Wing Stick | Staff/Stick | 59 | SUM | 25 | 29-31 · 29 % | 47-49 · 50 % | 56-58 · 61 % | 65-67 · 69 % | 78-80 · 80 % | +17 · +14 % | +9,3 % · +80 % |  |

## Tier 4 — Tarkan / Aida · nivel de drop 61-85

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Storm Hard Glove | Espada | 82 | RF | 30 | 82-88 | 100-106 | 109-115 | 118-124 | 131-137 | +30 | +15,8 % |  |
| Sword of Destruction | Espada | 82 | DK MG | 35 | 82-90 | 100-108 | 109-117 | 118-126 | 131-139 | +30 | +15,9 % |  |
| Crystal Morning Star | Cetro/Maza | 66 | DW DK ELF MG RF | 30 | 78-107 | 96-125 | 105-134 | 114-143 | 127-156 | +34 | +16,6 % |  |
| Crystal Sword | Cetro/Maza | 72 | DW DK ELF MG | 40 | 89-120 | 107-138 | 116-147 | 125-156 | 138-169 | +35 | +18,1 % |  |
| Master Scepter | Cetro/Maza | 72 | DL | 45 | 57-68 · 10 % | 75-86 · 19 % | 84-95 · 23 % | 93-104 · 28 % | 106-117 · 34 % | +24 · +5 % | +13,1 % · +34 % |  |
| Chaos Dragon Axe | Cetro/Maza | 75 | DK MG | 35 | 102-130 | 120-148 | 129-157 | 138-166 | 151-179 | +39 | +19,4 % |  |
| Great Scepter | Cetro/Maza | 82 | DL | 45 | 74-85 · 17 % | 92-103 · 26 % | 101-112 · 31 % | 110-121 · 35 % | 123-134 · 42 % | +27 · +7 % | +15,1 % · +42 % |  |
| Bill of Balrog | Lanza | 63 | DK ELF MG | 25 | 76-102 | 94-120 | 103-129 | 112-138 | 125-151 | +35 | +16,2 % |  |
| Bluewing Crossbow | Arco | 68 | ELF | 40 | 68-82 | 86-100 | 95-109 | 104-118 | 117-131 | +30 | +14,6 % |  |
| Aquagold Crossbow | Arco | 72 | ELF | 30 | 78-92 | 96-110 | 105-119 | 114-128 | 127-141 | +32 | +15,8 % |  |
| Chaos Nature Bow | Arco | 75 | ELF | 35 | 88-106 | 106-124 | 115-133 | 124-142 | 137-155 | +34 | +17,2 % |  |
| Saint Crossbow | Arco | 84 | ELF | 35 | 102-127 | 120-145 | 129-154 | 138-163 | 151-176 | +35 | +19,2 % |  |
| Staff of Resurrection | Staff/Stick | 70 | DW MG | 25 | 35-39 · 35 % | 53-57 · 56 % | 62-66 · 66 % | 71-75 · 75 % | 84-88 · 85 % | +17 · +15 % | +10,1 % · +85 % |  |
| Chaos Lightning Staff | Staff/Stick | 75 | DW MG | 30 | 47-48 · 47 % | 65-66 · 68 % | 74-75 · 78 % | 83-84 · 87 % | 96-97 · 97 % | +20 · +18 % | +11,4 % · +97 % |  |
| Ancient Stick | Staff/Stick | 78 | SUM | 25 | 38-40 · 38 % | 56-58 · 59 % | 65-67 · 69 % | 74-76 · 78 % | 87-89 · 88 % | +17 · +14 % | +10,4 % · +88 % |  |

## Tier 5 — Icarus / Kanturu · nivel de drop 86-110

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Rune Blade | Espada | 100 | MG | 35 | 104-130 · 52 % | 122-148 · 73 % | 131-157 · 83 % | 140-166 · 92 % | 153-179 · 102 % | +31 · +15 % | +19,5 % · +102 % |  |
| Dark Breaker | Espada | 104 | DK | 40 | 128-153 | 146-171 | 155-180 | 164-189 | 177-202 | +35 | +22,3 % |  |
| Piercing Blade Glove | Espada | 105 | RF | 35 | 95-101 | 113-119 | 122-128 | 131-137 | 144-150 | +27 | +17,3 % |  |
| Thunder Blade | Espada | 105 | MG | 40 | 140-168 | 158-186 | 167-195 | 176-204 | 189-217 | +38 | +23,9 % |  |
| Elemental Mace | Cetro/Maza | 90 | ELF | 50 | 62-80 | 80-98 | 89-107 | 98-116 | 111-129 | +22 | +14,1 % |  |
| Lord Scepter | Cetro/Maza | 98 | DL | 40 | 91-102 · 26 % | 109-120 · 35 % | 118-129 · 39 % | 127-138 · 44 % | 140-151 · 50 % | +28 · +9 % | +17,1 % · +50 % |  |
| Shining Scepter | Cetro/Maza | 110 | DL | 40 | 99-111 · 30 % | 117-129 · 39 % | 126-138 · 43 % | 135-147 · 48 % | 148-160 · 54 % | +27 · +9 % | +18,1 % · +54 % |  |
| Dragon Spear | Lanza | 92 | DK | 35 | 112-140 | 130-158 | 139-167 | 148-176 | 161-189 | +35 | +20,6 % |  |
| Celestial Bow | Arco | 92 | ELF | 35 | 127-155 | 145-173 | 154-182 | 163-191 | 176-204 | +39 | +22,4 % |  |
| Great Reign Crossbow | Arco | 100 | ELF | 40 | 150-172 | 168-190 | 177-199 | 186-208 | 199-221 | +42 | +24,7 % |  |
| Albatross Bow | Arco | 110 | ELF | 45 | 155-177 | 173-195 | 182-204 | 191-213 | 204-226 | +40 | +25,3 % |  |
| Staff of Destruction | Staff/Stick | 90 | DW MG | 30 | 50-54 · 50 % | 68-72 · 71 % | 77-81 · 82 % | 86-90 · 90 % | 99-103 · 101 % | +18 · +16 % | +11,9 % · +101 % |  |
| Demonic Stick | Staff/Stick | 100 | SUM | 30 | 46-48 · 46 % | 64-66 · 67 % | 73-75 · 77 % | 82-84 · 86 % | 95-97 · 96 % | +16 · +14 % | +11,3 % · +96 % |  |
| Dragon Soul Staff | Staff/Stick | 100 | DW | 30 | 46-48 · 46 % | 64-66 · 67 % | 73-75 · 77 % | 82-84 · 86 % | 95-97 · 96 % | +16 · +14 % | +11,3 % · +96 % |  |
| Platina Staff | Staff/Stick | 110 | DW | 30 | 51-53 · 60 % | 69-71 · 81 % | 78-80 · 91 % | 87-89 · 100 % | 100-102 · 110 % | +16 · +16 % | +11,9 % · +110 % |  |
| Storm Blitz Stick | Staff/Stick | 110 | SUM | 30 | 51-53 · 55 % | 69-71 · 76 % | 78-80 · 86 % | 87-89 · 95 % | 100-102 · 105 % | +16 · +15 % | +11,9 % · +105 % | lvl380 |

## Tier 6 — Raklion / alto · nivel de drop 111-140

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Daybreak | Espada | 115 | DK | 40 | 182-218 | 200-236 | 209-245 | 218-254 | 231-267 | +44 | +29,3 % |  |
| Sword Dancer | Espada | 115 | MG | 40 | 109-136 · 54 % | 127-154 · 75 % | 136-163 · 85 % | 145-172 · 94 % | 158-185 · 104 % | +28 · +14 % | +20,2 % · +104 % |  |
| Sword Breaker | Espada | 133 | DK | 35 | 91-99 | 109-117 | 118-126 | 127-135 | 140-148 | +22 | +16,9 % | lvl380, socket x3 |
| Flamberge | Espada | 137 | DK | 40 | 115-126 | 133-144 | 142-153 | 151-162 | 164-175 | +25 | +19,9 % | lvl380, socket x3 |
| Imperial Sword | Espada | 139 | MG | 45 | 98-122 · 54 % | 116-140 · 75 % | 125-149 · 86 % | 134-158 · 94 % | 147-171 · 105 % | +22 · +12 % | +18,7 % · +105 % | lvl380, socket x3 |
| Dark Reign Blade | Espada | 140 | MG | 40 | 115-142 · 57 % | 133-160 · 78 % | 142-169 · 89 % | 151-178 · 97 % | 164-191 · 108 % | +25 · +12 % | +20,9 % · +108 % |  |
| Knight Blade | Espada | 140 | DK | 35 | 107-115 | 125-133 | 134-142 | 143-151 | 156-164 | +24 | +18,8 % |  |
| Frost Mace | Cetro/Maza | 121 | ELF | 50 | 106-146 | 124-164 | 133-173 | 142-182 | 155-195 | +26 | +20,6 % | socket x3 |
| Absolute Scepter | Cetro/Maza | 135 | DL | 40 | 114-132 · 36 % | 132-150 · 45 % | 141-159 · 49 % | 150-168 · 54 % | 163-181 · 60 % | +26 · +9 % | +20,2 % · +60 % | socket x3 |
| Great Lord Scepter | Cetro/Maza | 140 | DL | 40 | 108-120 · 33 % | 126-138 · 42 % | 135-147 · 47 % | 144-156 · 51 % | 157-169 · 58 % | +24 · +8 % | +19,2 % · +58 % |  |
| Stinger Bow | Arco | 134 | ELF | 45 | 162-184 | 180-202 | 189-211 | 198-220 | 211-233 | +35 | +26,1 % | socket x5 |
| Arrow Viper Bow | Arco | 135 | ELF | 45 | 166-190 | 184-208 | 193-217 | 202-226 | 215-239 | +35 | +26,7 % |  |
| Imperial Staff | Staff/Stick | 137 | DW | 30 | 57-61 · 62 % | 75-79 · 83 % | 84-88 · 93 % | 93-97 · 102 % | 106-110 · 112 % | +15 · +13 % | +12,7 % · +112 % | lvl380, socket x3 |
| Deadly Staff | Staff/Stick | 138 | MG | 30 | 57-59 · 63 % | 75-77 · 84 % | 84-86 · 94 % | 93-95 · 103 % | 106-108 · 113 % | +15 · +13 % | +12,6 % · +113 % | lvl380, socket x3 |
| Staff of Kundun | Staff/Stick | 140 | DW MG | 30 | 55-61 · 55 % | 73-79 · 76 % | 82-88 · 86 % | 91-97 · 95 % | 104-110 · 105 % | +14 · +12 % | +12,6 % · +105 % |  |

## Tier 7 — tope · nivel de drop 141-+

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Bone Blade | Espada | 147 | DK | 40 | 122-135 | 140-153 | 149-162 | 158-171 | 171-184 | +25 | +20,9 % | lvl380 |
| Explosion Blade | Espada | 147 | MG | 45 | 127-155 · 67 % | 145-173 · 88 % | 154-182 · 98 % | 163-191 · 107 % | 176-204 · 117 % | +26 · +13 % | +22,4 % · +117 % | lvl380 |
| Phoenix Soul Star | Espada | 147 | RF | 40 | 122-128 | 140-146 | 149-155 | 158-164 | 171-177 | +25 | +20,5 % | lvl380 |
| Soleil Scepter | Cetro/Maza | 146 | DL | 40 | 130-153 · 42 % | 148-171 · 51 % | 157-180 · 55 % | 166-189 · 60 % | 179-202 · 66 % | +27 · +9 % | +22,4 % · +66 % | lvl380 |
| Stryker Scepter | Cetro/Maza | 147 | DL | 40 | 112-124 · 35 % | 130-142 · 44 % | 139-151 · 48 % | 148-160 · 53 % | 161-173 · 59 % | +24 · +8 % | +19,6 % · +59 % |  |
| Beuroba | Lanza | 147 | DK MG | 40 | 190-226 | 208-244 | 217-253 | 226-262 | 239-275 | +37 | +30,2 % |  |
| Air Lyn Bow | Arco | 147 | ELF | 45 | 170-194 | 188-212 | 197-221 | 206-230 | 219-243 | +33 | +27,2 % |  |
| Sylph Wind Bow | Arco | 147 | ELF | 45 | 177-200 | 195-218 | 204-227 | 213-236 | 226-249 | +35 | +27,9 % | lvl380 |
| Chromatic Staff | Staff/Stick | 147 | DW MG | 30 | 55-57 · 62 % | 73-75 · 83 % | 82-84 · 93 % | 91-93 · 102 % | 104-106 · 112 % | +14 · +13 % | +12,4 % · +112 % |  |
| Eternal Wing Stick | Staff/Stick | 147 | SUM | 30 | 66-74 · 53 % | 84-92 · 74 % | 93-101 · 84 % | 102-110 · 93 % | 115-123 · 103 % | +16 · +11 % | +14,0 % · +103 % | lvl380, socket x3 |
| Grand Viper Staff | Staff/Stick | 147 | DW | 30 | 66-74 · 65 % | 84-92 · 86 % | 93-101 · 96 % | 102-110 · 105 % | 115-123 · 115 % | +16 · +13 % | +14,0 % · +115 % | lvl380 |
| Raven Stick | Staff/Stick | 147 | SUM | 30 | 70-78 · 65 % | 88-96 · 86 % | 97-105 · 96 % | 106-114 · 105 % | 119-127 · 115 % | +16 · +13 % | +14,5 % · +115 % |  |

## Categoría: Archangel (armas de evento)

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Divine Sword of Archangel | Espada | 86 | DK MG DL | 45 | 220-230 | 238-248 | 247-257 | 256-266 | 269-279 | +68 | +32,2 % |  |
| Divine Scepter of Archangel | Cetro/Maza | 150 | DL | 45 | 200-223 · 69 % | 218-241 · 78 % | 227-250 · 82 % | 236-259 · 87 % | 249-272 · 93 % | +38 · +14 % | +30,6 % · +93 % |  |
| Divine Crossbow of Archangel | Arco | 100 | ELF | 45 | 224-246 | 242-264 | 251-273 | 260-282 | 273-295 | +61 | +33,4 % |  |
| Divine Staff of Archangel | Staff/Stick | 104 | DW MG | 30 | 153-165 · 78 % | 171-183 · 99 % | 180-192 · 109 % | 189-201 · 118 % | 202-214 · 128 % | +41 · +21 % | +24,5 % · +128 % |  |
| Divine Stick of Archangel | Staff/Stick | 104 | SUM | 30 | 153-165 · 73 % | 171-183 · 94 % | 180-192 · 104 % | 189-201 · 113 % | 202-214 · 123 % | +41 · +20 % | +24,5 % · +123 % |  |

## Categoría: Libros del Summoner

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Book of Sahamutt | Staff/Stick | 52 | SUM | 25 | 23 % | 44 % | 54 % | 63 % | 73 % | +13 % | +73 % |  |
| Book of Neil | Staff/Stick | 59 | SUM | 25 | 29 % | 50 % | 61 % | 69 % | 80 % | +14 % | +80 % |  |
| Book of Lagle | Staff/Stick | 65 | SUM | 25 | 36 % | 57 % | 67 % | 76 % | 86 % | +16 % | +86 % |  |

## Categoría: armas con socket (listadas también en su tier)

| Arma | Tipo | Lvl | Clases | Vel | +0 | +6 | +9 | +11 | +13 | Exc. | % a 15rr | Marcas |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Sword Breaker | Espada | 133 | DK | 35 | 91-99 | 109-117 | 118-126 | 127-135 | 140-148 | +22 | +16,9 % | lvl380, socket x3 |
| Flamberge | Espada | 137 | DK | 40 | 115-126 | 133-144 | 142-153 | 151-162 | 164-175 | +25 | +19,9 % | lvl380, socket x3 |
| Imperial Sword | Espada | 139 | MG | 45 | 98-122 · 54 % | 116-140 · 75 % | 125-149 · 86 % | 134-158 · 94 % | 147-171 · 105 % | +22 · +12 % | +18,7 % · +105 % | lvl380, socket x3 |
| Frost Mace | Cetro/Maza | 121 | ELF | 50 | 106-146 | 124-164 | 133-173 | 142-182 | 155-195 | +26 | +20,6 % | socket x3 |
| Absolute Scepter | Cetro/Maza | 135 | DL | 40 | 114-132 · 36 % | 132-150 · 45 % | 141-159 · 49 % | 150-168 · 54 % | 163-181 · 60 % | +26 · +9 % | +20,2 % · +60 % | socket x3 |
| Stinger Bow | Arco | 134 | ELF | 45 | 162-184 | 180-202 | 189-211 | 198-220 | 211-233 | +35 | +26,1 % | socket x5 |
| Imperial Staff | Staff/Stick | 137 | DW | 30 | 57-61 · 62 % | 75-79 · 83 % | 84-88 · 93 % | 93-97 · 102 % | 106-110 · 112 % | +15 · +13 % | +12,7 % · +112 % | lvl380, socket x3 |
| Deadly Staff | Staff/Stick | 138 | MG | 30 | 57-59 · 63 % | 75-77 · 84 % | 84-86 · 94 % | 93-95 · 103 % | 106-108 · 113 % | +15 · +13 % | +12,6 % · +113 % | lvl380, socket x3 |
| Eternal Wing Stick | Staff/Stick | 147 | SUM | 30 | 66-74 · 53 % | 84-92 · 74 % | 93-101 · 84 % | 102-110 · 93 % | 115-123 · 103 % | +16 · +11 % | +14,0 % · +103 % | lvl380, socket x3 |

## Munición (flechas y virotes)

No aportan daño propio: dan un **porcentaje** que multiplica el daño físico base de la Elfa
(`AmmunitionDamageBonus`, solo en modo arquería). Tabla: +0 % / +3 % / +5 % / +7 % — máximo nivel 3.

## Advertencias: el % no va al mismo lugar en todas las clases

Esto no se ve en las tablas y cambia por completo la lectura:

- **Staffs (DW / MG / SUM)** → `StaffRise` → `WizardryAttackDamageIncrease`. Multiplica el daño
  mágico **base + skill**. Es el caso bueno.
- **Libros (SUM)** → `BookRise` → `CurseAttackDamageIncrease`. Igual, sobre curse.
- **Espadas mágicas (MG)** → `StaffRise`. El % le sube el daño **mágico**, no el físico. Un MG de
  Fuerza pura no aprovecha nada de ese porcentaje.
- **⚠️ Cetros (DL)** → `ScepterRise` → `RavenAttackDamageIncrease`. **El % va solo al cuervo. El daño
  propio del Dark Lord no recibe nada.** Para su golpe, un cetro es igual que una espada.
- **Arcos (ELF)** → sin porcentaje propio. Solo las flechas dan +3/5/7 %, y multiplican la base pero
  **no** el daño de la skill.

## Lecturas principales

**1. Un arma mágica aporta entre 3 y 8 veces más que una física.**

| | Físicas | Mágicas |
|---|---|---|
| T1 a +13 | Short Sword **+6,4 %** | Skull Staff **+53 %** |
| T7 a +13 | Beuroba **+30 %** | Chromatic Staff **+112 %** |

**2. Las armas físicas de tope apenas se sienten.** De la peor a la mejor espada el daño final pasa
de +6 % a +21 %. Toda la progresión de armas del guerrero vale ~15 puntos porcentuales, mientras que
el staff **solo con refinar** sube 50.

**3. El excellent es casi irrelevante hoy.** La fórmula `(dañoMín × 25 / nivelDrop) + 5` da entre
+22 y +44 planos para casi toda arma física — o sea **~3 % del daño final a 15rr**. Multiplicarlo por
3 lo deja en ~9 %: sigue siendo poco. Si se quiere que el excellent se sienta, el multiplicador tiene
que aplicarse sobre una base ya porcentual, no sobre estos ~30 puntos planos.

**4. La curva de refinamiento es plana donde importa.** De +0 a +9 el arma física suma 27 puntos; de
+9 a +13 suma 22 más. En un personaje de 850 de daño base, todo el refinamiento vale ~5 %.

## Armas que hacen ruido

| Arma | Qué pasa |
|---|---|
| **Divine * of Archangel** (5) | Fuera de escala: la espada hace 220-230 a nivel 86, cuando la Sword of Destruction hace 82-90 a nivel 82. Son de evento — puede ser intencional. |
| **Staff of Kundun** (T7) | 55 % de rise, por debajo del Platina Staff (T6, 60 %) y del Imperial Staff (T6, 62 %). |
| **Great Lord Scepter** (T6) | 108-120 / 33 %, peor que el Absolute Scepter (T6) con 114-132 / 36 %. |
| **Beuroba** (T7) | 190-226, muy por encima de las otras del mismo tier (Bone Blade 122-135). |
| **Libros del Summoner** | Sin daño físico, solo %. No comparables en el mismo eje. |
| **Elemental Mace / Frost Mace** | Únicas mazas de Elfa. Depende de si la Elfa melé existe (WP1). |

**No son ruido, aunque lo parezcan:** *Sword Breaker*, *Flamberge* e *Imperial Sword* tienen daño
base bajo para su nivel porque son **armas de socket** (`SocketSystem.cs:161-163`, 3 ranuras). Su
potencia viene de las seeds, no de la base. Lo mismo con *Frost Mace*, *Absolute Scepter*,
*Stinger Bow* (5 ranuras), *Eternal Wing Stick*, *Deadly Staff* e *Imperial Staff*.

## Sobre las opciones excellent aleatorias

Además del bonus base, un arma excellent recibe hasta **2 de 6** opciones al azar
(`ExcellentOptions.cs`). Solo dos afectan el daño directo:

- **Opción 4** — `PhysicalBaseDmgIncrease ×1.02` (físicas) o `WizardryBaseDmgIncrease ×1.02`
  (mágicas): **+2 %**.
- **Opción 5** — `PhysicalBaseDmg += nivelTotal / 20`: a nivel 400, **+20 planos**.

Las otras cuatro son recuperación de vida/maná al matar, velocidad de ataque (+7) y probabilidad de
golpe excellent (+10 %).

## Comentadas en el código (no existen en el juego)

Están escritas en `Weapons.cs` pero con la línea comentada, así que nunca se crean.

- **Mace of The king**

## Excluidas del documento

- **Pump Shotgun** — fuera del alcance del balance.


