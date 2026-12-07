import {
  type AfterViewChecked,
  type AfterViewInit,
  Component,
  ElementRef,
  computed,
  inject,
  input,
} from '@angular/core';
import { Router } from '@angular/router';
import { keepFocus } from './keep-focus';
import { routeInternalLink } from './route-internal-link';

const HEADINGS = 'h2, h3, h4';
const HEADING_TAG = /<h[2-4]\b([^>]*)>/gi;
const SAFE_ID = /\sid\s*=\s*"([a-z0-9][\w-]*)"/i;

/**
 * The HTML of the contract (04-contrato.md §6), and the only place that binds `innerHTML`.
 * Angular sanitises it. Its sanitiser also drops the `id` of the headings the table of
 * contents points at, so those are put back one by one.
 * Hydrating writes the HTML of the server again: whoever had a link of it focused keeps it.
 */
@Component({
  selector: 'mu-rich-text',
  templateUrl: './rich-text.html',
  styleUrl: './rich-text.css',
  host: { '(click)': 'follow($event)' },
})
export class RichText implements AfterViewChecked, AfterViewInit {
  readonly html = input.required<string>();

  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly router = inject(Router);
  /** Taken before the first binding, while the HTML of the server is still in place. */
  private readonly restoreFocus = keepFocus(this.host);

  private readonly headingIds = computed(() =>
    Array.from(this.html().matchAll(HEADING_TAG), (tag) => SAFE_ID.exec(tag[1] ?? '')?.[1]),
  );

  ngAfterViewInit(): void {
    this.restoreFocus();
  }

  // Runs once the HTML is in place, on the server too.
  ngAfterViewChecked(): void {
    const ids = this.headingIds();
    this.host.querySelectorAll(HEADINGS).forEach((heading, index) => {
      const id = ids[index];
      if (id && heading.id !== id) heading.id = id;
    });
  }

  protected follow(event: MouseEvent): void {
    routeInternalLink(event, this.router);
  }
}
