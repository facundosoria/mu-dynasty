/** Stand-ins for the root stores the frame of the site reads, for its component tests. */
import { type Provider, signal } from '@angular/core';
import { LaunchStore } from '@data-access/launch';
import type { Announcement, Community, SitePhase } from '@data-access/models';
import { SiteStore } from '@data-access/site';
import { toCountdownParts } from '@shared/util';
import { buildAnnouncement, buildCommunity } from '../../testing/factories';

const DAY_MS = 86_400_000;
/** 15 January, 21:00 in Argentina. */
const OPENS_AT = '2027-01-16T00:00:00Z';

interface World {
  readonly announcement?: Announcement | null;
  readonly community?: Community | null;
  readonly tagline?: string | null;
  readonly opensAt?: string | null;
  readonly confirmed?: boolean;
  readonly phase?: SitePhase;
  /** Milliseconds left until the opening. */
  readonly left?: number;
}

export function fakeStores(world: World = {}) {
  const left = world.left ?? 46 * DAY_MS;
  const site = {
    announcement: signal(
      world.announcement === undefined ? buildAnnouncement() : world.announcement,
    ),
    community: signal(world.community === undefined ? buildCommunity() : world.community),
    tagline: signal(world.tagline === undefined ? 'Sin resets.' : world.tagline),
  };
  const launch = {
    opensAt: signal(world.opensAt === undefined ? OPENS_AT : world.opensAt),
    confirmed: signal(world.confirmed ?? true),
    phase: signal(world.phase ?? 'pre-launch'),
    remaining: signal(toCountdownParts(left)),
    now: signal(Date.parse(OPENS_AT) - left),
  };
  const providers: Provider[] = [
    { provide: SiteStore, useValue: site },
    { provide: LaunchStore, useValue: launch },
  ];
  return { site, launch, providers };
}

/**
 * jsdom applies what is inside the page breakpoints at any width, which hides the parts of
 * the narrow screens. This drops the style sheets once a component is drawn; what shows at
 * each width is checked in a browser (e2e/pages/shell.spec.ts).
 */
export function dropStyleSheets(page: Document): void {
  for (const sheet of page.querySelectorAll('style')) sheet.remove();
}
