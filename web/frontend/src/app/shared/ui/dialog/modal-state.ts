import { Injectable, signal } from '@angular/core';

/** Whether a modal covers the page. Apart from the CDK dialog, so that toasts stay light. */
@Injectable({ providedIn: 'root' })
export class ModalState {
  private readonly count = signal(0);

  isOpen(): boolean {
    return this.count() > 0;
  }

  enter(): void {
    this.count.update((count) => count + 1);
  }

  leave(): void {
    this.count.update((count) => Math.max(0, count - 1));
  }
}
