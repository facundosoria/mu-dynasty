import { Component, computed, input } from '@angular/core';
import type { ServerStatus } from '@data-access/models';
import { assertNever, formatNumber } from '@shared/util';

/** A dot and what it means. The colour never says anything the text does not. */
@Component({
  selector: 'mu-server-status-pill',
  template: `<span class="dot" aria-hidden="true"></span><span>{{ text() }}</span>`,
  styleUrl: './server-status-pill.css',
  host: {
    'aria-live': 'polite',
    '[attr.data-state]': "status()?.state ?? 'unknown'",
  },
})
export class ServerStatusPill {
  /** Null when the state could not be found out. */
  readonly status = input.required<ServerStatus | null>();
  readonly showPlayers = input(true);

  protected readonly text = computed(() => {
    const status = this.status();
    if (!status) return $localize`Estado no disponible`;
    switch (status.state) {
      case 'online':
        return this.online(status.playersOnline);
      case 'offline':
        return $localize`Fuera de línea`;
      case 'maintenance':
        return $localize`En mantenimiento`;
      default:
        return assertNever(status.state);
    }
  });

  private online(players: number): string {
    if (!this.showPlayers()) return $localize`En línea`;
    const count = formatNumber(players);
    return players === 1
      ? $localize`En línea · 1 jugador`
      : $localize`En línea · ${count}:count: jugadores`;
  }
}
