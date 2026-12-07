import { Injectable, inject } from '@angular/core';
import { ScriptLoaderService } from '@core';

export const TURNSTILE_SCRIPT =
  'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit';

export interface TurnstileOptions {
  readonly sitekey: string;
  readonly theme: 'dark';
  readonly language: 'es';
  /** The server only accepts a token asked for this action. */
  readonly action: 'register';
  readonly callback: (token: string) => void;
  readonly 'expired-callback': () => void;
  /** Returning `true` tells the widget that the error was dealt with. */
  readonly 'error-callback': () => boolean;
}

/** The part of the API of Cloudflare used here. */
export interface TurnstileApi {
  render(container: HTMLElement, options: TurnstileOptions): string | undefined;
  reset(widgetId: string): void;
  remove(widgetId: string): void;
}

/** Brings the script of Turnstile, through the one loader of third party scripts. */
@Injectable({ providedIn: 'root' })
export class TurnstileLoader {
  private readonly scripts = inject(ScriptLoaderService);

  async load(): Promise<TurnstileApi> {
    await this.scripts.load(TURNSTILE_SCRIPT);
    const { turnstile } = globalThis as { turnstile?: TurnstileApi };
    if (!turnstile) throw new Error('Turnstile did not start');
    return turnstile;
  }
}
