import { _CdkPrivateStyleLoader } from '@angular/cdk/private';
import { Component, ViewEncapsulation, inject } from '@angular/core';

/**
 * The look of text controls. Directives cannot carry styles, so this empty
 * component brings them in, once per application and also in the server HTML.
 */
@Component({
  selector: 'mu-control-styles',
  template: '',
  styleUrl: './control.css',
  encapsulation: ViewEncapsulation.None,
})
export class ControlStyles {
  /** To be called from an injection context. */
  static load(): void {
    inject(_CdkPrivateStyleLoader).load(ControlStyles);
  }
}
