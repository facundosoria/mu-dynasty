import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input } from '@angular/core';
import type { Community } from '@data-access/models';
import { Button } from '@shared/ui/button';
import { Icon, type IconName } from '@shared/ui/icon';
import { Panel } from '@shared/ui/panel';
import { formatNumber } from '@shared/util';

export type CommunityVariant = 'buttons' | 'band' | 'bar';

interface CommunityLink {
  readonly icon: IconName;
  readonly href: string;
  readonly name: string;
  /** What following it does. */
  readonly action: string;
  /** What each variant draws next to the icon. */
  readonly text: Record<CommunityVariant, string>;
  /** Name for assistive technology; it holds what is drawn. */
  readonly label: Record<CommunityVariant, string>;
  /** What the band says under the name, or null. */
  readonly detail: string | null;
}

/** The Discord and the WhatsApp channel of the community. The addresses come from the API. */
@Component({
  selector: 'mu-community-links',
  imports: [Button, Icon, NgTemplateOutlet, Panel],
  templateUrl: './community-links.html',
  styleUrls: ['./bar-item.css', './community-links.css'],
  host: { '[attr.data-variant]': 'variant()' },
})
export class CommunityLinks {
  readonly community = input.required<Community>();
  readonly variant = input<CommunityVariant>('buttons');

  protected readonly links = computed<readonly CommunityLink[]>(() => {
    const { discordUrl, discordMembers, whatsappChannelUrl } = this.community();
    const newTab = (name: string): string => $localize`${name}:name: (se abre en otra pestaña)`;
    // WhatsApp is a channel of announcements: it is followed, not joined.
    const follow = $localize`Seguir el canal`;
    const join = $localize`Entrar al Discord`;
    const channel = $localize`Seguir el canal de WhatsApp`;
    return [
      {
        icon: 'discord',
        href: discordUrl,
        name: 'Discord',
        action: join,
        text: { buttons: 'Discord', band: join, bar: 'Discord' },
        label: { buttons: newTab('Discord'), band: newTab(join), bar: newTab('Discord') },
        detail:
          discordMembers === null
            ? null
            : $localize`${formatNumber(discordMembers)}:count: miembros`,
      },
      {
        icon: 'whatsapp',
        href: whatsappChannelUrl,
        name: 'WhatsApp',
        action: follow,
        text: { buttons: follow, band: follow, bar: 'WhatsApp' },
        label: {
          buttons: newTab(channel),
          band: newTab(channel),
          bar: newTab($localize`WhatsApp: seguir el canal`),
        },
        detail: $localize`Canal de anuncios`,
      },
    ];
  });
}
