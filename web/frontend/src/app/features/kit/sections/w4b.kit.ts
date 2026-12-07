import { Component } from '@angular/core';
import type { NewsSummary } from '@data-access/models';
import { NewsCard, NewsCardSkeleton } from '@widgets/news';

const SAMPLE: NewsSummary = {
  slug: 'anunciamos-la-gran-apertura',
  title: 'Anunciamos la gran apertura',
  category: 'novedades',
  publishedAt: '2026-12-01T15:00:00Z',
  excerpt: 'MU Dynasty · Reforge abre sus puertas en enero. Te contamos qué vas a encontrar.',
  cover: {
    src: '/img/news/gran-apertura.avif',
    alt: 'La elfa de MU Dynasty frente a la tormenta',
    width: 1280,
    height: 720,
  },
  featured: true,
};

const WITHOUT_COVER: NewsSummary = {
  ...SAMPLE,
  slug: 'mantenimiento-programado-de-ejemplo',
  title: 'Mantenimiento programado (ejemplo)',
  category: 'mantenimiento',
  cover: null,
};

/** The news cards of W4b: their three variants, without cover and while they load. */
@Component({
  selector: 'mu-w4b-kit',
  imports: [NewsCard, NewsCardSkeleton],
  host: { class: 'mu-stack' },
  template: `<h3 i18n>Tarjeta destacada</h3>
    <mu-news-card [article]="sample" variant="featured" />
    <h3 i18n>Destacada en un contenedor de 400 px</h3>
    <div class="narrow">
      <mu-news-card [article]="sample" variant="featured" />
    </div>
    <h3 i18n>Tarjetas, con y sin portada</h3>
    <div class="mu-grid-auto">
      <mu-news-card [article]="sample" />
      <mu-news-card [article]="withoutCover" />
    </div>
    <h3 i18n>Tarjeta compacta</h3>
    <div class="narrow">
      <mu-news-card [article]="withoutCover" variant="compact" />
    </div>
    <h3 i18n>Cargando</h3>
    <mu-news-card-skeleton variant="featured" count="1" />
    <mu-news-card-skeleton count="2" />`,
  styles: `
    .narrow {
      inline-size: min(25rem, 100%);
    }
  `,
})
export class W4bKit {
  protected readonly sample = SAMPLE;
  protected readonly withoutCover = WITHOUT_COVER;
}
