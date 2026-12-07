import { Component, input } from '@angular/core';
import { Countdown } from '@shared/ui/countdown';
import type { CountdownParts } from '@shared/util';
import type { LaunchSize } from './launch-date';

/** The countdown to the opening: `mu-countdown` with the name of what it counts. */
@Component({
  selector: 'mu-launch-countdown',
  imports: [Countdown],
  template: `<mu-countdown
    [remaining]="remaining()"
    [size]="size()"
    label="Falta para la apertura"
    i18n-label
  />`,
  styles: ':host { display: block; }',
})
export class LaunchCountdown {
  readonly remaining = input.required<CountdownParts>();
  readonly size = input<LaunchSize>('lg');
}
