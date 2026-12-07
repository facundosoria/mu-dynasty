import {
  Component,
  DestroyRef,
  HostAttributeToken,
  type ElementRef,
  Injectable,
  afterNextRender,
  afterRenderEffect,
  computed,
  inject,
  signal,
  untracked,
  viewChild,
} from '@angular/core';
import { PausableTimeout } from '@shared/motion';
import { ModalState } from '../dialog/modal-state';
import { leftElement } from '../field/focus';
import { ToastService } from './toast.service';
import { ControlStyles } from '../field/control-styles';
import { Icon } from '../icon/icon';

/** How long a new live region stays empty: what it is born with is not announced. */
export const REGION_SETTLE_MS = 100;

/** The mounted outlets, oldest first. */
@Injectable({ providedIn: 'root' })
class OutletRegistry {
  readonly outlets = signal<readonly ToastOutlet[]>([]);
}

/**
 * Where toasts appear. The shell mounts one; any further instance of the same service stays
 * empty.
 */
@Component({
  selector: 'mu-toast-outlet',
  imports: [Icon],
  templateUrl: './toast-outlet.html',
  styleUrl: './toast-outlet.css',
})
export class ToastOutlet {
  protected readonly toasts = inject(ToastService);
  private readonly modal = inject(ModalState);
  private readonly registry = inject(OutletRegistry);
  protected readonly active = computed(
    () => this.registry.outlets().find((outlet) => outlet.toasts === this.toasts) === this,
  );
  /** Set by the design kit alone: drawn in place, with its own toasts. */
  protected readonly preview =
    inject(new HostAttributeToken('data-force-preview'), { optional: true }) !== null;
  private readonly region = viewChild.required<ElementRef<HTMLElement>>('region');
  /** False only while an outlet fetched for a toast already waiting lets its region settle. */
  protected readonly settled = signal(this.preview || this.toasts.current() === null);

  constructor() {
    ControlStyles.load();
    this.registry.outlets.update((all) => [...all, this]);
    const destroyRef = inject(DestroyRef);
    destroyRef.onDestroy(() => {
      this.registry.outlets.update((all) => all.filter((outlet) => outlet !== this));
    });
    afterNextRender(() => {
      if (this.settled()) return;
      const settling = new PausableTimeout(() => {
        this.settled.set(true);
      });
      settling.reset(REGION_SETTLE_MS);
      settling.resume();
      destroyRef.onDestroy(() => {
        settling.cancel();
      });
    });
    // Modals sit in the top layer: only a popover shown after them can be above.
    afterRenderEffect(() => {
      const toast = this.toasts.current();
      const region = this.region().nativeElement;
      untracked(() => {
        if (this.preview || !('showPopover' in region)) return;
        const shown = region.matches(':popover-open');
        if (shown && !(toast && this.modal.isOpen())) return;
        if (shown) region.hidePopover();
        region.showPopover();
      });
    });
  }

  protected leave(event: FocusEvent): void {
    if (leftElement(event)) this.toasts.release('focus');
  }
}
