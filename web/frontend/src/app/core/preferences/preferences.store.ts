import { inject } from '@angular/core';
import { patchState, signalStore, withMethods, withState } from '@ngrx/signals';
import { StorageService } from '../platform/storage.service';

export interface Preferences {
  readonly dismissedAnnouncementId: string | null;
  readonly reducedMotion: boolean;
}

const KEY = 'preferences';
const DEFAULTS: Preferences = { dismissedAnnouncementId: null, reducedMotion: false };

/** What was stored may be old or edited by hand: each value is checked. */
function restore(storage: StorageService): Preferences {
  const stored: Partial<Record<keyof Preferences, unknown>> =
    storage.get<Partial<Preferences> | null>(KEY, null) ?? {};
  const { dismissedAnnouncementId: id, reducedMotion } = stored;
  return {
    dismissedAnnouncementId: typeof id === 'string' ? id : DEFAULTS.dismissedAnnouncementId,
    reducedMotion: typeof reducedMotion === 'boolean' ? reducedMotion : DEFAULTS.reducedMotion,
  };
}

export const PreferencesStore = signalStore(
  { providedIn: 'root' },
  withState<Preferences>(() => restore(inject(StorageService))),
  withMethods((store, storage = inject(StorageService)) => {
    const save = (change: Partial<Preferences>): void => {
      patchState(store, change);
      storage.set(KEY, {
        dismissedAnnouncementId: store.dismissedAnnouncementId(),
        reducedMotion: store.reducedMotion(),
      } satisfies Preferences);
    };
    return {
      dismissAnnouncement(id: string): void {
        save({ dismissedAnnouncementId: id });
      },
      setReducedMotion(value: boolean): void {
        save({ reducedMotion: value });
      },
    };
  }),
);
