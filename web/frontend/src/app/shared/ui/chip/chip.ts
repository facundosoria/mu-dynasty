import { Component, model } from '@angular/core';
import { Icon } from '../icon';

/** A filter that is switched on and off. */
@Component({
  selector: 'button[mu-chip]',
  imports: [Icon],
  templateUrl: './chip.html',
  styleUrl: './chip.css',
  host: {
    type: 'button',
    '[attr.aria-pressed]': 'selected()',
    '(click)': 'selected.set(!selected())',
  },
})
export class Chip {
  readonly selected = model(false);
}
