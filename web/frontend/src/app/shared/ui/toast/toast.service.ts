import { isPlatformBrowser } from '@angular/common';
import { DestroyRef, Injectable, PLATFORM_ID, computed, inject, signal } from '@angular/core';
import { PausableTimeout } from '@shared/motion';
import { ModalState } from '../dialog/modal-state';
import { injectAnnouncement } from './announcer';

export type ToastTone = 'info' | 'success' | 'danger';

export interface Toast {
  readonly id: number;
  readonly message: string;
  readonly tone: ToastTone;
}

/** Why the countdown of the current toast is stopped. */
export type ToastHold = 'pointer' | 'focus';

export const TOAST_DURATION_MS = 4000;

/** Short confirmations, shown one at a time by `mu-toast-outlet`. */
@Injectable({ providedIn: 'root' })
export class ToastService {
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));
  private readonly modal = inject(ModalState);
  private readonly announce = injectAnnouncement();
  private readonly queue = signal<readonly Toast[]>([]);
  private readonly holds = new Set<ToastHold>();
  private readonly countdown = new PausableTimeout(() => {
    this.dismiss();
  });
  private nextId = 0;

  readonly current = computed(() => this.queue()[0] ?? null);

  constructor() {
    inject(DestroyRef).onDestroy(() => {
      this.countdown.cancel();
    });
  }

  /** Does nothing on the server: a toast answers to something the player sees. */
  show(message: string, tone: ToastTone = 'info'): void {
    if (!this.isBrowser) return;
    const idle = this.queue().length === 0;
    this.queue.update((queue) => [...queue, { id: this.nextId++, message, tone }]);
    // A modal hides the page, outlet included, from screen readers.
    if (this.modal.isOpen()) void this.announce(message);
    if (idle) this.restart();
  }

  dismiss(): void {
    this.countdown.cancel();
    this.queue.update((queue) => queue.slice(1));
    // The focused button disappears with its toast without telling.
    this.holds.delete('focus');
    if (this.queue().length > 0) this.restart();
    else this.holds.clear();
  }

  hold(reason: ToastHold): void {
    this.countdown.pause();
    this.holds.add(reason);
  }

  release(reason: ToastHold): void {
    if (this.holds.delete(reason) && this.holds.size === 0 && this.current()) {
      this.countdown.resume();
    }
  }

  private restart(): void {
    this.countdown.reset(TOAST_DURATION_MS);
    if (this.holds.size === 0) this.countdown.resume();
  }
}
