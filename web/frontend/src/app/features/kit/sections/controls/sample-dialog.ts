import { Component, inject } from '@angular/core';
import { DIALOG_DATA, DialogRef } from '@shared/ui';

@Component({
  selector: 'mu-sample-dialog',
  template: `<h2 i18n>Confirmar</h2>
    <p>{{ message }}</p>
    <div class="demo__row">
      <button type="button" class="mu-quiet-button" (click)="ref.close('ok')" i18n>Aceptar</button>
      <button type="button" class="mu-quiet-button" (click)="ref.close()" i18n>Cancelar</button>
    </div>`,
  styleUrl: './demo.css',
})
export class SampleDialog {
  protected readonly ref = inject<DialogRef<string>>(DialogRef);
  protected readonly message = inject<string>(DIALOG_DATA);
}
