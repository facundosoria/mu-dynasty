import {
  Component,
  afterNextRender,
  computed,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { Clock } from '@core';
import type { GameEvent } from '@data-access/models';
import { formatTime } from '@shared/util';
import { nextOccurrence } from './next-occurrence';

interface Player {
  readonly zone: string;
  /** When the zones are compared: their difference changes with summer time. */
  readonly now: number;
}

interface Time {
  readonly server: string;
  readonly local: string | null;
}

/**
 * The times of day of an event, in the zone of the server and, once in the browser, in the
 * zone of the player when it reads differently.
 */
@Component({
  selector: 'mu-event-times',
  templateUrl: './event-times.html',
  styleUrl: './event-times.css',
})
export class EventTimes {
  readonly event = input.required<GameEvent>();
  /** IANA zone of the server. */
  readonly timeZone = input.required<string>();

  private readonly clock = inject(Clock);
  /** Unknown on the server. */
  private readonly player = signal<Player | null>(null);

  protected readonly times = computed<readonly Time[]>(() => {
    const player = this.player();
    const alone = this.event().timesOfDay.map((server) => ({ server, local: null }));
    if (!player) return alone;
    const both = alone.map(({ server }) => {
      const instant = nextOccurrence(server, this.timeZone(), player.now);
      return { server, local: formatTime(new Date(instant).toISOString(), player.zone) };
    });
    return both.every(({ server, local }) => server === local) ? alone : both;
  });

  constructor() {
    afterNextRender(() => {
      this.player.set({
        zone: new Intl.DateTimeFormat().resolvedOptions().timeZone,
        now: untracked(this.clock.now),
      });
    });
  }
}
