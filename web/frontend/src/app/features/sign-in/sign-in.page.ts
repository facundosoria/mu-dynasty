import { Component, DestroyRef, inject } from '@angular/core';
import { Meta } from '@angular/platform-browser';
import { RouterLink } from '@angular/router';
import { Badge, Button, PreloadOnIntent } from '@shared/ui';

/** What will be the way into an account. Until then there is nothing to fill in. */
@Component({
  selector: 'mu-sign-in-page',
  imports: [Badge, Button, PreloadOnIntent, RouterLink],
  templateUrl: './sign-in.page.html',
  styleUrl: './sign-in.page.css',
  host: { class: 'mu-container mu-section mu-stack' },
})
export class SignInPage {
  constructor() {
    const meta = inject(Meta);
    meta.updateTag({ name: 'robots', content: 'noindex' });
    // The mark belongs to this page only.
    inject(DestroyRef).onDestroy(() => {
      meta.removeTag('name="robots"');
    });
  }
}
