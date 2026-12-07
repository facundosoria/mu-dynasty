$ErrorActionPreference = 'Stop'

$weaponsFile = '<repo>\OpenMU\src\Persistence\Initialization\VersionSeasonSix\Items\Weapons.cs'
$socketFile  = '<repo>\OpenMU\src\Persistence\Initialization\VersionSeasonSix\Items\SocketSystem.cs'
$outFile     = '<repo>\docs\pve-balance\referencia-armas.md'

$src       = Get-Content $weaponsFile -Raw
$socketSrc = Get-Content $socketFile  -Raw

$dmgTable    = @(0,3,6,9,12,15,18,21,24,27,31,36,42,49,57,66)
$staffEven   = @(0,3,7,10,14,17,21,24,28,31,35,40,45,50,56,63)
$staffOdd    = @(0,4,7,11,14,18,21,25,28,32,36,40,45,51,57,63)
$scepterEven = @(0,1,3,4,6,7,9,10,12,13,15,18,21,24,28,33)
$scepterOdd  = @(0,2,3,5,6,8,9,11,12,14,16,18,21,25,29,33)

$typeNames = @{
  0 = 'Espada'; 1 = 'Hacha'; 2 = 'Cetro/Maza'; 3 = 'Lanza'; 4 = 'Arco'; 5 = 'Staff/Stick'
}

# Referencia: daño base del personaje a 15rr con ~4100 en el stat principal.
$refPhys = 850.0
$levels  = @(0,6,9,11,13)

# Tiers por nivel de drop. Elegidos sobre los cortes naturales de la distribución real.
$tierBounds = @(
  @{ T = 1; Min = 0;   Max = 20  ; Label = 'inicio (Lorencia / Noria)' }
  @{ T = 2; Min = 21;  Max = 40  ; Label = 'Devias / Dungeon' }
  @{ T = 3; Min = 41;  Max = 60  ; Label = 'Lost Tower / Atlans' }
  @{ T = 4; Min = 61;  Max = 85  ; Label = 'Tarkan / Aida' }
  @{ T = 5; Min = 86;  Max = 110 ; Label = 'Icarus / Kanturu' }
  @{ T = 6; Min = 111; Max = 140 ; Label = 'Raklion / alto' }
  @{ T = 7; Min = 141; Max = 999 ; Label = 'tope' }
)
function Get-Tier([int]$dropLevel) {
    foreach ($b in $tierBounds) { if ($dropLevel -ge $b.Min -and $dropLevel -le $b.Max) { return $b.T } }
    return 0
}

# Armas con ranuras de socket (SocketSystem.cs). Su daño base bajo es por diseño.
$socketKeys = @{}
foreach ($m in [regex]::Matches($socketSrc, 'this\.AddWeaponSockets\(\s*(\d+)\s*,\s*(\d+)\s*,\s*(\d+)\s*\)')) {
    $socketKeys[("{0}/{1}" -f $m.Groups[1].Value, $m.Groups[2].Value)] = [int]$m.Groups[3].Value
}

$excludeNames = @('Pump Shotgun')   # fuera del alcance del balance, a pedido

$rows = @(); $skipped = @(); $commented = @()
foreach ($m in [regex]::Matches($src, '(?m)^([^\r\n]*?)this\.CreateWeapon\(([^;]*?)\);')) {
    if ($m.Groups[1].Value -match '//') {
        $nm = [regex]::Match($m.Groups[2].Value, '"([^"]*)"')
        if ($nm.Success) { $commented += $nm.Groups[1].Value }
        continue
    }
    $parts = $m.Groups[2].Value -split ',' | ForEach-Object { $_.Trim() }
    if ($parts.Count -lt 26) { continue }
    if ($excludeNames -contains $parts[7].Trim('"')) { continue }
    $numeric = $true
    foreach ($i in @(0,1,2,3,5,8,9,10,11,13,14,15,16,19,20,21,22,23,24,25)) {
        if ($parts[$i] -notmatch '^-?[\d_]+$') { $numeric = $false; break }
    }
    if (-not $numeric) { $skipped += $parts[7].Trim('"'); continue }
    $parts = $parts | ForEach-Object { $_ -replace '_', '' }

    $rows += [pscustomobject]@{
        Group = [int]$parts[0]; Number = [int]$parts[1]; Slot = [int]$parts[2]
        SkillNumber = [int]$parts[3]; Height = [int]$parts[5]
        Name = $parts[7].Trim('"'); DropLevel = [int]$parts[8]
        MinDmg = [int]$parts[9]; MaxDmg = [int]$parts[10]
        AttackSpeed = [int]$parts[11]; MagicPower = [int]$parts[13]
        LevelReq = [int]$parts[14]
        Wiz = [int]$parts[19]; Knight = [int]$parts[20]; Elf = [int]$parts[21]
        MG = [int]$parts[22]; DL = [int]$parts[23]; Sum = [int]$parts[24]; RF = [int]$parts[25]
    }
}

