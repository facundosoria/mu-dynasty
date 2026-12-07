import {
  Component,
  type ElementRef,
  computed,
  input,
  model,
  output,
  viewChild,
} from '@angular/core';
import type { FormCheckboxControl } from '@angular/forms/signals';
import { injectFieldControl } from '../field/field-control';

/** A native checkbox with its projected label. */
@Component({
  selector: 'mu-checkbox',
  templateUrl: './checkbox.html',
  styleUrl: './checkbox.css',
  host: { '[class.is-invalid]': 'control.invalid()', '[class.is-disabled]': 'disabled()' },
})
export class Checkbox implements FormCheckboxControl {
  readonly checked = model(false);
  readonly disabled = input(false);
  readonly invalid = input(false);
  readonly touched = input(true);
  readonly name = input('');
  readonly touch = output();

  protected readonly control = injectFieldControl(computed(() => this.invalid() && this.touched()));
  private readonly box = viewChild.required<ElementRef<HTMLInputElement>>('box');

  focus(options?: FocusOptions): void {
    this.box().nativeElement.focus(options);
  }
}
