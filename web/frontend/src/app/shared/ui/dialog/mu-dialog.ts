import type { DialogRef } from '@angular/cdk/dialog';
import { Injectable, type Type, inject } from '@angular/core';
import { ModalOpener } from './modal-opener';

export { DIALOG_DATA, DialogRef } from '@angular/cdk/dialog';

export interface MuDialogConfig {
  /** Accessible name of the dialog. */
  readonly label: string;
  /** Read by the component through `DIALOG_DATA`. */
  readonly data?: unknown;
}

/** The CDK dialog with the Umbra look. The component closes it through its `DialogRef`. */
@Injectable({ providedIn: 'root' })
export class MuDialog {
  private readonly modal = inject(ModalOpener);

  open<T, R = void>(component: Type<T>, config?: MuDialogConfig): DialogRef<R> {
    return this.modal.open<R>(component, {
      ariaLabel: config?.label ?? null,
      data: config?.data ?? null,
      panelClass: ['mu-modal', 'mu-dialog', 'mu-cut-corner'],
    });
  }
}
