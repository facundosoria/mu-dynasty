import type { Routes } from '@angular/router';
import { SITE_TITLE } from '@core';
import { HomePage } from './home.page';
import { HOME_DESCRIPTION, HOME_IMAGE } from './home.seo';

export default [
  {
    path: '',
    component: HomePage,
    title: SITE_TITLE,
    data: { description: HOME_DESCRIPTION, image: HOME_IMAGE },
  },
] satisfies Routes;
