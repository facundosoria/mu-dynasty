import type { DialogRef } from '@angular/cdk/dialog';
import { createGlobalPositionStrategy } from '@angular/cdk/overlay';
import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  DestroyRef,
  HostAttributeToken,
  Injector,
  type TemplateRef,
  afterRenderEffect,
  inject,
  input,
  model,
  untracked,
  viewChild,
} from '@angular/core';
import { ModalOpener } from '../dialog/modal-opener';
import { ControlStyles } from '../field/control-styles';
import { Icon } from '../icon/icon';

/** A panel that slides from one side, modal like a dialog. */
@Component({
  selector: 'mu-drawer',
  imports: [Icon, NgTemplateOutlet],
  templateUrl: './drawer.html',
  styleUrl: './drawer.css',
})
export class Drawer {
  readonly open = model(false);
  readonly side = input<'start' | 'end'>('end');
  readonly label = input.required<string>();

  /** Set by the design kit alone: the panel drawn in place, as it looks when open. */
  protected readonly preview =
    inject(new HostAttributeToken('data-force-preview'), { optional: true }) !== null;

  private readonly panel = viewChild.required<TemplateRef<unknown>>('panel');
  private readonly modal = inject(ModalOpener);
  private readonly injector = inject(Injector);
  private ref: DialogRef | null = null;
  private destroyed = false;

  constructor() {
    ControlStyles.load();
    afterRenderEffect(() => {
      const open = this.open();
      untracked(() => {
        if (open) this.show();
        else this.ref?.close();
      });
    });
    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.ref?.close();
    });
  }

  private show(): void {
    if (this.ref) return;
    const side = this.side();
    const position = createGlobalPositionStrategy(this.injector).top('0');
    const ref = this.modal.open(this.panel(), {
      ariaLabel: this.label(),
      panelClass: ['mu-modal', 'mu-drawer', `mu-drawer-${side}`],
      positionStrategy: side === 'start' ? position.start('0') : position.end('0'),
    });
    ref.closed.subscribe(() => {
      this.ref = null;
      // A destroyed drawer has nobody left to tell.
      if (!this.destroyed) this.open.set(false);
    });
    this.ref = ref;
  }
}
