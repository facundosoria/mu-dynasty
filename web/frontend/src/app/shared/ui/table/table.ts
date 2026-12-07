import { _CdkPrivateStyleLoader } from '@angular/cdk/private';
import { Component, Directive, ViewEncapsulation, inject, input } from '@angular/core';

@Component({
  selector: 'mu-table-styles',
  template: '',
  styleUrl: './table.css',
  encapsulation: ViewEncapsulation.None,
})
class TableStyles {}

/**
 * Styles a native table. Wrap it in a `.mu-table-wrap` with `tabindex="0"`, `role="region"`
 * and a name, so that a keyboard can scroll it sideways.
 */
@Directive({
  selector: 'table[muTable]',
  host: { class: 'mu-table', '[attr.data-density]': 'density()' },
})
export class Table {
  readonly density = input<'comfortable' | 'compact'>('comfortable');

  constructor() {
    inject(_CdkPrivateStyleLoader).load(TableStyles);
  }
}
