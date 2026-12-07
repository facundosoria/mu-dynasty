import { Dialog, DialogConfig, type DialogRef } from '@angular/cdk/dialog';
import type { PositionStrategy } from '@angular/cdk/overlay';
import type { ComponentType } from '@angular/cdk/portal';
import { DOCUMENT, Injectable, Injector, type TemplateRef, inject } from '@angular/core';
import { makeInert } from './inert-background';
import { MODAL_FOCUS_PROVIDERS } from './modal-focus';
import { ModalState } from './modal-state';
import { ModalStyles } from './modal-styles';

export interface ModalOptions {
  readonly ariaLabel: string | null;
  readonly panelClass: string[];
  readonly data?: unknown;
  readonly positionStrategy?: PositionStrategy;
}

/**
 * What the dialog and the drawer share. The CDK traps the focus, closes on Escape and on the
 * backdrop and blocks the scroll; this adds the inert background and gives the focus back.
 */
@Injectable({ providedIn: 'root' })
export class ModalOpener {
  private readonly dialog = inject(Dialog);
  private readonly document = inject(DOCUMENT);
  private readonly state = inject(ModalState);
  private readonly injector = Injector.create({
    providers: MODAL_FOCUS_PROVIDERS,
    parent: inject(Injector),
  });
  private release: (() => void) | null = null;

  constructor() {
    ModalStyles.load();
  }

  open<R>(
    content: ComponentType<unknown> | TemplateRef<unknown>,
    options: ModalOptions,
  ): DialogRef<R> {
    const trigger = this.document.activeElement as HTMLElement | null;
    const config = Object.assign(new DialogConfig<unknown, DialogRef<R>>(), options, {
      ariaModal: true,
      injector: this.injector,
      autoFocus: 'first-tabbable',
      // Restored here: the CDK would try while the trigger is still inert.
      restoreFocus: false,
      backdropClass: 'mu-backdrop',
    });
    const ref = this.dialog.open<R>(content as ComponentType<unknown>, config);
    this.state.enter();
    this.release ??= makeInert(this.document.body);
    ref.closed.subscribe(() => {
      this.state.leave();
      if (!this.state.isOpen()) {
        this.release?.();
        this.release = null;
      }
      trigger?.focus();
    });
    return ref;
  }
}
