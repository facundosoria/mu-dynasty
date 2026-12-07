/* LEGACY ORACLE: verbatim copy of docs/wiki/js/stats.js. Do not edit.
 * Copied on 2026-11-30 from git blob 8fbf2843d421aad4547eecfe00ee9d8fc4389b89
 * (last commit f30a757126f7195d099ebcf8c36994df7d0de4d1). legacy-in-sync.spec.ts fails when
 * the two files differ below this comment.
 */
/**
 * Motor de calculo de la wiki.
 *
 * Cada funcion es un port literal del servidor, con la fuente citada. Las tablas NO se
 * escriben aca: vienen en wiki-data.json, parseadas del C# por Build-WikiData.ps1, para que
 * la wiki no pueda quedar desfasada del balance real.
 *
 * Detalle importante: el servidor hace division ENTERA en varias de estas formulas (son ints
 * en C#). Se replica con Math.trunc, no con division flotante, porque la diferencia se nota:
 * (37 * 12 / 59) es 7 en el servidor, no 7,52.
 */

let T = null;

export function initTables(tables) { T = tables; }

const tr = Math.trunc;

/** Nivel maximo de refinamiento. */
export const MAX_LEVEL = 15;

/**
 * Cuanto suma un item excellent sobre su propio valor base, como fraccion de el.
 * Fuente: ItemPowerUpFactory.GetExcellentBonusFactor.
 * Va de 0,25 en +0 a 0,75 en +15, con curva back-loaded: un excellent sin refinar casi no se
 * distingue de uno comun, y refinarlo es la inversion obvia.
 */
export function excellentFactor(level) {
    const { baseBonus, bonusPerRefinement, curveRatio } = T.excellent;
    const l = Math.min(level, MAX_LEVEL);
    const curve = (Math.pow(curveRatio, l) - 1) / (Math.pow(curveRatio, MAX_LEVEL) - 1);
    return baseBonus + bonusPerRefinement * curve;
}

/** Drop level efectivo, que sube con el refinamiento. Fuente: ItemExtensions.CalculateDropLevel. */
function effectiveDropLevel(item, level, exc, anc) {
    // Books grow by one drop level per item level, everything else by three (BuiltInItemStatProfiles).
    return item.dropLevel + (item.weaponType === 'Libro' ? 1 : 3) * level + (anc ? 30 : exc ? 25 : 0);
}

function ancientDropLevel(item) { return item.dropLevel + 30; }

/**
 * Dano de un arma. El bonus plano es igual para todas (tabla de refinamiento); lo que
 * diferencia a un arma de tier alto es el rise, no esto.
 * Fuente: Weapons.cs DamageIncreaseByLevel + ItemPowerUpFactory (excellent/ancient).
 */
export function weaponDamage(item, level, exc, anc, optionLevel = 0) {
    let add = T.damageIncreaseByLevel[level] + optionLevel * 4;
    if (exc || anc) {
        add += tr(item.minDamage * excellentFactor(level));
    }
    if (anc) {
        add += 5 + tr(ancientDropLevel(item) / 40);
    }
    return { min: item.minDamage + add, max: item.maxDamage + add };
}

/**
 * Excellent part of a magic (or scepter) rise. The server works on twice the rise and halves
 * the result with integer divisions. Books are not proportional: they keep the profile terms.
 * Source: ItemPowerUpFactory.AddParts.
 */
function excellentMagicRise(item, base, level) {
    const doubled = base * 2;
    const part = item.weaponType === 'Libro'
        ? tr(doubled * 25 / item.dropLevel) + 5
        : tr(doubled * excellentFactor(level));
    return tr(part / 2);
}

/**
 * Porcentaje de rise del arma: el escalado que realmente separa un tier de otro.
 * Fuente: Weapons.cs AddWeaponRise / AddMagicRise + WeaponRiseIncreaseByLevel por tier.
 */
export function weaponRise(item, level, exc, anc) {
    if (!item.riseKind || item.riseKind === 'none') return null;
    const table = item.riseKind === 'weapon' ? T.weaponRiseByLevel : T.magicRiseByLevel;
    const row = table[item.tier - 1] || table[table.length - 1];
    let value = item.riseBase + (row[level] || 0);
    if (exc || anc) {
        value += item.riseKind === 'magic'
            ? excellentMagicRise(item, item.riseBase, level)
            : item.riseBase * excellentFactor(level);
    }
    if (anc && item.riseKind === 'magic') {
        value += tr((2 + tr(ancientDropLevel(item) / 60)) / 2);
    }
    return value;
}

/**
 * Rise magico adicional de las "espadas magicas" del Magic Gladiator (skill PowerSlash):
 * el servidor les da rise fisico Y magico, porque funcionan como espada y como staff.
 * Fuente: Weapons.cs, rama PowerSlash -> AddMagicRise(item, dropLevel, Stats.StaffRise).
 */
