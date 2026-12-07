import { Component, afterNextRender, inject, signal } from '@angular/core';
import { type CustomProperty, StylesheetService } from '@core';
import { Sample } from './sample.directive';

interface TokenGroups {
  readonly colors: readonly CustomProperty[];
  readonly sizes: readonly CustomProperty[];
  readonly spaces: readonly CustomProperty[];
}

const EMPTY: TokenGroups = { colors: [], sizes: [], spaces: [] };
const CUTS = ['slant', 'corner', 'facet'] as const;

/** The tokens as the browser sees them: read from the style sheets, never written twice. */
@Component({
  selector: 'mu-tokens-section',
  imports: [Sample],
  templateUrl: './tokens-section.html',
  styleUrl: './tokens-section.css',
})
export class TokensSection {
  protected readonly groups = signal(EMPTY);
  protected readonly cuts = CUTS;

  constructor() {
    const stylesheets = inject(StylesheetService);
    afterNextRender(() => {
      this.groups.set({
        colors: stylesheets.customProperties('--mu-color-'),
        sizes: stylesheets.customProperties('--mu-font-size-'),
        spaces: stylesheets.customProperties('--mu-space-'),
      });
    });
  }
}
