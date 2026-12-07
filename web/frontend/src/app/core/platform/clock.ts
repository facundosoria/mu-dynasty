import { Injectable, effect, inject, signal } from '@angular/core';
import { injectIsServer } from './is-server';
import { VisibilityService } from './visibility.service';

const TICK_MS = 1000;

/**
 * The time of the application, in milliseconds, with the only timer that ticks. It stops
 * while the tab is hidden, and on the server it stays at the time of the render.
 */
@Injectable({ providedIn: 'root' })
export class Clock {
  private readonly time = signal(Date.now());

  readonly now = this.time.asReadonly();

  /**
   * Brings `now` up to this instant, without waiting for the tick, and returns it: whatever
   * counts from an action of the player starts there. Not to be called from a `computed`.
   */
  refresh(): number {
    this.time.set(Date.now());
    return this.time();
  }

  constructor() {
    if (injectIsServer()) return;
    const { visible } = inject(VisibilityService);
    effect((onCleanup) => {
      if (!visible()) return;
      const tick = (): void => {
        this.time.set(Date.now());
      };
      tick();
      const timer = setInterval(tick, TICK_MS);
      onCleanup(() => {
        clearInterval(timer);
      });
    });
  }
}
