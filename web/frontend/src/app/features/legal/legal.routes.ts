import type { Route, Routes } from '@angular/router';
import type { ContentPageSlug } from '@data-access/models';
import { LegalPage } from './legal.page';

/** A slug that is not listed here falls through to the not found page of the application. */
function document(slug: ContentPageSlug, title: string, description: string): Route {
  return { path: slug, component: LegalPage, title, data: { slug, heading: title, description } };
}

export default [
  { path: '', pathMatch: 'full', redirectTo: 'terminos' },
  document('terminos', $localize`Términos`, $localize`Términos y condiciones del servicio.`),
  document('privacidad', $localize`Privacidad`, $localize`Qué datos guardamos y para qué.`),
  document('reglas', $localize`Reglas`, $localize`Las reglas de convivencia del servidor.`),
] satisfies Routes;