export function magicRiseOfHybrid(item, level, exc, anc) {
    if (!item.magicRiseBase) return null;
    const row = T.magicRiseByLevel[item.tier - 1] || T.magicRiseByLevel[T.magicRiseByLevel.length - 1];
    let value = item.magicRiseBase + (row[level] || 0);
    if (exc || anc) value += excellentMagicRise(item, item.magicRiseBase, level);
    return value;
}

/** El cetro del DL suma ademas el ScepterRise clasico, derivado de su magic power. */
export function scepterRise(item, level, exc) {
    if (!item.scepterRise) return null;
    const table = item.magicPower % 2 === 0 ? T.scepterRiseEven : T.scepterRiseOdd;
    let value = item.scepterRise + (table[level] || 0);
    if (exc) value += excellentMagicRise(item, tr(item.scepterRise), level);
    return value;
}

/**
 * Defensa base de una pieza de armadura.
 * Fuente: ArmorInitializerBase DefenseIncreaseByLevel + ItemPowerUpFactory:353.
 * Ojo: la defensa que muestra el juego es la MITAD de esta
 * (CharacterClassInitialization: DefenseFinal += 0.5 * DefenseBase).
 */
export function armorDefense(item, level, exc, anc, optionLevel = 0) {
    const isShield = item.kind === 'shield';
    // Third wings (level 400) have their own table: WingsInitializerBase.CreateWing.
    const wingTable = item.requirements?.level === 400 ? T.wingDefenseByLevelThird : T.wingDefenseByLevel;
    const table = isShield ? T.shieldDefenseByLevel
        : item.kind === 'wing' ? wingTable
            : T.defenseIncreaseByLevel;
    let value = (item.defense || 0) + table[level] + optionLevel * 4;
    // Shields get no excellent defense, only the ancient part (ItemPowerUpFactory: proportional false).
    if (exc || anc) {
        const add = isShield ? 0 : tr((item.defense || 0) * excellentFactor(level));
        value += add;
        if (anc && !isShield) {
            const ad = ancientDropLevel(item);
            value += 2 + tr(((item.defense || 0) + add) * 3 / ad) + tr(ad / 30);
        }
        if (anc && isShield) {
            value += 2 + tr(((item.defense || 0) + level) * 20 / ancientDropLevel(item));
        }
    }
    return value;
}

/** Tasa de defensa de un escudo. Su bonus de excellent sigue la formula vieja en el servidor. */
export function shieldDefenseRate(item, level, exc, anc, optionLevel = 0) {
    if (!item.defenseRate) return null;
    let value = item.defenseRate + T.defenseIncreaseByLevel[level] + optionLevel * 5;
    if (exc || anc) value += tr(item.defenseRate * 25 / item.dropLevel) + 5;
    return value;
}

/** Durabilidad. Fuente: ItemExtensions (+20 ancient, +15 excellent). */
export function durability(item, level, exc, anc) {
    return (item.durability || 0) + T.durabilityByLevel[level] + (anc ? 20 : exc ? 15 : 0);
}

/**
 * Requisito de un stat, que sube con el refinamiento.
 * Fuente: ItemExtensions.CalculateRequirement.
 */
export function requirement(item, baseValue, level, exc, anc, isEnergy = false) {
    if (!baseValue) return 0;
    const dl = effectiveDropLevel(item, level, exc, anc);
    const percent = isEnergy && item.weaponType !== 'Libro' ? 4 : 3;
    return tr(percent * dl * baseValue / 100) + 20;
}

/** Only the strength requirement grows with the item option: 5 per level on armor, 4 elsewhere. */
export function strengthRequirement(item, level, exc, anc, optionLevel = 0) {
    const value = requirement(item, item.requirements.strength, level, exc, anc);
    const perOption = ['armor', 'gloves', 'boots'].includes(item.kind) ? 5 : 4;
    return value ? value + optionLevel * perOption : 0;
}

/**
 * Multiplicador de defensa por set completo. Usa el nivel MINIMO del set: si una sola pieza
 * queda por debajo de +10, el set entero no cobra nada.
 * Fuente: ArmorInitializerBase.BuildSets + ItemPowerUpFactory (seleccion del grupo).
 */
export function setBonusMultiplier(minimumLevel) {
    if (minimumLevel < T.setBonusMinimumLevel) return 1;
    return 1 + (minimumLevel - (T.setBonusMinimumLevel - 1)) * T.setBonusPerLevel;
}

/** Defensa que muestra el cliente: la mitad de la base. */
export function displayedDefense(baseDefense) {
    return baseDefense * T.defenseDisplayFactor;
}

