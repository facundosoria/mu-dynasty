import { Component, input } from '@angular/core';
import type { GuildRef } from '@data-access/models';
import { GuildLogo } from './guild-logo';

/** The crest and the name of a guild, or a dash for whoever has none. */
@Component({
  selector: 'mu-guild-tag',
  imports: [GuildLogo],
  template: `@if (guild(); as owned) {
      <mu-guild-logo [logo]="owned.logo" />
      <span>{{ owned.name }}</span>
    } @else {
      <span aria-hidden="true">—</span>
      <span class="mu-sr-only" i18n>Sin guild</span>
    }`,
  styleUrl: './guild-tag.css',
})
export class GuildTag {
  readonly guild = input.required<GuildRef | null>();
}