function Get-Classes($o) {
    $c = @()
    if ($o.Wiz -gt 0) { $c += 'DW' };   if ($o.Knight -gt 0) { $c += 'DK' }
    if ($o.Elf -gt 0) { $c += 'ELF' };  if ($o.MG -gt 0)     { $c += 'MG' }
    if ($o.DL -gt 0)  { $c += 'DL' };   if ($o.Sum -gt 0)    { $c += 'SUM' }
    if ($o.RF -gt 0)  { $c += 'RF' }
    if ($c.Count -eq 7) { return 'todas' }
    return ($c -join ' ')
}

# Replica la lógica de CreateWeapon para saber qué "rise" recibe cada arma.
function Get-RiseKind($o) {
    if ($o.Height -eq 1) { return 'ammo' }
    if ($o.MagicPower -eq 0 -or $o.DL -gt 0 -or $o.Group -eq 0) {
        if ($o.SkillNumber -eq 56) { return 'staff' }     # PowerSlash -> espadas mágicas MG
        if ($o.SkillNumber -eq 66) { return 'scepter' }   # ForceWave  -> cetros DL
        return 'none'
    }
    if ($o.Sum -gt 0 -and $o.Slot -eq 1) { return 'book' }
    return 'staff'
}
function Get-RiseTable($kind, $mp) {
    $even = ($mp % 2) -eq 0
    if ($kind -eq 'scepter') { if ($even) { return $scepterEven } else { return $scepterOdd } }
    if ($even) { return $staffEven } else { return $staffOdd }
}

# Enriquecer cada arma con tier, categoría y aportes calculados.
$weapons = @()
foreach ($o in ($rows | Where-Object { $_.Height -ne 1 })) {
    $kind = Get-RiseKind $o
    $hasRise = ($kind -in @('staff','scepter','book'))
    $hasDmg  = ($o.MinDmg -gt 0)

    $baseRise = 0; $riseAt = @{}; $excRise = 0
    if ($hasRise) {
        $tbl = Get-RiseTable $kind $o.MagicPower
        $baseRise = [math]::Floor($o.MagicPower / 2)
        foreach ($lv in $levels) { $riseAt[$lv] = $baseRise + $tbl[$lv] }
        if ($o.DropLevel -gt 0) { $excRise = [math]::Floor(([math]::Floor($baseRise * 2 * 25 / $o.DropLevel) + 5) / 2) }
    }
    $dmgAt = @{}; $excDmg = 0; $physPct = 0.0
    if ($hasDmg) {
        foreach ($lv in $levels) { $dmgAt[$lv] = @(($o.MinDmg + $dmgTable[$lv]), ($o.MaxDmg + $dmgTable[$lv])) }
        if ($o.DropLevel -gt 0) { $excDmg = [math]::Floor($o.MinDmg * 25 / $o.DropLevel) + 5 }
        $physPct = 100.0 * ((($o.MinDmg + $dmgTable[13]) + ($o.MaxDmg + $dmgTable[13])) / 2.0) / $refPhys
    }

    $cat = 'normal'
    if ($o.Name -match 'Archangel') { $cat = 'archangel' }
    elseif ($o.Name -match '^Book of') { $cat = 'libro' }

    $flags = @()
    if ($o.LevelReq -ge 380) { $flags += 'lvl380' }
    $sk = ("{0}/{1}" -f $o.Group, $o.Number)
    if ($socketKeys.ContainsKey($sk)) { $flags += ("socket x{0}" -f $socketKeys[$sk]) }

    $weapons += [pscustomobject]@{
        Src = $o; Kind = $kind; HasRise = $hasRise; HasDmg = $hasDmg
        RiseAt = $riseAt; DmgAt = $dmgAt; ExcRise = $excRise; ExcDmg = $excDmg
        RiseAt13 = $(if ($hasRise) { $riseAt[13] } else { 0 })
        PhysPct = $physPct
        Tier = Get-Tier $o.DropLevel
        Category = $cat
        Flags = ($flags -join ', ')
        Type = $(if ($typeNames[$o.Group]) { $typeNames[$o.Group] } else { "Grupo $($o.Group)" })
    }
}

