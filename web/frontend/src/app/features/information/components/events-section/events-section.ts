import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, effect, input, output, untracked } from '@angular/core';
import type { EventSchedule, GameEventKind } from '@data-access/models';
import {
  AsyncView,
  Badge,
  EmptyState,
  EmptyTemplate,
  LoadingTemplate,
  ReadyTemplate,
  Table,
} from '@shared/ui';
import type { ViewState } from '@shared/util';
import { injectAtLeast } from '@widgets/content';
import { EventCountdown, EventTimes, eventStatus } from '@widgets/events';
import { TableSkeleton } from '../table-skeleton/table-skeleton';

const KINDS: Record<GameEventKind, string> = {
  'mini-game': $localize`Minijuego`,
  invasion: $localize`Invasión`,
  boost: $localize`Bonus`,
  other: $localize`Evento`,
};

@Component({
  selector: 'mu-events-section',
  imports: [
    AsyncView,
    Badge,
    EmptyState,
    EmptyTemplate,
    EventCountdown,
    EventTimes,
    LoadingTemplate,
    NgTemplateOutlet,
    ReadyTemplate,
    Table,
    TableSkeleton,
  ],
  templateUrl: './events-section.html',
  styleUrl: './events-section.css',
})
export class EventsSection {
  readonly state = input.required<ViewState<EventSchedule>>();
  /** The time of the server in milliseconds. */
  readonly now = input.required<number>();
  readonly retry = output();
  /** An announced start is past: the calendar has to be asked for again. */
  readonly outdated = output();

  protected readonly kinds = KINDS;
  /** A table needs room; narrower, the same events are a list. */
  protected readonly asTable = injectAtLeast('md');

  private readonly past = computed(() => {
    const state = this.state();
    if (state.status !== 'ready') return '';
    return state.value.events
      .filter((event) => eventStatus(event, this.now()) === 'over')
      .map((event) => `${event.id}@${String(event.nextStartsAt)}`)
      .join();
  });

  constructor() {
    // `past` changes only when another start goes by, so each one asks once.
    effect(() => {
      if (this.past() !== '') {
        untracked(() => {
          this.outdated.emit();
        });
      }
    });
  }
}
