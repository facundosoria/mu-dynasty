import { Component, input } from '@angular/core';

export type PanelPadding = 'sm' | 'md' | 'lg';
export type PanelTone = 'surface' | 'strip';

/** A rectangular surface with a border and no cut. */
@Component({
  selector: 'mu-panel',
  template: '<ng-content />',
  styleUrl: './panel.css',
  host: { '[attr.data-padding]': 'padding()', '[attr.data-tone]': 'tone()' },
})
export class Panel {
  readonly padding = input<PanelPadding>('md');
  readonly tone = input<PanelTone>('surface');
}
