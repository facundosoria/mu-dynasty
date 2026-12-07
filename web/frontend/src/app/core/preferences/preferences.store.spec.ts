import { TestBed } from '@angular/core/testing';
import { StorageService } from '../platform/storage.service';
import { PreferencesStore } from './preferences.store';

/** A storage in memory, standing for the one of the browser across reloads. */
function memory(initial: Record<string, unknown> = {}) {
  const values = new Map(Object.entries(initial));
  return {
    values,
    get: <T>(key: string, fallback: T): T => (values.get(key) as T | undefined) ?? fallback,
    set: (key: string, value: unknown) => values.set(key, value),
  };
}

function storeWith(storage: object) {
  TestBed.resetTestingModule();
  TestBed.configureTestingModule({ providers: [{ provide: StorageService, useValue: storage }] });
  return TestBed.inject(PreferencesStore);
}

describe('PreferencesStore', () => {
  it('starts without a dismissed announcement and with motion', () => {
    const store = storeWith(memory());

    expect([store.dismissedAnnouncementId(), store.reducedMotion()]).toEqual([null, false]);
  });

  it('remembers what the user chose', () => {
    const storage = memory();
    const store = storeWith(storage);

    store.dismissAnnouncement('launch');
    store.setReducedMotion(true);
    const reloaded = storeWith(storage);

    expect(reloaded.dismissedAnnouncementId()).toBe('launch');
    expect(reloaded.reducedMotion()).toBe(true);
  });

  it('ignores stored values of the wrong type', () => {
    const store = storeWith(
      memory({ preferences: { dismissedAnnouncementId: 4, reducedMotion: 'yes' } }),
    );

    expect([store.dismissedAnnouncementId(), store.reducedMotion()]).toEqual([null, false]);
  });

  it('keeps working when storage is blocked', () => {
    TestBed.configureTestingModule({});
    const browser = TestBed.inject(StorageService);
    const blocked = vi.spyOn(Storage.prototype, 'setItem').mockImplementation(() => {
      throw new DOMException('blocked', 'SecurityError');
    });
    const store = storeWith(browser);

    store.setReducedMotion(true);

    expect(store.reducedMotion()).toBe(true);
    blocked.mockRestore();
  });
});
