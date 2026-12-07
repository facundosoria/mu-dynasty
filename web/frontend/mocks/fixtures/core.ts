import type {
  Announcement,
  Launch,
  ServerFacts,
  ServerStatus,
  SiteSettings,
} from '../../src/app/data-access/models';
import {
  buildAnnouncement,
  buildFeatures,
  buildLaunch,
  buildServerFacts,
  buildServerStatus,
  buildSiteSettings,
} from '../../src/testing/factories';
import type { ScenarioName } from '../scenario';

const DAY_MS = 86_400_000;
const FAR_FROM_LAUNCH_MS = 46 * DAY_MS;
const CLOSE_TO_LAUNCH_MS = 3 * DAY_MS;
const SINCE_LAUNCH_MS = -4 * DAY_MS;
const PLAYERS_ONLINE = 184;

interface ScenarioWorld {
  /** Milliseconds from now to the opening, or `imminent` for the per session countdown. */
  readonly opensIn: number | 'imminent';
  readonly confirmed: boolean;
  /** State of the game server once the site is live. */
  readonly server: ServerStatus['state'];
  readonly announcement: Announcement | null;
}

const MAINTENANCE_NOTICE = buildAnnouncement({
  id: 'maintenance',
  kind: 'maintenance',
  text: 'Estamos en mantenimiento. Volvemos en un rato.',
  link: null,
});

const BEFORE_LAUNCH: ScenarioWorld = {
  opensIn: FAR_FROM_LAUNCH_MS,
  confirmed: false,
  server: 'offline',
  announcement: buildAnnouncement(),
};

const LIVE: ScenarioWorld = {
  opensIn: SINCE_LAUNCH_MS,
  confirmed: true,
  server: 'online',
  announcement: null,
};

const WORLDS: Record<ScenarioName, ScenarioWorld> = {
  'pre-launch': BEFORE_LAUNCH,
  'pre-launch-confirmed': { ...BEFORE_LAUNCH, opensIn: CLOSE_TO_LAUNCH_MS, confirmed: true },
  'launch-imminent': { ...LIVE, opensIn: 'imminent', announcement: buildAnnouncement() },
  live: LIVE,
  'live-offline': { ...LIVE, server: 'offline' },
  maintenance: { ...LIVE, server: 'maintenance', announcement: MAINTENANCE_NOTICE },
  empty: LIVE,
  errors: BEFORE_LAUNCH,
  'network-down': BEFORE_LAUNCH,
  slow: LIVE,
  'registration-closed': BEFORE_LAUNCH,
  launcher: LIVE,
  xss: LIVE,
  'turnstile-fails': BEFORE_LAUNCH,
};

/** The public key of Cloudflare whose challenge never passes. */
export const BLOCKING_SITE_KEY = '2x00000000000000000000AB';

export interface MockTime {
  readonly now: number;
  readonly imminentAt: number;
}

function opensAt(scenario: ScenarioName, { now, imminentAt }: MockTime): number {
  const { opensIn } = WORLDS[scenario];
  return opensIn === 'imminent' ? imminentAt : now + opensIn;
}

export function launchFor(scenario: ScenarioName, time: MockTime): Launch {
  const opening = opensAt(scenario, time);
  return buildLaunch({
    opensAt: new Date(opening).toISOString(),
    confirmed: WORLDS[scenario].confirmed,
    phase: time.now < opening ? 'pre-launch' : 'live',
    serverTime: new Date(time.now).toISOString(),
  });
}

export function siteSettingsFor(scenario: ScenarioName): SiteSettings {
  return buildSiteSettings({
    ...(scenario === 'turnstile-fails' ? { turnstileSiteKey: BLOCKING_SITE_KEY } : {}),
    announcement: WORLDS[scenario].announcement,
    features: buildFeatures({
      registration: scenario !== 'registration-closed',
      launcher: scenario === 'launcher',
    }),
  });
}

export function serverStatusFor(scenario: ScenarioName, time: MockTime): ServerStatus {
  const isOpen = time.now >= opensAt(scenario, time);
  const state = isOpen ? WORLDS[scenario].server : 'offline';
  return buildServerStatus({
    state,
    playersOnline: state === 'online' ? PLAYERS_ONLINE : 0,
    updatedAt: new Date(time.now).toISOString(),
  });
}

export function serverFacts(): ServerFacts {
  return buildServerFacts();
}
