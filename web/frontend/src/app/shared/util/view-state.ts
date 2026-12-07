import type { Problem } from './problem';

/** What a view with data can be showing (02-frontend.md §5.2). */
export type ViewState<T> =
  | { readonly status: 'loading' }
  | { readonly status: 'empty' }
  | { readonly status: 'error'; readonly problem: Problem }
  | { readonly status: 'offline' }
  | { readonly status: 'ready'; readonly value: T; readonly refreshing: boolean };

export function isReady<T>(
  state: ViewState<T>,
): state is Extract<ViewState<T>, { status: 'ready' }> {
  return state.status === 'ready';
}
