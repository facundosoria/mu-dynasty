import { Component, HostAttributeToken, inject, model } from '@angular/core';
import { QuietButtonStyles } from './quiet-button-styles';

/** A button that stays pressed. The diamond tells the state apart from color. */
@Component({
  selector: 'button[mu-toggle]',
  template: `<span class="toggle__mark" aria-hidden="true"></span><ng-content />`,
  styleUrl: './toggle.css',
  host: {
    class: 'mu-quiet-button',
    '[attr.type]': 'type',
    '[attr.aria-pressed]': 'pressed()',
    '(click)': 'pressed.set(!pressed())',
  },
})
export class Toggle {
  readonly pressed = model(false);
  /** Inside a form a button submits unless it says otherwise. */
  protected readonly type = inject(new HostAttributeToken('type'), { optional: true }) ?? 'button';

  constructor() {
    QuietButtonStyles.load();
  }
}
