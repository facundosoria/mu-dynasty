import type { Routes } from '@angular/router';
import { NewsArticlePage } from './news-article.page';
import { NewsListPage } from './news-list.page';

export default [
  {
    path: '',
    component: NewsListPage,
    title: $localize`Noticias`,
    data: {
      description: $localize`Novedades, eventos, mantenimientos y parches de MU Dynasty · Reforge.`,
    },
  },
  {
    path: ':slug',
    component: NewsArticlePage,
    title: $localize`Noticia`,
    data: { description: $localize`Una novedad de MU Dynasty.` },
  },
] satisfies Routes;
