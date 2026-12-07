import { Component, computed, inject, input } from '@angular/core';
import { Clock } from '@core';
import { formatRelative } from '@shared/util';

/** «Actualizado hace 3 min»: the ranking on screen is a cached one. */
@Component({
  selector: 'mu-ranking-freshness',
  template: `<span i18n
    >Actualizado <time [attr.datetime]="updatedAt()">{{ ago() }}</time></span
  >`,
  styleUrl: './ranking-freshness.css',
})
export class RankingFreshness {
  readonly updatedAt = input.required<string>();

  private readonly clock = inject(Clock);
  protected readonly ago = computed(() => formatRelative(this.updatedAt(), this.clock.now()));
}
