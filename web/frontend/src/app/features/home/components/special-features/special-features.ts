import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Card, type CardTone } from '@shared/ui/card';
import { Link, PreloadOnIntent } from '@shared/ui/link';
import { SectionHeader } from '@shared/ui/section-header';
import { formatNumber } from '@shared/util';

// Counts of `ancientSets` and `items` in docs/wiki/data/wiki-data.json, until the wiki data
// gives them to this page.
const ANCIENT_SETS = 38;
const ITEMS = 602;

interface Feature {
  readonly eyebrow: string;
  readonly tone: CardTone;
  readonly title: string;
  readonly text: string;
  readonly href: string;
}

/** «Qué tiene de especial»: what sets the server apart, each with its page of the wiki. */
@Component({
  selector: 'mu-special-features',
  imports: [Card, Link, PreloadOnIntent, RouterLink, SectionHeader],
  templateUrl: './special-features.html',
  styleUrls: ['../home-block.css', './special-features.css'],
})
export class SpecialFeatures {
  protected readonly features: readonly Feature[] = [
    {
      eyebrow: $localize`Refinamiento`,
      tone: 'amethyst',
      title: $localize`Cada tier sube distinto`,
      text: $localize`Una curva de +0 a +15 propia: los últimos niveles valen mucho más que los primeros.`,
      href: '/wiki/refinamiento',
    },
    {
      eyebrow: $localize`Ancient sets`,
      tone: 'rose',
      title: $localize`${formatNumber(ANCIENT_SETS)}:count: sets ancestrales`,
      text: $localize`Opciones que se activan según cuántas piezas del set lleves puestas.`,
      href: '/wiki/ancient',
    },
    {
      eyebrow: $localize`Wiki completa`,
      tone: 'amethyst',
      title: $localize`${formatNumber(ITEMS)}:count: items con simulador`,
      text: $localize`Fichas con los números reales del servidor y un comparador de sets.`,
      href: '/wiki',
    },
  ];
}
