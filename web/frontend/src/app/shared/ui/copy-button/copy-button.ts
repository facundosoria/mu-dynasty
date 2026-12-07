import { isPlatformBrowser } from '@angular/common';
import {
  DOCUMENT,
  Directive,
  InjectionToken,
  PLATFORM_ID,
  inject,
  input,
  output,
} from '@angular/core';
import { ToastService } from '../toast/toast.service';

/** How to copy a text. The application provides it; it resolves to false if it cannot. */
export const COPY_HANDLER = new InjectionToken<(text: string) => Promise<boolean>>('COPY_HANDLER');

/** Without a provider: the clipboard of the browser, where there is one. */
function browserCopy(): (text: string) => Promise<boolean> {
  const view = isPlatformBrowser(inject(PLATFORM_ID)) ? inject(DOCUMENT).defaultView : null;
  return async (text) => {
    const browser: Partial<Navigator> | undefined = view?.navigator;
    if (!browser?.clipboard) return false;
    await browser.clipboard.writeText(text);
    return true;
  };
}

/** Turns a button into one that copies a value and says whether it could. */
@Directive({
  selector: 'button[muCopy]',
  host: { '(click)': 'copy()' },
})
export class CopyButton {
  readonly muCopy = input.required<string>();
  /** What the toast says once the value is copied, instead of «Copiado». */
  readonly muCopyMessage = input<string | null>(null);
  readonly copied = output<boolean>();

  private readonly write = inject(COPY_HANDLER, { optional: true }) ?? browserCopy();
  private readonly toasts = inject(ToastService);

  protected async copy(): Promise<void> {
    // A browser that refuses the permission rejects.
    const done = await this.write(this.muCopy()).catch(() => false);
    if (done) this.toasts.show(this.muCopyMessage() ?? $localize`Copiado`, 'success');
    else this.toasts.show($localize`No pudimos copiar. Copialo a mano.`, 'danger');
    this.copied.emit(done);
  }
}
