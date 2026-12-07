import { afterNextRender, signal } from '@angular/core';

/**
 * Whether the entrance of the hero has been seen since the site was loaded. Kept in the module,
 * not in storage: a reload shows it again.
 */
export const entrancePlayed = signal(false);

/**
 * Tells whether this showing of the home page makes the entrance, and remembers it did. Call it
 * in an injection context. Nothing is remembered on the server, which serves every visitor.
 */
export function claimEntrance(): boolean {
  const entering = !entrancePlayed();
  afterNextRender(() => {
    entrancePlayed.set(true);
  });
  return entering;
}
