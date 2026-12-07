import { Component, computed, input } from '@angular/core';
import { ICONS, type IconName, type IconShape } from './icons';

export type IconSize = 'sm' | 'md' | 'lg';

/** A decorative line icon in the current colour; whatever it stands for is said in text. */
@Component({
  selector: 'mu-icon',
  templateUrl: './icon.html',
  styleUrl: './icon.css',
  host: { '[attr.data-size]': 'size()', 'aria-hidden': 'true' },
})
export class Icon {
  readonly name = input.required<IconName>();
  readonly size = input<IconSize>('md');

  protected readonly shape = computed<IconShape>(() => ICONS[this.name()]);
}
