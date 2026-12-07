import { Component, booleanAttribute, input } from '@angular/core';

export type BadgeTone = 'amethyst' | 'rose' | 'neutral' | 'success' | 'warning';

/** A short label. Its meaning is in its text, never only in its colour. */
@Component({
  selector: 'mu-badge',
  template: '<ng-content />',
  styleUrl: './badge.css',
  host: { '[attr.data-tone]': 'tone()', '[class.is-solid]': 'solid()' },
})
export class Badge {
  readonly tone = input<BadgeTone>('amethyst');
  readonly solid = input(false, { transform: booleanAttribute });
}
