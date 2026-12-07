import { DOCUMENT, DestroyRef, Injectable, inject, signal } from '@angular/core';
import { injectIsServer } from './is-server';

/** Whether the tab can be seen. Always true on the server. */
@Injectable({ providedIn: 'root' })
export class VisibilityService {
  private readonly document = inject(DOCUMENT);
  private readonly state = signal(true);

  readonly visible = this.state.asReadonly();

  constructor() {
    if (injectIsServer()) return;
    const update = (): void => {
      this.state.set(this.document.visibilityState !== 'hidden');
    };
    update();
    this.document.addEventListener('visibilitychange', update);
    inject(DestroyRef).onDestroy(() => {
      this.document.removeEventListener('visibilitychange', update);
    });
  }
}
