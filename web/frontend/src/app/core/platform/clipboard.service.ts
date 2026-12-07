import { DOCUMENT, Injectable, inject } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class ClipboardService {
  private readonly document = inject(DOCUMENT);

  /** Resolves to false when the browser does not allow writing. */
  async copy(text: string): Promise<boolean> {
    const browser: Partial<Navigator> | undefined = this.document.defaultView?.navigator;
    if (!browser?.clipboard) return false;
    try {
      await browser.clipboard.writeText(text);
      return true;
    } catch {
      return false;
    }
  }
}
