import { NgTemplateOutlet } from '@angular/common';
import { Component, inject, input } from '@angular/core';
import { Router } from '@angular/router';
import { routeInternalLink } from '../rich-text/route-internal-link';

export type CardTone = 'amethyst' | 'rose';

/**
 * A card with a cut corner. With an `href` its title is the one link of the card and covers
 * all of it.
 */
@Component({
  selector: 'mu-card',
  imports: [NgTemplateOutlet],
  templateUrl: './card.html',
  styleUrls: ['../cut-surface.css', './card.css'],
  host: { '[attr.data-tone]': 'tone()', '[class.is-linked]': 'href() !== null' },
})
export class Card {
  readonly tone = input<CardTone>('amethyst');
  readonly eyebrow = input<string | null>(null);
  readonly href = input<string | null>(null);

  private readonly router = inject(Router);

  protected follow(event: MouseEvent): void {
    routeInternalLink(event, this.router);
  }
}
