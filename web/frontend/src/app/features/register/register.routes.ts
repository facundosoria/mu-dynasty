// First, before any module that builds a schema.
import './zod-without-eval';
import { inject } from '@angular/core';
import type { CanActivateFn, Routes } from '@angular/router';
import { PageService } from '@core';
import { RegisterPage, registerDescription } from './register.page';

/** The policy lets Turnstile run only in a document served for these paths (server/csp.ts). */
const SERVED_WITH_TURNSTILE = /^\/registro(?:\/|$)/;

/**
 * The policy belongs to the document: reached from another page without loading one, the
 * challenge would be blocked, so the registration asks the server for its own.
 */
export const ownDocument: CanActivateFn = (_route, state) => {
  const page = inject(PageService);
  const loaded = page.loadedPath();
  // Unknown in the server render and in the prerender, where there is nothing to do.
  if (loaded === null || SERVED_WITH_TURNSTILE.test(loaded)) return true;
  // For an address the policy would not cover either, loading would never end.
  const [target = ''] = state.url.split(/[?#]/);
  if (!SERVED_WITH_TURNSTILE.test(target)) return true;
  page.load(state.url);
  return false;
};

export default [
  {
    path: '',
    component: RegisterPage,
    canActivate: [ownDocument],
    title: $localize`Crear cuenta`,
    data: { description: registerDescription() },
  },
] satisfies Routes;
