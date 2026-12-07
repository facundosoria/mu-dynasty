import { isPlatformServer } from '@angular/common';
import { DOCUMENT, Directive, ElementRef, PLATFORM_ID, effect, inject, input } from '@angular/core';
import { MotionService } from './motion.service';

/** Distance to the target below which the scene is considered to be there. */
const SETTLED = 0.001;
/** An ease of zero would never arrive, and the frames would never stop. */
const MIN_EASE = 0.01;

interface Point {
  x: number;
  y: number;
}

/** From a position along a side of the scene to the range -1 to 1. */
function toRange(offset: number, size: number): number {
  return size > 0 ? Math.min(Math.max((offset / size) * 2 - 1, -1), 1) : 0;
}

/**
 * Writes `--px` and `--py` (-1 to 1) on its host as the pointer moves over it, easing one
 * frame at a time. The layers move in CSS (`.mu-parallax-layer`). It writes the properties
 * from code, so no change detection runs.
 */
@Directive({ selector: '[muParallaxScene]' })
export class ParallaxScene {
  /** Smoothing factor per frame, from 0 to 1. */
  readonly muParallaxEase = input(0.08);

  constructor() {
    if (isPlatformServer(inject(PLATFORM_ID))) return;
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const view = inject(DOCUMENT).defaultView;
    const motion = inject(MotionService);
    effect((onCleanup) => {
      if (!view || motion.reduced() || !motion.finePointer()) return;
      onCleanup(this.follow(host, view));
    });
  }

  /** Starts following the pointer and returns the function that undoes everything. */
  private follow(host: HTMLElement, view: Window): () => void {
    const target: Point = { x: 0, y: 0 };
    const current: Point = { x: 0, y: 0 };
    let frame: number | null = null;

    const step = (): void => {
      const ease = Math.min(Math.max(this.muParallaxEase(), MIN_EASE), 1);
      current.x += (target.x - current.x) * ease;
      current.y += (target.y - current.y) * ease;
      const settled =
        Math.abs(target.x - current.x) < SETTLED && Math.abs(target.y - current.y) < SETTLED;
      if (settled) Object.assign(current, target);
      host.style.setProperty('--px', current.x.toFixed(4));
      host.style.setProperty('--py', current.y.toFixed(4));
      frame = settled ? null : view.requestAnimationFrame(step);
    };
    const moveTo = (x: number, y: number): void => {
      Object.assign(target, { x, y });
      frame ??= view.requestAnimationFrame(step);
    };
    const move = (event: PointerEvent): void => {
      // A machine with a mouse may also have a touch screen.
      if (event.pointerType === 'touch') return;
      const box = host.getBoundingClientRect();
      moveTo(
        toRange(event.clientX - box.left, box.width),
        toRange(event.clientY - box.top, box.height),
      );
    };
    const leave = (): void => {
      moveTo(0, 0);
    };

    host.addEventListener('pointermove', move, { passive: true });
    host.addEventListener('pointerleave', leave, { passive: true });
    return () => {
      host.removeEventListener('pointermove', move);
      host.removeEventListener('pointerleave', leave);
      if (frame !== null) view.cancelAnimationFrame(frame);
      host.style.removeProperty('--px');
      host.style.removeProperty('--py');
    };
  }
}
