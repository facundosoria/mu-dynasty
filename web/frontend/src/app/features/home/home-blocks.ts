import type { SitePhase } from '@data-access/models';

export type HomeBlock = 'news' | 'faq' | 'ranking' | 'next-event';

/** The blocks shown in each phase, in order. The only source: the template compares no phases. */
export const HOME_BLOCKS: Readonly<Record<SitePhase, readonly HomeBlock[]>> = {
  'pre-launch': ['news', 'faq'],
  live: ['news', 'ranking', 'next-event'],
};
