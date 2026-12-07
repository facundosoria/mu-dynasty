import { Component } from '@angular/core';
import { DIALOG_DATA, DialogRef, MuDialog } from '@shared/ui';
import { SampleDialog } from './sample-dialog';

/** The sample dialog drawn in place, with the classes of the real panel. */
@Component({
  selector: 'mu-dialog-specimen',
  imports: [SampleDialog],
  providers: [
    // Injecting the service brings the styles of the panel.
    MuDialog,
    { provide: DialogRef, useValue: { close: () => undefined } },
    { provide: DIALOG_DATA, useValue: $localize`¿Querés seguir con la acción de ejemplo?` },
  ],
  template: `<div class="mu-modal mu-dialog mu-specimen mu-cut-corner">
    <div class="mu-modal-surface"><mu-sample-dialog /></div>
  </div>`,
})
export class DialogSpecimen {}
