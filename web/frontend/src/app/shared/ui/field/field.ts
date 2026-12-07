import { _IdGenerator } from '@angular/cdk/a11y';
import { Component, computed, inject, input, signal } from '@angular/core';
import { ControlStyles } from './control-styles';
import { Icon } from '../icon/icon';

/** Label, hint and error of one control; the projected control picks up its ids by itself. */
@Component({
  selector: 'mu-field',
  imports: [Icon],
  templateUrl: './field.html',
  styleUrl: './field.css',
})
export class Field {
  readonly label = input.required<string>();
  readonly hint = input<string | null>(null);
  readonly error = input<string | null>(null);
  readonly required = input(false);

  private readonly generatedId = inject(_IdGenerator).getId('mu-field-');
  private readonly ownId = signal<string | null>(null);

  readonly controlId = computed(() => this.ownId() ?? this.generatedId);
  protected readonly hintId = `${this.generatedId}-hint`;
  protected readonly errorId = `${this.generatedId}-error`;
  /** Ids of the texts that describe the control, or null when there is none. */
  readonly describedBy = computed(
    () =>
      [this.hint() ? this.hintId : '', this.error() ? this.errorId : ''].join(' ').trim() || null,
  );

  constructor() {
    ControlStyles.load();
  }

  /** A control with its own `id` keeps it, and the label follows. */
  register(id: string): void {
    this.ownId.set(id);
  }
}
