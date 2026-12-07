import { DOCUMENT, Injectable, inject } from '@angular/core';
import { injectIsServer } from './is-server';

@Injectable({ providedIn: 'root' })
export class PageService {
  private readonly view = inject(DOCUMENT).defaultView;
  private readonly isServer = injectIsServer();

  reload(): void {
    if (!this.isServer) this.view?.location.reload();
  }

  /**
   * The path the document was served for, which a navigation inside the application does not
   * change. `null` where it cannot be known, as in the server render.
   */
  loadedPath(): string | null {
    if (this.isServer) return null;
    const address = this.view?.performance.getEntriesByType('navigation')[0]?.name ?? '';
    return URL.canParse(address) ? new URL(address).pathname : null;
  }

  /**
   * Asks the server for the document of an address. When it is the one already shown, as after
   * going back or forward, the new document takes its place in the history.
   */
  load(url: string): void {
    if (this.isServer || !this.view) return;
    const { location } = this.view;
    const target = new URL(url, location.href).href;
    if (target === location.href) location.replace(target);
    else location.assign(target);
  }
}
