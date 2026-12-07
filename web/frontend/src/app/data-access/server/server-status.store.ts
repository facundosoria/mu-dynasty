import { computed } from '@angular/core';
import { keepServerValue, pollWhileVisible, toViewState } from '@core';
import { signalStore, withComputed, withMethods, withProps } from '@ngrx/signals';
import type { ServerStatus } from '../generated/models';
import { getServerStatusResource } from '../generated/server/server.service';

export const STATUS_POLL_MS = 30_000;

/** The state of the game server, refreshed while the tab is visible. */
export const ServerStatusStore = signalStore(
  { providedIn: 'root' },
  withProps(() => {
    const resource = keepServerValue<ServerStatus>('mu-server-status', (defaultValue) =>
      getServerStatusResource(defaultValue ? { defaultValue } : undefined),
    );
    pollWhileVisible(resource, STATUS_POLL_MS);
    return { _resource: resource, viewState: toViewState(resource) };
  }),
  withComputed(({ _resource }) => ({
    status: computed(() => (_resource.hasValue() ? _resource.value() : null)),
  })),
  withComputed(({ status }) => ({
    isOnline: computed(() => status()?.state === 'online'),
    playersOnline: computed(() => status()?.playersOnline ?? 0),
  })),
  withMethods(({ _resource }) => ({
    reload(): void {
      _resource.reload();
    },
  })),
);