/**
 * Todas las estadisticas de un item en una configuracion dada, listas para renderizar.
 * Devuelve una lista de { key, label, value, delta, accent, suffix }.
 */
export function computeStats(item, cfg) {
    const { level = 0, excellent = false, ancient = false, option = 0 } = cfg;
    const base = { level: 0, excellent: false, ancient: false, option: 0 };
    const rows = [];

    const push = (label, value, baseValue, opts = {}) => {
        rows.push({
            label,
            value,
            delta: baseValue === null || baseValue === undefined ? null : value - baseValue,
            ...opts,
        });
    };

    if (item.kind === 'weapon' && item.minDamage > 0) {
        const now = weaponDamage(item, level, excellent, ancient, option);
        const zero = weaponDamage(item, base.level, false, false, 0);
        push('Dano minimo', now.min, zero.min, { accent: true });
        push('Dano maximo', now.max, zero.max, { accent: true });
    }

    const rise = weaponRise(item, level, excellent, ancient);
    if (rise !== null) {
        const zero = weaponRise(item, 0, false, false);
        push(item.riseKind === 'magic' ? 'Rise magico' : 'Rise de arma', round1(rise), round1(zero),
            { suffix: '%', accent: true, highlight: true });
    }

    const hybrid = magicRiseOfHybrid(item, level, excellent, ancient);
    if (hybrid !== null) {
        push('Rise magico', round1(hybrid), round1(magicRiseOfHybrid(item, 0, false, false)),
            { suffix: '%', accent: true, highlight: true });
    }

    const scepter = scepterRise(item, level, excellent);
    if (scepter !== null) {
        push('Scepter rise', round1(scepter), round1(scepterRise(item, 0, false)), { suffix: '%' });
    }

    if (item.kind === 'weapon' && item.attackSpeed) {
        push('Velocidad de ataque', item.attackSpeed, null);
    }

    if (['armor', 'shield', 'gloves', 'boots', 'wing'].includes(item.kind)) {
        const now = armorDefense(item, level, excellent, ancient, option);
        const zero = armorDefense(item, 0, false, false, 0);
        push('Defensa base', now, zero, { accent: true });
        push('Defensa mostrada', round1(displayedDefense(now)), round1(displayedDefense(zero)));
        const rate = shieldDefenseRate(item, level, excellent, ancient, option);
        if (rate !== null) push('Tasa de defensa', rate, shieldDefenseRate(item, 0, false, false, 0));
    }

    if (item.kind === 'wing') {
        if (item.damageIncrease) push('Aumento de dano', item.damageIncrease, null, { suffix: '%' });
        if (item.damageAbsorb) push('Absorcion', item.damageAbsorb, null, { suffix: '%' });
    }

    const req = item.requirements || {};

    // Orbs and scrolls can't be refined: the server stores and compares their requirements as they are.
    if (item.kind === 'orb') {
        if (req.level) push('Nivel requerido', req.level, null);
        if (req.strength) push('Fuerza', req.strength, null);
        if (req.agility) push('Agilidad', req.agility, null);
        if (req.energy) push('Energia', req.energy, null);
        if (req.leadership) push('Comando', req.leadership, null);
        return rows;
    }

    push('Durabilidad', durability(item, level, excellent, ancient), durability(item, 0, false, false));

    if (req.level) push('Nivel requerido', req.level, null);
    if (req.strength) push('Fuerza', strengthRequirement(item, level, excellent, ancient, option), strengthRequirement(item, 0, false, false));
    if (req.agility) push('Agilidad', requirement(item, req.agility, level, excellent, ancient), requirement(item, req.agility, 0, false, false));
    if (req.energy) push('Energia', requirement(item, req.energy, level, excellent, ancient, true), requirement(item, req.energy, 0, false, false, true));
    if (req.vitality) push('Vitalidad', requirement(item, req.vitality, level, excellent, ancient), requirement(item, req.vitality, 0, false, false));
    if (req.leadership) push('Comando', requirement(item, req.leadership, level, excellent, ancient), requirement(item, req.leadership, 0, false, false));

    return rows;
}

/** Serie principal del item a lo largo de los 16 niveles, para los graficos. */
export function progression(item, cfg) {
    const values = [];
    for (let l = 0; l <= MAX_LEVEL; l++) {
        if (item.kind === 'weapon' && item.minDamage > 0) {
            values.push(weaponDamage(item, l, cfg.excellent, cfg.ancient, cfg.option).max);
        } else if (item.defense !== undefined && item.defense !== null) {
            values.push(armorDefense(item, l, cfg.excellent, cfg.ancient, cfg.option));
        } else {
            values.push(weaponRise(item, l, cfg.excellent, cfg.ancient) || 0);
        }
    }
    return values;
}

export function round1(v) {
    return v === null || v === undefined ? v : Math.round(v * 10) / 10;
}
