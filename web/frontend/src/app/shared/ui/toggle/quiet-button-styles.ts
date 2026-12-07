import { _CdkPrivateStyleLoader } from '@angular/cdk/private';
import { Component, ViewEncapsulation, inject } from '@angular/core';

/** The quiet button of the controls: toggles, pages and "load more". */
@Component({
  selector: 'mu-quiet-button-styles',
  template: '',
  styleUrl: './quiet-button.css',
  encapsulation: ViewEncapsulation.None,
})
export class QuietButtonStyles {
  /** To be called from an injection context. */
  static load(): void {
    inject(_CdkPrivateStyleLoader).load(QuietButtonStyles);
  }
}
