import { Component } from '@angular/core';
import type { Community } from '@data-access/models';
import { toCountdownParts } from '@shared/util';
import { CommunityLinks } from '@widgets/community';
import { LaunchCountdown, LaunchDate } from '@widgets/launch';

/** 46 days, 3 hours, 12 minutes and 10 seconds. */
const LEFT_MS = 3_985_930_000;

/** Example values: on the site they come from the API. */
const COMMUNITY: Community = {
  discordUrl: 'https://discord.gg/ejemplo',
  discordMembers: 1280,
  whatsappChannelUrl: 'https://whatsapp.com/channel/ejemplo',
};

/** The widgets the frame of the site shares with its pages. */
@Component({
  selector: 'mu-layout-section',
  imports: [CommunityLinks, LaunchCountdown, LaunchDate],
  templateUrl: './layout-section.html',
  styleUrl: './layout-section.css',
  host: { class: 'mu-stack' },
})
export class LayoutSection {
  protected readonly opensAt = '2027-01-16T00:00:00Z';
  protected readonly zone = 'America/Argentina/Buenos_Aires';
  protected readonly remaining = toCountdownParts(LEFT_MS);
  protected readonly community = COMMUNITY;
  protected readonly withoutMembers: Community = { ...COMMUNITY, discordMembers: null };
}
