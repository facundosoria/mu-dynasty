import { Component, input, model } from '@angular/core';
import { ControlStyles } from '../field/control-styles';
import { Icon } from '../icon/icon';

/** A native `<details>`: it opens, closes and groups without any JavaScript. */
@Component({
  selector: 'mu-disclosure',
  imports: [Icon],
  templateUrl: './disclosure.html',
  styleUrl: './disclosure.css',
})
export class Disclosure {
  readonly summary = input.required<string>();
  readonly open = model(false);
  /** Disclosures of the same group open one at a time. */
  readonly group = input<string | null>(null);

  constructor() {
    ControlStyles.load();
  }
}
