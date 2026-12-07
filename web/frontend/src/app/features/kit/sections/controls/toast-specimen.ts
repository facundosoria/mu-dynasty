import { Component, type OnInit, inject, input } from '@angular/core';
import { ToastOutlet, ToastService, type ToastTone } from '@shared/ui';

/** A toast that stays: it has its own service and holds the countdown. */
@Component({
  selector: 'mu-toast-specimen',
  imports: [ToastOutlet],
  providers: [ToastService],
  template: `<mu-toast-outlet data-force-preview />`,
})
export class ToastSpecimen implements OnInit {
  readonly message = input.required<string>();
  readonly tone = input<ToastTone>('info');

  private readonly toasts = inject(ToastService);

  ngOnInit(): void {
    this.toasts.hold('focus');
    this.toasts.show(this.message(), this.tone());
  }
}
