import { Component, input } from '@angular/core';

/** A full dot for who is connected and a hollow one for who is not, with its words. */
@Component({
  selector: 'mu-online-dot',
  template: `<span class="dot" aria-hidden="true"></span>
    <span class="mu-sr-only">{{ online() ? onlineText : offlineText }}</span>`,
  styleUrl: './online-dot.css',
  host: { '[attr.data-online]': 'online()' },
})
export class OnlineDot {
  readonly online = input.required<boolean>();

  protected readonly onlineText = $localize`En línea`;
  protected readonly offlineText = $localize`Desconectado`;
}
