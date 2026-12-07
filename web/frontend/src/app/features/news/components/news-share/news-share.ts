import { Component, computed, inject, input } from '@angular/core';
import { ClipboardService, ShareService } from '@core';
import { Button, Icon, ToastService } from '@shared/ui';
import { whatsappShareUrl } from '@shared/util';

/** The ways to pass a note on. */
@Component({
  selector: 'mu-news-share',
  imports: [Button, Icon],
  templateUrl: './news-share.html',
  styleUrl: './news-share.css',
})
export class NewsShare {
  readonly title = input.required<string>();
  readonly summary = input.required<string>();
  /** The canonical address of the note. */
  readonly url = input.required<string>();

  private readonly clipboard = inject(ClipboardService);
  private readonly toast = inject(ToastService);
  private readonly sharing = inject(ShareService);

  protected readonly canShare = this.sharing.canShare;
  protected readonly whatsapp = computed(() => whatsappShareUrl(`${this.title()} ${this.url()}`));

  protected share(): void {
    void this.sharing.share({ title: this.title(), text: this.summary(), url: this.url() });
  }

  protected copyLink(): void {
    void this.copy($localize`Enlace copiado`);
  }

  /** Discord has no address to share with: the link goes to the clipboard. */
  protected copyForDiscord(): void {
    void this.copy($localize`Enlace copiado: pegalo en Discord`);
  }

  private async copy(confirmation: string): Promise<void> {
    if (await this.clipboard.copy(this.url())) this.toast.show(confirmation, 'success');
    else this.toast.show($localize`No pudimos copiar el enlace`, 'danger');
  }
}
