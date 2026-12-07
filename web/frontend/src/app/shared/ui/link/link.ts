import { Component, booleanAttribute, input } from '@angular/core';
import { Icon } from '../icon';

export type LinkVariant = 'default' | 'nav' | 'accent' | 'rose' | 'muted';

/** A link of the site. The current page of a `nav` link is marked with `aria-current`. */
@Component({
  selector: 'a[mu-link]',
  imports: [Icon],
  templateUrl: './link.html',
  styleUrl: './link.css',
  host: {
    '[attr.data-variant]': 'variant()',
    '[attr.target]': "external() ? '_blank' : null",
    '[attr.rel]': "external() ? 'noopener noreferrer' : null",
  },
})
export class Link {
  readonly variant = input<LinkVariant>('default');
  readonly external = input(false, { transform: booleanAttribute });
}
