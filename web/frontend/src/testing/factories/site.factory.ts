import type {
  Announcement,
  Community,
  Features,
  Launch,
  SiteSettings,
} from '../../app/data-access/models';
import { buildLink } from './common.factory';
import { factory } from './factory';

export const buildLaunch = factory<Launch>(() => ({
  opensAt: '2027-01-16T00:00:00Z',
  confirmed: false,
  phase: 'pre-launch',
  serverTime: '2026-11-30T15:00:00Z',
  timeZone: 'America/Argentina/Buenos_Aires',
}));

export const buildCommunity = factory<Community>(() => ({
  discordUrl: 'https://discord.gg/ejemplo',
  discordMembers: null,
  whatsappChannelUrl: 'https://whatsapp.com/channel/ejemplo',
}));

export const buildAnnouncement = factory<Announcement>(() => ({
  id: 'launch-2027-01',
  kind: 'launch',
  text: null,
  link: buildLink(),
}));

export const buildFeatures = factory<Features>(() => ({ registration: true, launcher: false }));

export const buildSiteSettings = factory<SiteSettings>(() => ({
  tagline: 'Un MU de Season 6 con refinamiento propio y sin resets.',
  community: buildCommunity(),
  announcement: buildAnnouncement(),
  features: buildFeatures(),
  turnstileSiteKey: '1x00000000000000000000AA',
}));
