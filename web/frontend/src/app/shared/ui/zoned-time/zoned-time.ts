import {
  Component,
  afterNextRender,
  booleanAttribute,
  computed,
  input,
  signal,
} from '@angular/core';
import { formatDate, formatTime } from '@shared/util';

/**
 * An instant in a given zone and, once in the browser, in the zone of the player. The only
 * place that deals with the two zones.
 */
@Component({
  selector: 'mu-zoned-time',
  templateUrl: './zoned-time.html',
  styleUrl: './zoned-time.css',
  host: { '[class.has-date]': 'showDate()' },
})
export class ZonedTime {
  /** ISO 8601. */
  readonly instant = input.required<string>();
  readonly timeZone = input.required<string>();
  /** How the zone is called, for example «hora de Argentina». */
  readonly zoneLabel = input.required<string>();
  readonly showDate = input(false, { transform: booleanAttribute });

  /** Unknown on the server. */
  private readonly playerZone = signal<string | null>(null);

  protected readonly given = computed(() => {
    const time = formatTime(this.instant(), this.timeZone());
    return this.showDate() ? `${this.day(this.timeZone())}, ${time}` : time;
  });

  protected readonly local = computed(() => {
    const zone = this.playerZone();
    if (zone === null) return null;
    const time = formatTime(this.instant(), zone);
    if (!this.showDate()) return time;
    // The date is repeated only when it is another day where the player is.
    const day = this.day(zone);
    return day === this.day(this.timeZone()) ? time : `${day}, ${time}`;
  });

  constructor() {
    afterNextRender(() => {
      this.playerZone.set(new Intl.DateTimeFormat().resolvedOptions().timeZone);
    });
  }

  private day(zone: string): string {
    return formatDate(this.instant(), 'day-month', zone);
  }
}
