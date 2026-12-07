import { CSP_NONCE, DOCUMENT, Injectable, inject } from '@angular/core';
import { injectIsServer } from './is-server';

/** The only third party origins a script may come from. */
export const ALLOWED_SCRIPT_ORIGINS: readonly string[] = ['https://challenges.cloudflare.com'];

const POLICY_NAME = 'mu-script-url';

interface ScriptUrlPolicy {
  createScriptURL(url: string): unknown;
}

/** The part of the Trusted Types API used here; TypeScript does not declare it. */
interface TrustedTypesWindow {
  trustedTypes?: {
    createPolicy(
      name: string,
      rules: { createScriptURL: (url: string) => string },
    ): ScriptUrlPolicy;
  };
}

function isAllowed(url: string): boolean {
  return URL.canParse(url) && ALLOWED_SCRIPT_ORIGINS.includes(new URL(url).origin);
}

function checked(url: string): string {
  if (!isAllowed(url)) throw new TypeError(`Script address not allowed: ${url}`);
  return url;
}

@Injectable({ providedIn: 'root' })
export class ScriptLoaderService {
  private readonly document = inject(DOCUMENT);
  private readonly isServer = injectIsServer();
  private readonly nonce = inject(CSP_NONCE, { optional: true });
  private readonly loads = new Map<string, Promise<void>>();
  private policy: ScriptUrlPolicy | null = null;

  /** Adds the script once per address; a failed load can be tried again. */
  load(url: string): Promise<void> {
    if (!isAllowed(url)) {
      return Promise.reject(new TypeError(`Script address not allowed: ${url}`));
    }
    if (this.isServer) return Promise.resolve();
    let pending = this.loads.get(url);
    if (!pending) {
      pending = this.append(url);
      this.loads.set(url, pending);
    }
    return pending;
  }

  private append(url: string): Promise<void> {
    return new Promise((resolve, reject) => {
      const script = this.document.createElement('script');
      const nonce =
        this.nonce ?? this.document.querySelector<HTMLScriptElement>('script[nonce]')?.nonce;
      if (nonce) script.nonce = nonce;
      script.async = true;
      script.addEventListener('load', () => {
        resolve();
      });
      script.addEventListener('error', () => {
        script.remove();
        this.loads.delete(url);
        reject(new Error(`Script failed to load: ${url}`));
      });
      // The DOM types do not know that `src` accepts a TrustedScriptURL.
      script.src = this.trusted(url) as string;
      this.document.head.append(script);
    });
  }

  private trusted(url: string): unknown {
    const factory = (this.document.defaultView as TrustedTypesWindow | null)?.trustedTypes;
    if (!factory) return url;
    this.policy ??= factory.createPolicy(POLICY_NAME, { createScriptURL: checked });
    return this.policy.createScriptURL(url);
  }
}
