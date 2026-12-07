import type { HttpResourceRef } from '@angular/common/http';
import { type Signal, computed, effect, inject, untracked } from '@angular/core';
import type { Problem, ViewState } from '@shared/util';
import { ConnectivityService } from '../platform/connectivity.service';
import { ApiError } from './api-error';
import { genericProblem } from './parse-problem';
import { withUserTexts } from './problem.interceptor';

export interface ViewStateOptions<T> {
  readonly isEmpty?: (value: T) => boolean;
}

/** An error that did not go through the interceptor, such as a response that is not JSON. */
function problemOf(error: Error): Problem {
  return error instanceof ApiError ? error.problem : withUserTexts(genericProblem(200));
}

/**
 * The state of a view that shows a resource (02-frontend.md §5.2). A failed request is
 * tried again when the connection comes back. Call it in an injection context.
 */
export function toViewState<T>(
  resource: HttpResourceRef<T | undefined>,
  options: ViewStateOptions<T> = {},
): Signal<ViewState<T>> {
  const { online } = inject(ConnectivityService);

  let wasOnline = untracked(online);
  effect(() => {
    const isOnline = online();
    if (isOnline && !wasOnline && untracked(resource.error)) {
      untracked(() => resource.reload());
    }
    wasOnline = isOnline;
  });

  return computed((): ViewState<T> => {
    const error = resource.error();
    if (error) {
      const problem = problemOf(error);
      return !online() || problem.kind === 'network'
        ? { status: 'offline' }
        : { status: 'error', problem };
    }
    if (!resource.hasValue()) return { status: 'loading' };
    const value = resource.value() as T;
    if (options.isEmpty?.(value)) return { status: 'empty' };
    return { status: 'ready', value, refreshing: resource.isLoading() };
  });
}
