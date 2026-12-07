import { Component, computed, input } from '@angular/core';
import { Disclosure } from '@shared/ui';
import { formatNumber } from '@shared/util';
import {
  MAX_LEVEL,
  dealsDamage,
  excellentFactor,
  setBonusMultiplier,
  type WikiItem,
  type WikiTables,
} from '../domain';
import { multiplier, percent } from '../shared/texts';

/** The share of its own value excellent adds at a level, as a whole percentage. */
export function excellentShare(tables: WikiTables, level: number): string {
  return percent(Math.round(excellentFactor(tables, level) * 100));
}

function excellentRule(tables: WikiTables): string {
  const from = excellentShare(tables, 0);
  const to = excellentShare(tables, MAX_LEVEL);
  const ratio = multiplier(tables.excellent.curveRatio);
  return $localize`Excellent suma una parte del valor propio del item que crece con el nivel: del ${from} en +0 al ${to} en +${MAX_LEVEL}. Cada nivel pesa ${ratio} respecto del anterior.`;
}

function defenseRules(tables: WikiTables): readonly string[] {
  const minimum = tables.setBonusMinimumLevel;
  const from = multiplier(setBonusMultiplier(tables, minimum));
  const to = multiplier(setBonusMultiplier(tables, MAX_LEVEL));
  const shown = formatNumber(tables.defenseDisplayFactor);
  return [
    $localize`La defensa es la base del item más el extra de su nivel.`,
    $localize`La defensa mostrada es la base multiplicada por ${shown}.`,
    $localize`El set completo, con todas las piezas en +${minimum} o más, multiplica la defensa: de ${from} a ${to}.`,
  ];
}

/** How the figures of an item are worked out, in words for a player. */
export function calculationRules(tables: WikiTables, item: WikiItem): readonly string[] {
  const rules: string[] = [];
  if (dealsDamage(item)) {
    rules.push(
      $localize`El daño es el daño base del item más el extra de su nivel.`,
      $localize`El rise parte de ${percent(item.riseBase)} por ser de tier ${item.tier} y suma la curva de cada nivel.`,
    );
  } else if ('defense' in item && item.defense) {
    rules.push(...defenseRules(tables));
  }
  return [...rules, excellentRule(tables)];
}

@Component({
  selector: 'mu-calculation',
  imports: [Disclosure],
  template: `<mu-disclosure i18n-summary summary="Cómo se calcula">
    <ul class="mu-stack">
      @for (rule of rules(); track rule) {
        <li>{{ rule }}</li>
      }
    </ul>
    <p i18n>
      El cliente actual todavía no muestra el rise: el servidor lo aplica, pero el tooltip del juego
      calcula el poder mágico y la parte excellent con las fórmulas originales, así que en esos
      valores puede no coincidir con lo que ves acá.
    </p>
  </mu-disclosure>`,
  styles: `
    @layer components {
      ul {
        --stack-gap: var(--mu-space-2);

        padding-inline-start: var(--mu-space-6);
      }

      p {
        margin-block-start: var(--mu-space-3);
      }
    }
  `,
})
export class Calculation {
  readonly item = input.required<WikiItem>();
  readonly tables = input.required<WikiTables>();
  protected readonly rules = computed(() => calculationRules(this.tables(), this.item()));
}
