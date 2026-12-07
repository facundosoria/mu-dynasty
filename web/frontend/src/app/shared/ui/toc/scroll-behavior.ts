/** Smooth scrolling, unless the system or the site preference ask for less motion. */
export function scrollBehavior(document: Document): ScrollBehavior {
  const preference = document.documentElement.dataset['motion'];
  if (preference === 'reduced') return 'auto';
  if (preference === 'full') return 'smooth';
  const view: Partial<Window> | null = document.defaultView;
  const query = view?.matchMedia?.('(prefers-reduced-motion: reduce)');
  return query?.matches ? 'auto' : 'smooth';
}

/** Moves the focus along with the scroll, also to elements that are not focusable. */
export function focusWithoutScroll(target: Element): void {
  if (!target.hasAttribute('tabindex')) target.setAttribute('tabindex', '-1');
  (target as HTMLElement).focus({ preventScroll: true });
}
