import { Component, booleanAttribute, input, output } from '@angular/core';
import { Button } from '../button';
import { Icon } from '../icon';

/**
 * Something failed, or there is no connection. It receives the texts already written: it
 * knows nothing about the codes of the problems.
 */
@Component({
  selector: 'mu-error-state',
  imports: [Button, Icon],
  templateUrl: './error-state.html',
  styleUrls: ['../empty-state/empty-state.css', './error-state.css'],
  host: {
    '[attr.role]': "offline() ? 'status' : 'alert'",
    '[attr.title]': 'null',
    '[class.is-offline]': 'offline()',
  },
})
export class ErrorState {
  readonly title = input.required<string>();
  /** What the user can do about it. */
  readonly action = input<string | null>(null);
  /** The `traceId` of the problem. */
  readonly supportCode = input<string | null>(null);
  readonly offline = input(false, { transform: booleanAttribute });
  readonly retry = output();
}