# Aporte real al daño propio del personaje, por clase.
# OJO: el rise del cetro del DL va al cuervo, no a su golpe -> para el DL solo cuenta lo físico.
function Get-ClassContribution($w, $cls) {
    $o = $w.Src
    $usable = switch ($cls) {
        'DW'  { $o.Wiz -gt 0 }   'DK' { $o.Knight -gt 0 } 'ELF' { $o.Elf -gt 0 }
        'MG'  { $o.MG -gt 0 }    'DL' { $o.DL -gt 0 }     'SUM' { $o.Sum -gt 0 }
        'RF'  { $o.RF -gt 0 }
    }
    if (-not $usable) { return $null }
    switch ($cls) {
        'DW'  { if ($w.HasRise -and $w.Kind -eq 'staff') { return $w.RiseAt13 } ; return $w.PhysPct }
        'SUM' { if ($w.HasRise) { return $w.RiseAt13 } ; return $w.PhysPct }
        'MG'  { if ($w.HasRise -and $w.Kind -eq 'staff') { return [math]::Max($w.RiseAt13, $w.PhysPct) } ; return $w.PhysPct }
        default { return $w.PhysPct }   # DK, ELF, RF, DL -> solo la parte plana
    }
}

$out = New-Object System.Text.StringBuilder
function W($s) { $null = $script:out.AppendLine($s) }

W '# Referencia de armas: tiers, refinamiento +0 a +13 y versión excellent'
W ''
W '> Generado por `Gen-WeaponTable.ps1` desde `Weapons.cs` y `SocketSystem.cs`.'
W '> Documento de datos para el WP3 (curva de refinamiento). No editar a mano: regenerar.'
W ''
W '## Cómo leer las tablas'
W ''
W '- **Daño** — rango mín-máx que aporta el arma, con el bonus de refinamiento ya sumado. Es un valor'
W '  **plano**: se suma al daño que el personaje saca de sus stats.'
W '- **Rise** — porcentaje que aporta el arma mágica. **Multiplica** el daño del personaje.'
W '- **Exc.** — lo que suma la versión excellent *además* del refinamiento (fórmula base de'
W '  `ItemPowerUpFactory`). No incluye las opciones excellent aleatorias: ver el final.'
W ("- **% a 15rr** — cuánto sube el daño **final** el arma a +13, con ~4100 en el stat principal" )
W ("  (daño base de referencia: {0:n0}). Es la columna comparable entre clases." -f $refPhys)
W ''
W '### Tiers'
W ''
W 'Asignados por nivel de drop, iguales para todas las clases — así un T3 de espada y un T3 de staff'
W 'son comparables, que es lo que hace falta para definir una curva justa.'
W ''
W '| Tier | Nivel de drop | Zona aproximada |'
W '|---|---|---|'
foreach ($b in $tierBounds) {
    $mx = $(if ($b.Max -ge 999) { '+' } else { "-$($b.Max)" })
    W ('| **T{0}** | {1}{2} | {3} |' -f $b.T, $b.Min, $mx, $b.Label)
}
W ''
W '### Categorías'
W ''
W '- **normal** — la progresión regular, la que define la curva.'
W '- **archangel** — armas de evento, deliberadamente fuera de escala. Se listan aparte.'
W '- **libro** — off-hand del Summoner: sin daño físico, solo porcentaje.'
W '- Marcas: `lvl380` (requiere nivel 380) y `socket xN` (tiene N ranuras — **su daño base es más'
W '  bajo a propósito**, la potencia viene de las seeds).'
W ''

# --- Resumen: aporte por tier y por clase ---
W '## Resumen: cuánto aporta la mejor arma de cada tier, por clase'
W ''
W 'Mejor arma **normal** disponible por tier y clase, a +13, medida como % de aumento del daño final.'
W 'Es la tabla que muestra el desbalance de un vistazo.'
W ''
$classes = @('DK','ELF','DW','MG','DL','SUM','RF')
W ('| Tier | ' + ($classes -join ' | ') + ' |')
W ('|---|' + (($classes | ForEach-Object { '---|' }) -join ''))
foreach ($b in $tierBounds) {
    $cells = @()
    foreach ($cls in $classes) {
        $best = $null; $bestName = ''
        foreach ($w in ($weapons | Where-Object { $_.Tier -eq $b.T -and $_.Category -eq 'normal' })) {
            $v = Get-ClassContribution $w $cls
            if ($null -ne $v -and ($null -eq $best -or $v -gt $best)) { $best = $v; $bestName = $w.Src.Name }
        }
        if ($null -eq $best) { $cells += '—' }
        else { $cells += ('**{0:n0} %**<br><sub>{1}</sub>' -f $best, $bestName) }
    }
    W ('| **T{0}** | {1} |' -f $b.T, ($cells -join ' | '))
}
W ''
W '> El Dark Lord se mide solo por la parte plana de su cetro: el porcentaje del cetro va al cuervo,'
W '> no a su golpe (ver advertencias más abajo).'
W ''

