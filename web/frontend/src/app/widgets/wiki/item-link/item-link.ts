import { Component, computed, inject, input } from '@angular/core';
import { Router } from '@angular/router';

/**
 * A link to the card of an item by its id. The card moves a short address like this one to
 * its canonical slug.
 */
@Component({
  selector: 'a[mu-item-link]',
  template: '<ng-content />',
  host: { '[attr.href]': 'href()', '(click)': 'follow($event)' },
})
export class ItemLink {
  readonly itemId = input.required<string>();

  protected readonly href = computed(() => `/wiki/items/${this.itemId()}`);
  private readonly router = inject(Router);

  /** A plain click stays in the application; the rest is left to the browser. */
  protected follow(event: MouseEvent): void {
    const modified = event.ctrlKey || event.metaKey || event.shiftKey || event.altKey;
    if (event.defaultPrevented || event.button !== 0 || modified) return;
    event.preventDefault();
    void this.router.navigateByUrl(this.href());
  }
}
