import { Directive, HostAttributeToken, computed, inject, input } from '@angular/core';
import { ControlStyles } from './control-styles';
import { injectFieldControl } from './field-control';

/** Base of the directives that dress a native control. */
@Directive({
  host: {
    class: 'mu-control',
    '[attr.id]': 'controlId()',
    '[attr.aria-describedby]': 'describedBy()',
    '[attr.aria-invalid]': "control.invalid() ? 'true' : null",
    '[attr.aria-required]': "control.required() ? 'true' : null",
  },
})
export abstract class NativeFieldControl {
  readonly invalid = input(false);
  /** Signal Forms binds it, so an untouched control does not show its error yet. */
  readonly touched = input(true);

  private readonly staticId = inject(new HostAttributeToken('id'), { optional: true });
  private readonly staticDescription = inject(new HostAttributeToken('aria-describedby'), {
    optional: true,
  });

  protected readonly control = injectFieldControl(computed(() => this.invalid() && this.touched()));
  protected readonly controlId = computed(() => this.staticId ?? this.control.id());
  protected readonly describedBy = computed(
    () => [this.staticDescription, this.control.describedBy()].filter(Boolean).join(' ') || null,
  );

  constructor() {
    ControlStyles.load();
    if (this.staticId) this.control.field?.register(this.staticId);
  }
}
