import { DOCUMENT, DestroyRef, Injectable, inject, signal } from '@angular/core';
import { injectIsServer } from './is-server';

/** Whether the browser has a connection. Always true on the server. */
@Injectable({ providedIn: 'root' })
export class ConnectivityService {
  private readonly state = signal(true);

  readonly online = this.state.asReadonly();

  constructor() {
    const view = inject(DOCUMENT).defaultView;
    if (injectIsServer() || !view) return;
    const connected = (): void => {
      this.state.set(true);
    };
    const disconnected = (): void => {
      this.state.set(false);
    };
    this.state.set(view.navigator.onLine);
    view.addEventListener('online', connected);
    view.addEventListener('offline', disconnected);
    inject(DestroyRef).onDestroy(() => {
      view.removeEventListener('online', connected);
      view.removeEventListener('offline', disconnected);
    });
  }
}
