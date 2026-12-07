import { DOCUMENT, Injectable, inject } from '@angular/core';
import { injectIsServer } from './is-server';

const PREFIX = 'mu:';

/** Local storage that never fails: without it, or when blocked, the fallback is used. */
@Injectable({ providedIn: 'root' })
export class StorageService {
  private readonly document = inject(DOCUMENT);
  private readonly isServer = injectIsServer();

  get<T>(key: string, fallback: T): T {
    try {
      const raw = this.storage()?.getItem(PREFIX + key) ?? null;
      return raw === null ? fallback : (JSON.parse(raw) as T);
    } catch {
      return fallback;
    }
  }

  set(key: string, value: unknown): void {
    try {
      this.storage()?.setItem(PREFIX + key, JSON.stringify(value));
    } catch {
      // A full or blocked storage only loses the convenience of remembering.
    }
  }

  remove(key: string): void {
    try {
      this.storage()?.removeItem(PREFIX + key);
    } catch {
      // Same as above.
    }
  }

  /** Reading the property already throws when the browser blocks storage. */
  private storage(): Storage | null {
    return this.isServer ? null : (this.document.defaultView?.localStorage ?? null);
  }
}
