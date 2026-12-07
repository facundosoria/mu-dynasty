import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, contentChild, input, output } from '@angular/core';
import type { ViewState } from '@shared/util';
import { ErrorState } from '../error-state';
import {
  EmptyTemplate,
  ErrorTemplate,
  LoadingTemplate,
  OfflineTemplate,
  ReadyTemplate,
} from './templates';

/**
 * Picks the template of what a view with data is showing (02-frontend.md §5.2). While it is
 * refreshing, the content stays on screen.
 */
@Component({
  selector: 'mu-async-view',
  imports: [ErrorState, NgTemplateOutlet],
  templateUrl: './async-view.html',
  styleUrl: './async-view.css',
  host: { '[attr.aria-busy]': 'busy()' },
})
export class AsyncView<T> {
  readonly state = input.required<ViewState<T>>();
  /** Replaces the title of the default error. */
  readonly errorTitle = input<string | null>(null);
  /** Replaces the advice of the default error. */
  readonly errorAction = input<string | null>(null);
  readonly retry = output();

  protected readonly ready = contentChild<ReadyTemplate<T>>(ReadyTemplate);
  protected readonly loading = contentChild(LoadingTemplate);
  protected readonly empty = contentChild(EmptyTemplate);
  protected readonly error = contentChild(ErrorTemplate);
  protected readonly offline = contentChild(OfflineTemplate);

  protected readonly busy = computed(() => {
    const state = this.state();
    return state.status === 'loading' || (state.status === 'ready' && state.refreshing);
  });
}
