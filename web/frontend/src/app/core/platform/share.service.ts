import { DOCUMENT, Injectable, inject, signal } from '@angular/core';
import { injectIsServer } from './is-server';

export interface ShareContent {
  readonly title: string;
  readonly text: string;
  readonly url: string;
}

/** The share sheet of the device, where there is one. */
@Injectable({ providedIn: 'root' })
export class ShareService {
  private readonly browser: Partial<Navigator> | undefined = injectIsServer()
    ? undefined
    : inject(DOCUMENT).defaultView?.navigator;

  readonly canShare = signal(typeof this.browser?.share === 'function').asReadonly();

  /** Resolves to false when it cannot share or the user closes the sheet. */
  async share(data: ShareContent): Promise<boolean> {
    if (!this.browser?.share) return false;
    try {
      await this.browser.share(data);
      return true;
    } catch {
      return false;
    }
  }
}
