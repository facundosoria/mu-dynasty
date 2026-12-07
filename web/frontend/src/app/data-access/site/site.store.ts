import { computed } from '@angular/core';
import { toViewState } from '@core';
import { signalStore, withComputed, withMethods, withProps } from '@ngrx/signals';
import { getSiteSettingsResource } from '../generated/site/site.service';

/** The settings of the site: tagline, community links, announcement and features. */
export const SiteStore = signalStore(
  { providedIn: 'root' },
  withProps(() => {
    const resource = getSiteSettingsResource();
    return { _resource: resource, viewState: toViewState(resource) };
  }),
  withComputed(({ _resource }) => ({
    _settings: computed(() => (_resource.hasValue() ? _resource.value() : undefined)),
  })),
  withComputed(({ _settings }) => ({
    tagline: computed(() => _settings()?.tagline ?? null),
    community: computed(() => _settings()?.community ?? null),
    announcement: computed(() => _settings()?.announcement ?? null),
    features: computed(() => _settings()?.features ?? null),
    turnstileSiteKey: computed(() => _settings()?.turnstileSiteKey ?? null),
  })),
  withMethods(({ _resource }) => ({
    reload(): void {
      _resource.reload();
    },
  })),
);
