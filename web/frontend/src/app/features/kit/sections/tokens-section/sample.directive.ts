import { Directive, ElementRef, effect, inject, input } from '@angular/core';

/**
 * Hands a token to the style sheet as `--sample`. It writes the property from code because
 * the content security policy does not allow style attributes in templates.
 */
@Directive({ selector: '[muSample]' })
export class Sample {
  readonly muSample = input.required<string>();

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    effect(() => {
      host.style.setProperty('--sample', `var(${this.muSample()})`);
    });
  }
}
