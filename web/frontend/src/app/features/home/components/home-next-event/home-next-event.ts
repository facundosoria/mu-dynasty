import { Component, effect, inject, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { keepServerValue, toViewState } from '@core';
import { getNextEventResource } from '@data-access/events';
import { LaunchStore } from '@data-access/launch';
import type { NextEvent } from '@data-access/models';
import { AsyncView, LoadingTemplate, ReadyTemplate } from '@shared/ui/async-view';
import { Link, PreloadOnIntent } from '@shared/ui/link';
import { Panel } from '@shared/ui/panel';
import { Skeleton } from '@shared/ui/skeleton';
import { EventCountdown, eventStatus } from '@widgets/events';
import { hidesWithoutContent } from '../hides-without-content';

/** The next event of the game, once the server is live. Without one there is no block. */
@Component({
  selector: 'mu-home-next-event',
  imports: [
    AsyncView,
    EventCountdown,
    Link,
    LoadingTemplate,
    Panel,
    PreloadOnIntent,
    ReadyTemplate,
    RouterLink,
    Skeleton,
  ],
  templateUrl: './home-next-event.html',
  styleUrls: ['../home-block.css', './home-next-event.css'],
})
export class HomeNextEvent {
  protected readonly launch = inject(LaunchStore);

  protected readonly next = keepServerValue<NextEvent>('mu-home-next-event', (defaultValue) =>
    getNextEventResource(defaultValue ? { defaultValue } : undefined),
  );
  protected readonly state = toViewState(this.next, { isEmpty: ({ event }) => event === null });
  protected readonly shown = hidesWithoutContent(
    this.state,
    'The home page left out its next event',
  );

  constructor() {
    // The occurrence that was already asked to be replaced: once, whatever the answer is.
    let replaced: string | null = null;
    effect(() => {
      const state = this.state();
      const event = state.status === 'ready' ? state.value.event : null;
      if (!event || eventStatus(event, this.launch.now()) !== 'over') return;
      const occurrence = `${event.id} ${String(event.nextStartsAt)}`;
      if (replaced === occurrence) return;
      replaced = occurrence;
      untracked(() => this.next.reload());
    });
  }
}
