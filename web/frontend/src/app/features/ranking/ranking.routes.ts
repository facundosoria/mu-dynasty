import type { Routes } from '@angular/router';
import { RankingPage } from './ranking.page';

export default [
  {
    path: '',
    component: RankingPage,
    title: $localize`Ranking`,
    data: {
      description: $localize`Los mejores personajes y guilds de MU Dynasty · Reforge, por nivel y nivel master.`,
    },
  },
] satisfies Routes;
