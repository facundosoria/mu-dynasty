const FOCUSABLE = 'a[href], button, input, summary, [tabindex]';

/**
 * Call it before the content of `host` is replaced by an equal one; what it returns gives the
 * focus back to the element in the same place, if one inside `host` had it.
 */
export function keepFocus(host: Element): () => void {
  const active = host.ownerDocument.activeElement;
  const inside = active && host.contains(active) ? active : null;
  const place = inside ? Array.from(host.querySelectorAll(FOCUSABLE)).indexOf(inside) : -1;
  if (place < 0) return () => undefined;
  return () => {
    host.querySelectorAll<HTMLElement>(FOCUSABLE)[place]?.focus({ preventScroll: true });
  };
}
