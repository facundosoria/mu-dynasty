import { isPlatformServer } from '@angular/common';
import {
  ApplicationRef,
  DOCUMENT,
  Injectable,
  PLATFORM_ID,
  computed,
  inject,
  signal,
} from '@angular/core';
import { injectMediaQuery } from './media-query';

const REDUCED_QUERY = '(prefers-reduced-motion: reduce)';
const FINE_POINTER_QUERY = '(hover: hover) and (pointer: fine)';
const ATTRIBUTE = 'data-motion';

type MotionPreference = 'reduced' | 'full' | null;

function ignore(): void {
  // A skipped transition is not a failure: the change has been applied all the same.
}

/** Resolves how much the site may move, and applies changes inside view transitions. */
@Injectable({ providedIn: 'root' })
export class MotionService {
  private readonly document = inject(DOCUMENT);
  private readonly application = inject(ApplicationRef);
  private readonly watch = injectMediaQuery();
  private readonly isServer = isPlatformServer(inject(PLATFORM_ID));
  private readonly preference = signal<MotionPreference>(null);
  private readonly systemReduced = this.watch(REDUCED_QUERY);

  /** True if the system or the user asks for less motion. */
  readonly reduced = computed(() => {
    if (this.isServer) return false;
    const preference = this.preference();
    return preference === null ? this.systemReduced() : preference === 'reduced';
  });

  /** True with a fine pointer that can hover (mouse or trackpad). */
  readonly finePointer = this.watch(FINE_POINTER_QUERY);

  /** null = follow the system. The root calls it with the stored preference. */
  setUserPreference(value: MotionPreference): void {
    this.preference.set(value);
    if (this.isServer) return;
    // The style sheet answers the media query by itself: the attribute only says a choice.
    const root = this.document.documentElement;
    if (value === null) root.removeAttribute(ATTRIBUTE);
    else root.setAttribute(ATTRIBUTE, value);
  }

  /**
   * Applies a change of state inside a view transition. Without support, with reduced
   * motion or on the server it just calls `update()`.
   */
  transition(update: () => void): void {
    const page: Partial<Pick<Document, 'startViewTransition'>> = this.document;
    if (this.isServer || this.reduced() || !page.startViewTransition) {
      update();
      return;
    }
    const transition = this.document.startViewTransition(() => {
      update();
      // The browser takes the new picture when this returns: render before that.
      this.application.tick();
    });
    // An error thrown by update() still reaches the error handler by `updateCallbackDone`.
    transition.ready.catch(ignore);
    transition.finished.catch(ignore);
  }
}
