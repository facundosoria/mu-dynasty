import { Component, computed, input } from '@angular/core';
import { Badge } from '@shared/ui/badge';
import { ZonedTime } from '@shared/ui/zoned-time';
import { DEFAULT_TIME_ZONE } from '@shared/util';
import { openingDate } from './opening-date';

export type LaunchSize = 'md' | 'lg';

/** The date of the opening, as the approved design sets it. */
@Component({
  selector: 'mu-launch-date',
  imports: [Badge, ZonedTime],
  templateUrl: './launch-date.html',
  styleUrl: './launch-date.css',
  host: { '[attr.data-size]': 'size()' },
})
export class LaunchDate {
  /** ISO 8601. */
  readonly opensAt = input.required<string>();
  readonly confirmed = input.required<boolean>();
  /** IANA zone of the server. */
  readonly timeZone = input.required<string>();
  readonly size = input<LaunchSize>('lg');

  protected readonly date = computed(() => openingDate(this.opensAt(), this.timeZone()));

  protected readonly zoneLabel = computed(() =>
    this.timeZone() === DEFAULT_TIME_ZONE
      ? $localize`hora de Argentina`
      : $localize`hora del servidor`,
  );
}
