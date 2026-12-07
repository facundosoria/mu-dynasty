import { Component, input } from '@angular/core';
import { Icon, type IconName } from '../icon';

/** There is nothing to show yet; the content says what to do about it. */
@Component({
  selector: 'mu-empty-state',
  imports: [Icon],
  templateUrl: './empty-state.html',
  styleUrl: './empty-state.css',
  host: { '[attr.title]': 'null' },
})
export class EmptyState {
  readonly title = input.required<string>();
  readonly icon = input.required<IconName>();
}
