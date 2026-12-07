import { Component, input } from '@angular/core';

/** A band of facts that takes five, three or two columns according to its own width. */
@Component({
  selector: 'mu-stat-strip',
  template: '<div class="grid"><ng-content /></div>',
  styleUrl: './stat-strip.css',
  host: { role: 'group', '[attr.aria-label]': 'label()' },
})
export class StatStrip {
  /** The accessible name of the band. */
  readonly label = input.required<string>();
}
