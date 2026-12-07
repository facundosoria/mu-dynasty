import { Component, computed, inject } from '@angular/core';
import { APP_ENV, ClipboardService, ShareService } from '@core';
import { MotionService } from '@shared/motion';
import { Alert, Button, Link, ToastService } from '@shared/ui';
import { whatsappShareUrl } from '@shared/util';
import { injectAtLeast } from '@widgets/content';

/**
 * For whoever arrives with a phone: the game is for a PC, so it offers to send the address of
 * the page there. It goes by pointer and width, never by the user agent; the server knows
 * neither, so it draws nothing.
 */
@Component({
  selector: 'mu-mobile-notice',
  imports: [Alert, Button, Link],
  templateUrl: './mobile-notice.html',
  styleUrl: './mobile-notice.css',
})
export class MobileNotice {
  private readonly motion = inject(MotionService);
  private readonly sharing = inject(ShareService);
  private readonly clipboard = inject(ClipboardService);
  private readonly toasts = inject(ToastService);
  private readonly url = new URL('/descargas', inject(APP_ENV).siteOrigin).href;
  private readonly wide = injectAtLeast('md');

  protected readonly visible = computed(() => !this.motion.finePointer() && !this.wide());
  protected readonly whatsappUrl = whatsappShareUrl(this.url);

  protected async send(): Promise<void> {
    if (this.sharing.canShare()) {
      // Closing the sheet of the device is a choice, not a failure: nothing else happens.
      const title = $localize`MU Dynasty · Descargas`;
      await this.sharing.share({ title, text: '', url: this.url });
    } else if (await this.clipboard.copy(this.url)) {
      this.toasts.show($localize`Enlace copiado`, 'success');
    } else {
      this.toasts.show($localize`No pudimos copiar. Copialo a mano.`, 'danger');
    }
  }
}
