import { Component, computed, inject, input } from '@angular/core';
import { LaunchStore } from '@data-access/launch';
import { EmptyState } from '@shared/ui';
import { DEFAULT_TIME_ZONE, formatDate } from '@shared/util';
import { LaunchCountdown } from '@widgets/launch';

/**
 * A list of the ranking without anybody. Before the opening it says when it starts; after it,
 * the title and the content say what to do.
 */
@Component({
  selector: 'mu-ranking-empty',
  imports: [EmptyState, LaunchCountdown],
  template: `<mu-empty-state [title]="heading()" icon="crown">
    @if (beforeLaunch()) {
      <p>{{ opening() }}</p>
      @if (launch.opensAt()) {
        <mu-launch-countdown [remaining]="launch.remaining()" size="md" />
      }
    } @else {
      <ng-content />
    }
  </mu-empty-state>`,
  styleUrl: './ranking-empty.css',
})
export class RankingEmpty {
  /** The title once the server is open. */
  readonly title = input.required<string>();

  protected readonly launch = inject(LaunchStore);

  protected readonly beforeLaunch = computed(() => this.launch.phase() === 'pre-launch');
  protected readonly heading = computed(() =>
    this.beforeLaunch() ? $localize`El ranking arranca con la apertura` : this.title(),
  );
  protected readonly opening = computed(() => {
    const opensAt = this.launch.opensAt();
    if (opensAt === null || !this.launch.confirmed()) return $localize`Fecha a confirmar`;
    const date = formatDate(opensAt, 'long', this.launch.timeZone() ?? DEFAULT_TIME_ZONE);
    return $localize`Apertura: ${date}:date:`;
  });
}
