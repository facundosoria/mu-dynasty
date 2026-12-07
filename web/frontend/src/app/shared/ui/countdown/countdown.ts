import { Component, computed, input } from '@angular/core';
import type { CountdownParts } from '@shared/util';
import { RollingDigit } from '../rolling-digit';

export type CountdownSize = 'md' | 'lg';

type Unit = keyof CountdownParts;

const UNITS: readonly Unit[] = ['days', 'hours', 'minutes', 'seconds'];

interface Cell {
  readonly unit: Unit;
  readonly label: string;
  /** Places are counted from the right, so a digit keeps its identity when one is added. */
  readonly digits: readonly { readonly place: number; readonly value: string }[];
}

function days(count: number): string {
  return count === 1 ? $localize`1 día` : $localize`${count}:count: días`;
}

function hours(count: number): string {
  return count === 1 ? $localize`1 hora` : $localize`${count}:count: horas`;
}

function minutes(count: number): string {
  return count === 1 ? $localize`1 minuto` : $localize`${count}:count: minutos`;
}

/** The time left, in four cells. It knows nothing about dates. */
@Component({
  selector: 'mu-countdown',
  imports: [RollingDigit],
  templateUrl: './countdown.html',
  styleUrls: ['../cut-surface.css', './countdown.css'],
  host: { '[attr.data-size]': 'size()' },
})
export class Countdown {
  readonly remaining = input.required<CountdownParts>();
  /** What is being counted down; it names the timer. */
  readonly label = input.required<string>();
  readonly size = input<CountdownSize>('md');

  protected readonly cells = computed<readonly Cell[]>(() => {
    const parts = this.remaining();
    const labels: Record<Unit, string> = {
      days: $localize`Días`,
      hours: $localize`Horas`,
      minutes: $localize`Minutos`,
      seconds: $localize`Segundos`,
    };
    return UNITS.map((unit) => {
      const text = String(parts[unit]).padStart(2, '0');
      const digits = Array.from(text, (value, index) => ({ place: text.length - index, value }));
      return { unit, label: labels[unit], digits };
    });
  });

  private readonly days = computed(() => this.remaining().days);
  private readonly hours = computed(() => this.remaining().hours);
  private readonly minutes = computed(() => this.remaining().minutes);

  /** Leaves the seconds out, so a screen reader hears it once a minute. */
  protected readonly spoken = computed(() => {
    const time = [days(this.days()), hours(this.hours()), minutes(this.minutes())].join(', ');
    return `${this.label()}: ${time}`;
  });
}
