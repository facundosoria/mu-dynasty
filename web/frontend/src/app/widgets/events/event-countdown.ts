import { Component, computed, input } from '@angular/core';
import type { GameEvent } from '@data-access/models';
import { Badge, Countdown } from '@shared/ui';
import { toCountdownParts } from '@shared/util';
import { describeTimeUntil } from './describe-time-until';
import { eventStatus } from './event-status';

/** The name of an event and how long until it starts. It has no timer of its own. */
@Component({
  selector: 'mu-event-countdown',
  imports: [Badge, Countdown],
  templateUrl: './event-countdown.html',
  styleUrl: './event-countdown.css',
  host: { '[attr.data-variant]': 'variant()' },
})
export class EventCountdown {
  readonly event = input.required<GameEvent>();
  /** The time of the server in milliseconds. */
  readonly now = input.required<number>();
  readonly variant = input<'inline' | 'card'>('inline');

  protected readonly status = computed(() => eventStatus(this.event(), this.now()));

  private readonly startsAt = computed(() => Date.parse(this.event().nextStartsAt ?? ''));

  protected readonly until = computed(() => describeTimeUntil(this.startsAt(), this.now()));

  protected readonly remaining = computed(() => toCountdownParts(this.startsAt() - this.now()));

  protected readonly countdownLabel = computed(() => $localize`Falta para ${this.event().name}`);
}
