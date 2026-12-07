import { Component, input } from '@angular/core';

export type OrnamentVariant = 'diamond' | 'line';

/** A decorative separator. */
@Component({
  selector: 'mu-ornament',
  templateUrl: './ornament.html',
  styleUrl: './ornament.css',
  host: { '[attr.data-variant]': 'variant()', 'aria-hidden': 'true' },
})
export class Ornament {
  readonly variant = input<OrnamentVariant>('diamond');
}
