import { Component, input } from '@angular/core';
import type { FaqItem } from '@data-access/models';
import { Disclosure, RichText } from '@shared/ui';

/** Frequent questions, each one in a disclosure. */
@Component({
  selector: 'mu-faq-list',
  imports: [Disclosure, RichText],
  templateUrl: './faq-list.html',
  styleUrl: './faq-list.css',
})
export class FaqList {
  readonly items = input.required<readonly FaqItem[]>();
  /** Disclosures of the same group open one at a time. */
  readonly group = input<string | null>(null);
  readonly headingLevel = input<3 | 4>(3);
}
