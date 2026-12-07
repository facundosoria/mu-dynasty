import { Component, booleanAttribute, input } from '@angular/core';
import type { HeroArt } from './hero-art';
import { BOLTS, GLINTS } from './hero-bolts.data';
import { FIRE_EMBERS, FIRE_TONGUES } from './hero-fire.data';

/** The texture of the wings, published in two widths only. */
const WINGS = {
  avif: '/img/hero/wings-640.avif 640w, /img/hero/wings-1280.avif 1280w',
  webp: '/img/hero/wings-640.webp 640w, /img/hero/wings-1280.webp 1280w',
  sizes: '(min-width: 1025px) 34vw, (min-width: 768px) 482px, 308px',
} as const;

/** The wings, the fire, the lightning and the fog over the landscape of the hero. */
@Component({
  selector: 'mu-hero-effects',
  templateUrl: './hero-effects.html',
  styleUrls: [
    './hero-frame.css',
    './hero-effects.css',
    './hero-motion.css',
    './hero-fire.generated.css',
    './hero-storm.generated.css',
  ],
})
export class HeroEffects {
  readonly art = input.required<HeroArt>();
  /** Whether the layers make their entrance. */
  readonly entering = input(false, { transform: booleanAttribute });

  protected readonly wings = WINGS;
  protected readonly lazy = 'lazy';
  protected readonly stretch = 'none';
  protected readonly tongues = FIRE_TONGUES;
  protected readonly embers = FIRE_EMBERS;
  protected readonly bolts = BOLTS;
  protected readonly glints = GLINTS;
}
