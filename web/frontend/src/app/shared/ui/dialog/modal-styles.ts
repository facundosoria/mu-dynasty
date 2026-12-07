import { _CdkPrivateStyleLoader } from '@angular/cdk/private';
import { Component, ViewEncapsulation, inject } from '@angular/core';

/** The backdrop and the panels of the dialog and the drawer, which live outside their host. */
@Component({
  selector: 'mu-modal-styles',
  template: '',
  styleUrl: './modal.css',
  encapsulation: ViewEncapsulation.None,
})
export class ModalStyles {
  /** To be called from an injection context. */
  static load(): void {
    inject(_CdkPrivateStyleLoader).load(ModalStyles);
  }
}
