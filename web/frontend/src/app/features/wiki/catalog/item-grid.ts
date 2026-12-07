import { Component, booleanAttribute, input } from '@angular/core';
import { ItemCard } from '../components/item-card/item-card';
import type { WikiItem, WikiTables } from '../domain';

/**
 * The cards of one group. As a `ghost` it only holds their places, so that a group that is
 * not drawn yet already takes its height.
 */
@Component({
  selector: 'mu-item-grid',
  imports: [ItemCard],
  template: `<ul role="list" [attr.aria-hidden]="ghost() ? 'true' : null">
    @for (item of items(); track item.id) {
      <li>
        @if (!ghost()) {
          <mu-item-card [item]="item" [tables]="tables()" />
        }
      </li>
    }
  </ul>`,
  styleUrl: './item-grid.css',
})
export class ItemGrid {
  readonly items = input.required<readonly WikiItem[]>();
  readonly tables = input.required<WikiTables>();
  readonly ghost = input(false, { transform: booleanAttribute });
}
