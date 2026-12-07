import { Component, DestroyRef, ElementRef, booleanAttribute, inject, input } from '@angular/core';
import { Icon } from '../icon';

export type ButtonVariant = 'primary' | 'glow' | 'outline' | 'quiet';
export type ButtonSize = 'sm' | 'md' | 'lg';

/**
 * The button of the site, on a native `button` or `a`. The silhouette is painted by an inner
 * layer, so the focus outline of the element is not clipped with it.
 */
@Component({
  selector: 'button[mu-button], a[mu-button]',
  imports: [Icon],
  templateUrl: './button.html',
  styleUrls: ['../cut-surface.css', './button.css'],
  host: {
    '[attr.data-variant]': 'variant()',
    '[attr.data-size]': 'size()',
    '[attr.aria-busy]': 'loading() ? true : null',
    '[class.is-loading]': 'loading()',
    '[class.is-block]': 'block()',
  },
})
export class Button {
  readonly variant = input<ButtonVariant>('primary');
  readonly size = input<ButtonSize>('md');
  readonly loading = input(false, { transform: booleanAttribute });
  readonly block = input(false, { transform: booleanAttribute });

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    // In the capture phase it runs before every other listener of the element, the router's
    // included, so a button that is busy or `aria-disabled` does nothing at all.
    const swallow = (event: Event): void => {
      if (!this.loading() && host.getAttribute('aria-disabled') !== 'true') return;
      event.preventDefault();
      event.stopImmediatePropagation();
    };
    host.addEventListener('click', swallow, { capture: true });
    inject(DestroyRef).onDestroy(() => {
      host.removeEventListener('click', swallow, { capture: true });
    });
  }
}
