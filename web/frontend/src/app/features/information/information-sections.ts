/**
 * The sections of the page, in order: the only source of the index and of the anchors.
 * `prose` marks those that show HTML from the API: hydrating rewrites it, so they do not wait
 * until they are seen, which would take the focus from a link just reached.
 */
export const INFORMATION_SECTIONS = [
  { id: 'rates', title: $localize`Rates`, prose: false },
  { id: 'version', title: $localize`Versión y clases`, prose: false },
  { id: 'sistema', title: $localize`Lo propio del servidor`, prose: true },
  { id: 'eventos', title: $localize`Eventos`, prose: false },
  { id: 'comandos', title: $localize`Comandos`, prose: false },
  { id: 'reglas', title: $localize`Reglas`, prose: true },
  { id: 'faq', title: $localize`Preguntas frecuentes`, prose: true },
] as const;
