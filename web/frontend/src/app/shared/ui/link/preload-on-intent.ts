import {
  DOCUMENT,
  DestroyRef,
  Directive,
  ElementRef,
  InjectionToken,
  type Provider,
  afterNextRender,
  inject,
  output,
} from '@angular/core';
import { LINK_PRELOADER } from './link-preloader';

/** Whether coming into view is enough for a link, where nothing can hover. */
const PRELOAD_IN_VIEW = new InjectionToken<boolean>('mu.preload-in-view', { factory: () => true });

/**
 * For the frame of the site, whose links are on screen on every page: there a link tells only
 * when it is reached, by the pointer, the focus or the finger. Otherwise a phone would download
 * the heaviest of those routes with every first page.
 */
export const PRELOAD_ON_CONTACT_ONLY: Provider = { provide: PRELOAD_IN_VIEW, useValue: false };

/**
 * Tells that a router link is about to be followed: the pointer (a finger is one) or the focus
 * reached it, or, where nothing can hover, it came into view outside the frame of the site.
 */
@Directive({
  selector: 'a[mu-link][routerLink], a[mu-button][routerLink]',
  host: { '(pointerenter)': 'announce()', '(focus)': 'announce()' },
})
export class PreloadOnIntent {
  /** The path of the link. */
  readonly intent = output<string>();

  private readonly host = inject<ElementRef<HTMLAnchorElement>>(ElementRef).nativeElement;
  private readonly preloader = inject(LINK_PRELOADER);
  private readonly inView = inject(PRELOAD_IN_VIEW);

  constructor() {
    const view = inject(DOCUMENT).defaultView;
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      if (!this.inView || typeof view?.matchMedia !== 'function') return;
      if (!view.matchMedia('(hover: none)').matches) return;
      const observer = new IntersectionObserver((entries) => {
        if (!entries.some((entry) => entry.isIntersecting)) return;
        observer.disconnect();
        this.announce();
      });
      observer.observe(this.host);
      destroyRef.onDestroy(() => {
        observer.disconnect();
      });
    });
  }

  protected announce(): void {
    const path = this.host.getAttribute('href');
    if (!path) return;
    this.intent.emit(path);
    this.preloader.preload(path);
  }
}
