import type { NewsCategory } from '@data-access/models';
import type { BadgeTone } from '@shared/ui';

/** The name each category shows. The only source of it. */
export const NEWS_CATEGORY_LABELS: Readonly<Record<NewsCategory, string>> = {
  novedades: $localize`Novedades`,
  eventos: $localize`Eventos`,
  mantenimiento: $localize`Mantenimiento`,
  parches: $localize`Parches`,
};

export const NEWS_CATEGORY_TONES: Readonly<Record<NewsCategory, BadgeTone>> = {
  novedades: 'amethyst',
  eventos: 'rose',
  mantenimiento: 'warning',
  parches: 'neutral',
};
