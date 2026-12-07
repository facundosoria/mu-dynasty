import { Component, computed, input } from '@angular/core';
import type { ClassFamily } from '@data-access/models';
import { CLASS_ICONS } from './class-icons';

/**
 * The drawing of a class family, decorative. Whoever uses it sizes it with
 * `--class-icon-size`.
 */
@Component({
  selector: 'mu-class-icon',
  template: `<svg
    viewBox="0 0 24 24"
    focusable="false"
    fill="none"
    stroke="currentColor"
    stroke-width="1.8"
    stroke-linecap="round"
    stroke-linejoin="round"
  >
    @for (path of paths(); track path) {
      <path [attr.d]="path" />
    }
  </svg>`,
  styleUrl: './class-icon.css',
  host: { 'aria-hidden': 'true', '[attr.data-family]': 'family()' },
})
export class ClassIcon {
  readonly family = input.required<ClassFamily>();
  protected readonly paths = computed(() => CLASS_ICONS[this.family()]);
}
