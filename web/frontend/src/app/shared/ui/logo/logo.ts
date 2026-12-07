import { Component, Injectable, booleanAttribute, computed, inject, input } from '@angular/core';
import { Ambient } from '@shared/motion';

export type LogoVariant = 'full' | 'horizontal' | 'emblem' | 'mono';

interface Frame {
  readonly viewBox: string;
  readonly width: number;
  readonly height: number;
}

const WITH_NAME: Frame = { viewBox: '126 40 549 480', width: 549, height: 480 };
const FRAMES: Record<LogoVariant, Frame> = {
  full: WITH_NAME,
  mono: WITH_NAME,
  horizontal: { viewBox: '0 8 470 94', width: 470, height: 94 },
  emblem: { viewBox: '160 40 480 310', width: 480, height: 310 },
};

/**
 * Numbers the logos of a page. The generator of the CDK would do, but the only entry point that
 * exports it brings the whole accessibility kit into the first download.
 */
@Injectable({ providedIn: 'root' })
class LogoIds {
  private count = 0;

  next(): string {
    return `mu-logo-${String(this.count++)}`;
  }
}

/**
 * The logo as inline SVG. Its size is set by whoever uses it, through `--logo-block-size`.
 */
@Component({
  selector: 'mu-logo',
  templateUrl: './logo.html',
  styleUrl: './logo.css',
  host: { '[attr.data-variant]': 'variant()', '[class.is-animated]': 'animated()' },
  // Not a host directive: that would keep the logo and its drawing in the initial bundle.
  imports: [Ambient],
})
export class Logo {
  readonly variant = input<LogoVariant>('full');
  /** Starts the aura and the beat of the wings. */
  readonly animated = input(false, { transform: booleanAttribute });

  /** Keeps apart the gradients of two logos on one page. */
  protected readonly uid = inject(LogoIds).next();

  protected readonly frame = computed(() => FRAMES[this.variant()]);

  protected readonly label = computed(() =>
    this.variant() === 'emblem' ? $localize`MU Dynasty` : $localize`MU Dynasty · Reforge`,
  );

  /** What fills each part: the colours of the art, or the current colour in `mono`. */
  protected readonly paint = computed(() => {
    if (this.variant() === 'mono') {
      const ink = 'currentColor';
      return {
        leftWing: ink,
        rightWing: ink,
        edge: 'none',
        core: 'none',
        silver: ink,
        accent: ink,
        gem: ink,
        letters: ink,
        frame: 6,
      };
    }
    return {
      leftWing: this.ref('featherL'),
      rightWing: this.ref('featherR'),
      edge: '#0b0912',
      core: '#110c1b',
      silver: this.ref('silver'),
      accent: '#b79bff',
      gem: this.ref('gem'),
      letters: '#c9b5ff',
      frame: 5,
    };
  });

  protected ref(name: string): string {
    return `url(#${this.uid}-${name})`;
  }
}
