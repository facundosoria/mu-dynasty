import { DOCUMENT, DestroyRef, inject, injectAsync } from '@angular/core';
import { whenPlayerActs } from './player-acts';

/**
 * Says messages to assistive technology with the announcer of the CDK, fetched when there is
 * something to say, or ahead once the player acts: it brings more of the CDK with it than the
 * rest of the frame asks for, and a first visit says nothing. To be called from an injection
 * context.
 */
export function injectAnnouncement(): (message: string) => Promise<void> {
  const document = inject(DOCUMENT);
  const owner = inject(DestroyRef);
  const announcer = injectAsync(
    () => import('./live-announcer').then((file) => file.LiveAnnouncer),
    {
      prefetch: () => whenPlayerActs(document),
    },
  );
  return async (message) => {
    try {
      await (await announcer()).announce(message);
    } catch (error) {
      // Whoever had something to say may be gone by the time the announcer arrives.
      if (!owner.destroyed) throw error;
    }
  };
}
