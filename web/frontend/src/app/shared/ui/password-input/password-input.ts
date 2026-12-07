import { Component, type ElementRef, input, model, output, signal, viewChild } from '@angular/core';
import type { FormValueControl } from '@angular/forms/signals';
import { leftElement } from '../field/focus';
import { Input } from '../input/input';
import { Icon } from '../icon/icon';

@Component({
  selector: 'mu-password-input',
  imports: [Icon, Input],
  templateUrl: './password-input.html',
  styleUrl: './password-input.css',
  host: { '(focusout)': 'leave($event)' },
})
export class PasswordInput implements FormValueControl<string> {
  readonly value = model('');
  readonly autocomplete = input<'new-password' | 'current-password'>('current-password');
  readonly disabled = input(false);
  readonly readonly = input(false);
  readonly invalid = input(false);
  readonly touched = input(true);
  readonly name = input('');
  /** The user left the control: toggling the visibility does not count. */
  readonly touch = output();

  protected readonly visible = signal(false);
  private readonly box = viewChild.required<ElementRef<HTMLInputElement>>('box');

  focus(options?: FocusOptions): void {
    this.box().nativeElement.focus(options);
  }

  protected leave(event: FocusEvent): void {
    if (leftElement(event)) this.touch.emit();
  }
}
