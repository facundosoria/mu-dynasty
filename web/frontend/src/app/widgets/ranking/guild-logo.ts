import { Component, computed, input } from '@angular/core';
import { GUILD_LOGO_PALETTE } from './guild-logo.palette';
import { parseGuildLogo } from './parse-guild-logo';

const SIDE = 8;

/** The 8 × 8 crest of a guild. Decorative: the name of the guild goes next to it. */
@Component({
  selector: 'mu-guild-logo',
  template: `@if (pixels(); as cells) {
    <svg viewBox="0 0 8 8" [attr.shape-rendering]="'crispEdges'" focusable="false">
      @for (cell of cells; track cell.index) {
        <rect [attr.x]="cell.x" [attr.y]="cell.y" width="1" height="1" [attr.fill]="cell.color" />
      }
    </svg>
  }`,
  styleUrl: './guild-logo.css',
  host: { 'aria-hidden': 'true', '[attr.data-size]': 'size()' },
})
export class GuildLogo {
  /** 64 hexadecimal digits. */
  readonly logo = input.required<string>();
  readonly size = input<'sm' | 'md' | 'lg'>('sm');

  /** The pixels that paint something; null for a text that is not a crest. */
  protected readonly pixels = computed(
    () =>
      parseGuildLogo(this.logo())?.flatMap((colorIndex, index) => {
        const color = GUILD_LOGO_PALETTE[colorIndex];
        return color ? [{ index, color, x: index % SIDE, y: Math.floor(index / SIDE) }] : [];
      }) ?? null,
  );
}
