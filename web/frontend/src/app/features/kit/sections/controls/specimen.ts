import { Component, ElementRef, afterEveryRender, computed, inject, input } from '@angular/core';

export type SpecimenState = 'normal' | 'hover' | 'focus' | 'disabled' | 'error' | 'value';

/**
 * One control held still in one state. Hover, focus and the like cannot be asked from the
 * browser, so the matching element gets `data-force`, which the styles of the controls read
 * as the real state. Only the design kit uses it.
 */
@Component({
  selector: 'mu-specimen',
  template: `<p class="mu-label">{{ title() }}</p>
    <ng-content />`,
  styleUrl: './specimen.css',
  host: { '[attr.data-state]': 'state()' },
})
export class Specimen {
  readonly state = input.required<SpecimenState>();
  /** Selector, inside the specimen, of the element to force. */
  readonly target = input<string | null>(null);
  /** The forced state, when it is not the hover or the focus of the specimen. */
  readonly force = input<'current' | null>(null);
  /** Tells apart two specimens of the same state. */
  readonly detail = input('');

  protected readonly title = computed(() => {
    const names: Record<SpecimenState, string> = {
      normal: $localize`Normal`,
      hover: $localize`Con puntero`,
      focus: $localize`Con foco`,
      disabled: $localize`Deshabilitado`,
      error: $localize`Con error`,
      value: $localize`Con valor`,
    };
    return [names[this.state()], this.detail()].filter(Boolean).join(' · ');
  });

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    // Each element is forced once: the page keeps rendering, with the clock of its header,
    // and a test that takes the state away to compare must find it still gone.
    const done = new WeakSet<Element>();
    // The controls render their elements on their own, so this looks again after each render.
    afterEveryRender(() => {
      const state = this.state();
      const forced = this.force() ?? (state === 'hover' || state === 'focus' ? state : null);
      const selector = this.target();
      const element = forced && selector ? host.querySelector(selector) : null;
      if (!forced || !element || done.has(element)) return;
      element.setAttribute('data-force', forced);
      done.add(element);
    });
  }
}
