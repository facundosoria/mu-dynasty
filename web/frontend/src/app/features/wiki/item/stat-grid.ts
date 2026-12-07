import { Component, computed, input } from '@angular/core';
import { Stat } from '@shared/ui';
import type { StatRow } from '../domain';
import { statText } from './stat-labels';

/** The stats of an item in the chosen configuration, each with what it gains over +0. */
@Component({
  selector: 'mu-stat-grid',
  imports: [Stat],
  template: `<ul role="list" aria-label="Stats" i18n-aria-label>
    @for (stat of texts(); track stat.key) {
      <li [attr.data-stat]="stat.key" [attr.data-emphasis]="stat.emphasis">
        @for (value of [stat.value]; track value) {
          <mu-stat animate.enter="mu-enter-fade" [label]="stat.label" [value]="value" />
        }
        <p class="delta">
          @if (stat.delta; as delta) {
            <ng-container i18n>{{ delta }} vs +0</ng-container>
          }
        </p>
      </li>
    }
  </ul>`,
  styleUrl: './stat-grid.css',
})
export class StatGrid {
  readonly stats = input.required<readonly StatRow[]>();
  protected readonly texts = computed(() => this.stats().map(statText));
}
