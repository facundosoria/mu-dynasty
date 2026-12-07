import {
  Component,
  DestroyRef,
  type ElementRef,
  afterNextRender,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { LoggerService, injectIsServer } from '@core';
import { Button } from '@shared/ui/button';
import { type TurnstileApi, TurnstileLoader } from './turnstile-loader';

/** The challenge of Cloudflare against bots. It emits the token, or `null` while it has none. */
@Component({
  selector: 'mu-turnstile',
  imports: [Button],
  templateUrl: './turnstile.html',
  styleUrl: './turnstile.css',
})
export class Turnstile {
  readonly siteKey = input.required<string>();
  readonly token = output<string | null>();

  protected readonly failed = signal(false);

  private readonly slot = viewChild.required<ElementRef<HTMLElement>>('slot');
  private readonly loader = inject(TurnstileLoader);
  private readonly logger = inject(LoggerService);
  private readonly isServer = injectIsServer();
  private widget: { readonly api: TurnstileApi; readonly id: string } | null = null;
  private mounting = false;
  private destroyed = false;

  constructor() {
    afterNextRender(() => void this.mount());
    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.widget?.api.remove(this.widget.id);
    });
  }

  /** A token works once: the challenge starts over. */
  reset(): void {
    this.token.emit(null);
    if (this.widget) this.widget.api.reset(this.widget.id);
  }

  protected async mount(): Promise<void> {
    // On the server there is no widget to draw.
    if (this.isServer || this.mounting || this.widget) return;
    this.mounting = true;
    this.failed.set(false);
    try {
      const api = await this.loader.load();
      if (!this.destroyed) this.render(api);
    } catch (error) {
      this.logger.warn('Turnstile could not start', { reason: String(error) });
      this.failed.set(true);
    } finally {
      this.mounting = false;
    }
  }

  private render(api: TurnstileApi): void {
    const id = api.render(this.slot().nativeElement, {
      sitekey: this.siteKey(),
      theme: 'dark',
      language: 'es',
      action: 'register',
      callback: (token) => {
        this.emit(token);
      },
      'expired-callback': () => {
        this.emit(null);
      },
      'error-callback': () => {
        this.emit(null);
        return true;
      },
    });
    if (id !== undefined) this.widget = { api, id };
  }

  private emit(token: string | null): void {
    if (!this.destroyed) this.token.emit(token);
  }
}
