import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { SEARCH_LAUNCHER, SeoService } from '@core';
import { Button, PreloadOnIntent, SearchInput } from '@shared/ui';

/** The page of an address that does not exist; it answers 404. */
@Component({
  selector: 'mu-not-found-page',
  imports: [Button, PreloadOnIntent, RouterLink, SearchInput],
  templateUrl: './not-found.page.html',
  styleUrl: './not-found.page.css',
  host: { class: 'mu-container mu-section mu-stack' },
})
export class NotFoundPage {
  private readonly search = inject(SEARCH_LAUNCHER);

  protected readonly query = signal('');

  constructor() {
    inject(SeoService).setNotFound();
  }

  protected find(): void {
    const query = this.query().trim();
    if (query) this.search.open(query);
  }
}