# --- Tablas por tier ---
function Emit-Table($list, $title) {
    W $title
    W ''
    if (-not $list -or $list.Count -eq 0) { W '_Sin armas._'; W ''; return }
    W ('| Arma | Tipo | Lvl | Clases | Vel | ' + (($levels | ForEach-Object { "+$_" }) -join ' | ') + ' | Exc. | % a 15rr | Marcas |')
    W ('|---|---|---|---|---|' + (($levels | ForEach-Object { '---|' }) -join '') + '---|---|---|')
    foreach ($w in ($list | Sort-Object { $_.Src.Group }, { $_.Src.DropLevel }, { $_.Src.Name })) {
        $o = $w.Src
        $cells = @()
        for ($i = 0; $i -lt $levels.Count; $i++) {
            $lv = $levels[$i]; $p = @()
            if ($w.HasDmg)  { $p += ('{0}-{1}' -f $w.DmgAt[$lv][0], $w.DmgAt[$lv][1]) }
            if ($w.HasRise) { $p += ('{0} %' -f $w.RiseAt[$lv]) }
            $cells += ($p -join ' · ')
        }
        $excParts = @(); $pctParts = @()
        if ($w.HasDmg)  { $excParts += "+$($w.ExcDmg)";    $pctParts += ('+{0:n1} %' -f $w.PhysPct) }
        if ($w.HasRise) { $excParts += "+$($w.ExcRise) %"; $pctParts += ('+{0} %' -f $w.RiseAt13) }
        W ('| {0} | {1} | {2} | {3} | {4} | {5} | {6} | {7} | {8} |' -f `
            $o.Name, $w.Type, $o.DropLevel, (Get-Classes $o), $o.AttackSpeed,
            ($cells -join ' | '), ($excParts -join ' · '), ($pctParts -join ' · '), $w.Flags)
    }
    W ''
}

foreach ($b in $tierBounds) {
    $list = $weapons | Where-Object { $_.Tier -eq $b.T -and $_.Category -eq 'normal' }
    Emit-Table $list ("## Tier {0} — {3} · nivel de drop {1}-{2}" -f $b.T, $b.Min, $(if ($b.Max -ge 999) { '+' } else { $b.Max }), $b.Label)
}

Emit-Table ($weapons | Where-Object { $_.Category -eq 'archangel' }) '## Categoría: Archangel (armas de evento)'
Emit-Table ($weapons | Where-Object { $_.Category -eq 'libro' })     '## Categoría: Libros del Summoner'
Emit-Table ($weapons | Where-Object { $_.Flags -match 'socket' })    '## Categoría: armas con socket (listadas también en su tier)'

$analysis = @'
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

'@
W $analysis

if ($commented.Count -gt 0) {
    W '## Comentadas en el código (no existen en el juego)'
    W ''
    W 'Están escritas en `Weapons.cs` pero con la línea comentada, así que nunca se crean.'
    W ''
    foreach ($s in $commented) { W "- **$s**" }
    W ''
}
if ($excludeNames.Count -gt 0) {
    W '## Excluidas del documento'
    W ''
    foreach ($s in $excludeNames) { W "- **$s** — fuera del alcance del balance." }
    W ''
}

Set-Content -Path $outFile -Value $out.ToString() -Encoding utf8
Write-Output ("Armas: {0}" -f $weapons.Count)
foreach ($b in $tierBounds) {
    Write-Output ("  T{0}: {1}" -f $b.T, ($weapons | Where-Object { $_.Tier -eq $b.T -and $_.Category -eq 'normal' }).Count)
}
Write-Output ("  archangel: {0}" -f ($weapons | Where-Object { $_.Category -eq 'archangel' }).Count)
Write-Output ("  libros: {0}"    -f ($weapons | Where-Object { $_.Category -eq 'libro' }).Count)
Write-Output ("  socket: {0}"    -f ($weapons | Where-Object { $_.Flags -match 'socket' }).Count)
Write-Output ("Comentadas: {0}"  -f ($commented -join ', '))
