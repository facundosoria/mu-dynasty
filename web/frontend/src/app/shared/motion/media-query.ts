import { BreakpointObserver } from '@angular/cdk/layout';
import { isPlatformServer } from '@angular/common';
import { Injector, PLATFORM_ID, type Signal, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { map } from 'rxjs';

/**
 * Call it in an injection context. What it returns says, as a signal, whether a media query
 * matches; the server answers false. Not to be called from inside a `computed`: it may create
 * a subscription.
 */
export function injectMediaQuery(): (query: string) => Signal<boolean> {
  const observer = inject(BreakpointObserver);
  const injector = inject(Injector);
  const isServer = isPlatformServer(inject(PLATFORM_ID));
  return (query) => {
    if (isServer) return signal(false).asReadonly();
    return toSignal(observer.observe(query).pipe(map((state) => state.matches)), {
      initialValue: observer.isMatched(query),
      injector,
    });
  };
}
