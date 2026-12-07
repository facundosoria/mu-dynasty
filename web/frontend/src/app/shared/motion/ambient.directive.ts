import { isPlatformServer } from '@angular/common';
import { DOCUMENT, DestroyRef, Directive, ElementRef, PLATFORM_ID, inject } from '@angular/core';

const ATTRIBUTE = 'data-ambient';

/**
 * Sets `data-ambient="paused"` on its host while it cannot be seen: scrolled out of the
 * screen, or in a hidden tab. `motion.css` pauses the animations inside it.
 */
@Directive({ selector: '[muAmbient]' })
export class Ambient {
  constructor() {
    if (isPlatformServer(inject(PLATFORM_ID))) return;
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const page = inject(DOCUMENT);
    // Taken as optional: without an observer the host simply counts as being on screen.
    const view: Partial<Pick<typeof globalThis, 'IntersectionObserver'>> | null = page.defaultView;
    let onScreen = true;

    const update = (): void => {
      if (onScreen && page.visibilityState !== 'hidden') host.removeAttribute(ATTRIBUTE);
      else host.setAttribute(ATTRIBUTE, 'paused');
    };
    const observer = view?.IntersectionObserver
      ? new view.IntersectionObserver(
          (entries) => {
            // Several changes may arrive together: the last one is the current one.
            onScreen = entries.at(-1)?.isIntersecting ?? onScreen;
            update();
          },
          { threshold: 0 },
        )
      : null;

    observer?.observe(host);
    page.addEventListener('visibilitychange', update);
    update();
    inject(DestroyRef).onDestroy(() => {
      observer?.disconnect();
      page.removeEventListener('visibilitychange', update);
    });
  }
}
