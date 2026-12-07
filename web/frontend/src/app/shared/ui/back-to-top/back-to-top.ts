import { Component, DOCUMENT, inject } from '@angular/core';
import { focusWithoutScroll, scrollBehavior } from '../toc/scroll-behavior';
import { QuietButtonStyles } from '../toggle/quiet-button-styles';
import { ControlStyles } from '../field/control-styles';
import { Icon } from '../icon/icon';

/** Goes back to the start of the page. CSS decides when it shows, from the scroll. */
@Component({
  selector: 'mu-back-to-top',
  imports: [Icon],
  templateUrl: './back-to-top.html',
  styleUrl: './back-to-top.css',
  // Its scroll animation shows or hides it: reduced motion must leave it running.
  host: { 'data-motion': 'state' },
})
export class BackToTop {
  private readonly document = inject(DOCUMENT);

  constructor() {
    ControlStyles.load();
    QuietButtonStyles.load();
  }

  protected goUp(): void {
    this.document.defaultView?.scrollTo({ top: 0, behavior: scrollBehavior(this.document) });
    const main = this.document.querySelector('main');
    if (main) focusWithoutScroll(main);
  }
}
