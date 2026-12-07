import { DOCUMENT, Injectable, inject } from '@angular/core';
import { injectIsServer } from './is-server';

/** Cookies readable by the page. On the server there are none to read or write. */
@Injectable({ providedIn: 'root' })
export class CookieService {
  private readonly document = inject(DOCUMENT);
  private readonly isServer = injectIsServer();

  read(name: string): string | null {
    if (this.isServer) return null;
    const prefix = `${name}=`;
    const pair = this.document.cookie
      .split(';')
      .map((part) => part.trim())
      .find((part) => part.startsWith(prefix));
    return pair ? decodeURIComponent(pair.slice(prefix.length)) : null;
  }

  /** A session cookie for the whole site. */
  write(name: string, value: string): void {
    if (this.isServer) return;
    this.document.cookie = `${name}=${encodeURIComponent(value)}; Path=/; SameSite=Lax`;
  }
}
