import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PreferencesStore } from '@core';
import { appConfig } from './app.config';

describe('motion preference of the application', () => {
  afterEach(() => {
    globalThis.localStorage.clear();
    globalThis.document.documentElement.removeAttribute('data-motion');
  });

  function start() {
    TestBed.configureTestingModule({ providers: appConfig.providers });
    const root = TestBed.inject(DOCUMENT).documentElement;
    TestBed.tick();
    return {
      preferences: TestBed.inject(PreferencesStore),
      motion: () => root.getAttribute('data-motion'),
    };
  }

  it('hands the stored choice to the motion engine at start', () => {
    globalThis.localStorage.setItem('mu:preferences', JSON.stringify({ reducedMotion: true }));

    expect(start().motion()).toBe('reduced');
  });

  it('follows each change, and the system again when the choice is withdrawn', () => {
    const { preferences, motion } = start();
    expect(motion()).toBeNull();

    preferences.setReducedMotion(true);
    TestBed.tick();
    expect(motion()).toBe('reduced');

    preferences.setReducedMotion(false);
    TestBed.tick();
    expect(motion()).toBeNull();
  });
});
