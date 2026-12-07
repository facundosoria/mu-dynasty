/** What stays usable while a modal is open: the overlays, the announcer and the toasts. */
const KEEP = '.cdk-overlay-container, .cdk-live-announcer-element, [data-mu-above-modal]';

/**
 * Makes everything under `root` inert except the elements to keep and their ancestors.
 * Returns the function that undoes exactly what it did.
 */
export function makeInert(root: Element): () => void {
  const changed: Element[] = [];
  const walk = (parent: Element): void => {
    for (const child of Array.from(parent.children)) {
      if (child.matches(KEEP)) continue;
      if (child.querySelector(KEEP)) walk(child);
      else if (!child.hasAttribute('inert')) {
        child.setAttribute('inert', '');
        changed.push(child);
      }
    }
  };
  walk(root);
  return () => {
    for (const element of changed) element.removeAttribute('inert');
  };
}
