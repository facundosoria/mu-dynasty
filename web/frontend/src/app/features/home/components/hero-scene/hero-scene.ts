import { Component, booleanAttribute, input } from '@angular/core';
import { Picture } from '@shared/ui/picture';
import { HERO_ART, type HeroArt } from './hero-art';
import { HeroEffects } from './hero-effects';

/** On a phone the art is dimmed and cropped: a smaller file is enough. */
const LANDSCAPE_SIZES = '(min-width: 1025px) 100vw, (min-width: 768px) 1440px, 640px';

/**
 * The layers of art behind the hero (02-frontend.md §7.5). The landscape makes the largest
 * paint; everything above it is decoration that never needs a script.
 */
@Component({
  selector: 'mu-hero-scene',
  imports: [HeroEffects, Picture],
  templateUrl: './hero-scene.html',
  styleUrls: ['./hero-frame.css', './hero-scene.css'],
  host: { 'aria-hidden': 'true' },
})
export class HeroScene {
  readonly art = input<HeroArt>(HERO_ART);
  /** Whether the layers make their entrance. */
  readonly entering = input(false, { transform: booleanAttribute });

  protected readonly landscapeSizes = LANDSCAPE_SIZES;
}
