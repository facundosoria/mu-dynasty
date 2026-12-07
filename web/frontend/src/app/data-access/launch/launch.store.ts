import { computed, effect, inject } from '@angular/core';
import { Clock, keepServerValue, toViewState } from '@core';
import { signalStore, withComputed, withHooks, withMethods, withProps } from '@ngrx/signals';
import { toCountdownParts } from '@shared/util';
import type { Launch, SitePhase } from '../generated/models';
import { getLaunchResource } from '../generated/site/site.service';

/** The only source of the phase of the site and of the time of the server. */
export const LaunchStore = signalStore(
  { providedIn: 'root' },
  withProps(() => {
    const resource = keepServerValue<Launch>('mu-launch', (defaultValue) =>
      getLaunchResource(defaultValue ? { defaultValue } : undefined),
    );
    return { _resource: resource, _clock: inject(Clock), viewState: toViewState(resource) };
  }),
  withComputed(({ _resource }) => ({
    _launch: computed(() => (_resource.hasValue() ? _resource.value() : undefined)),
  })),
  withComputed(({ _launch }) => ({
    opensAt: computed(() => _launch()?.opensAt ?? null),
    confirmed: computed(() => _launch()?.confirmed ?? false),
    timeZone: computed(() => _launch()?.timeZone ?? null),
    /** Difference with the clock of the server, taken once for each answer. */
    _offset: computed(() => {
      const launch = _launch();
      return launch ? Date.parse(launch.serverTime) - Date.now() : 0;
    }),
  })),
  withComputed(({ _clock, _offset }) => ({
    /** The time of the server, ticking every second. */
    now: computed(() => _clock.now() + _offset()),
  })),
  withComputed(({ _launch, opensAt, now }) => ({
    remaining: computed(() => {
      const opening = opensAt();
      return toCountdownParts(opening === null ? 0 : Date.parse(opening) - now());
    }),
    /** A confirmed opening happens by itself; a date still to confirm waits for the server. */
    phase: computed((): SitePhase => {
      const launch = _launch();
      if (!launch) return 'pre-launch';
      const reached = launch.confirmed && now() >= Date.parse(launch.opensAt);
      return reached ? 'live' : launch.phase;
    }),
  })),
  withMethods(({ _resource }) => ({
    reload(): void {
      _resource.reload();
    },
  })),
  withHooks({
    onInit({ _offset }) {
      // Reads the offset as soon as an answer arrives, not when a screen first asks.
      effect(() => _offset());
    },
  }),
);
