import { Component, inject, signal } from '@angular/core';
import { CopyButton, Drawer, MuDialog, ToastService, type ToastTone } from '@shared/ui';
import { SampleDialog } from './sample-dialog';

@Component({
  selector: 'mu-overlay-demo',
  imports: [CopyButton, Drawer],
  templateUrl: './overlay-demo.html',
  styleUrl: './demo.css',
})
export class OverlayDemo {
  private readonly dialog = inject(MuDialog);
  private readonly toasts = inject(ToastService);

  protected readonly endOpen = signal(false);
  protected readonly startOpen = signal(false);
  protected readonly answer = signal('');
  protected readonly address = 'mu.example.net';

  protected confirm(): void {
    const ref = this.dialog.open<SampleDialog, string>(SampleDialog, {
      label: $localize`Confirmar la acción`,
      data: $localize`¿Querés seguir con la acción de ejemplo?`,
    });
    ref.closed.subscribe((answer) => {
      this.answer.set(answer ?? '');
    });
  }

  protected notify(tone: ToastTone): void {
    const messages: Record<ToastTone, string> = {
      info: $localize`El servidor reinicia en 5 minutos.`,
      success: $localize`Cambios guardados.`,
      danger: $localize`No pudimos guardar. Probá de nuevo.`,
    };
    this.toasts.show(messages[tone], tone);
  }
}
