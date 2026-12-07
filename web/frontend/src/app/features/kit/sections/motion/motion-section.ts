import { Component, DOCUMENT, afterNextRender, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { PreferencesStore } from '@core';
import { Ambient, MotionService, ParallaxScene } from '@shared/motion';

const REVEALS = ['rise', 'fade', 'rise', 'fade', 'rise', 'fade', 'rise', 'fade'] as const;
const DEPTHS = ['far', 'middle', 'near'] as const;

/** An animation in progress that moves something: the ones that only show state do not count. */
function moves(animation: Animation): boolean {
  const target = (animation.effect as Partial<KeyframeEffect> | null)?.target;
  return animation.playState === 'running' && target?.getAttribute('data-motion') !== 'state';
}

/** Every piece of the motion engine, to look at it and to test it in a browser. */
@Component({
  selector: 'mu-motion-section',
  imports: [Ambient, ParallaxScene],
  templateUrl: './motion-section.html',
  styleUrl: './motion-section.css',
})
export class MotionSection {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  protected readonly motion = inject(MotionService);
  protected readonly preferences = inject(PreferencesStore);

  protected readonly reveals = REVEALS;
  protected readonly depths = DEPTHS;
  protected readonly present = signal(true);
  protected readonly alternate = signal(false);

  /**
   * Counted once after the first render and then on request: a counter that refreshed by
   * itself would render the whole design kit again and again.
   */
  protected readonly running = signal(0);

  constructor() {
    afterNextRender(() => {
      this.count();
    });
  }

  protected count(): void {
    // Not every environment implements the Web Animations API.
    const page: Partial<Pick<Document, 'getAnimations'>> = this.document;
    const animations = page.getAnimations ? this.document.getAnimations() : [];
    this.running.set(animations.filter(moves).length);
  }

  protected reduce(event: Event): void {
    this.preferences.setReducedMotion((event.target as HTMLInputElement).checked);
  }

  protected togglePresence(): void {
    this.present.update((present) => !present);
  }

  protected swap(): void {
    this.motion.transition(() => {
      this.alternate.update((alternate) => !alternate);
    });
  }

  protected visit(event: Event): void {
    event.preventDefault();
    void this.router.navigateByUrl('/ranking');
  }
}
