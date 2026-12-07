import type { Routes } from '@angular/router';
import { SignInPage } from './sign-in.page';

export default [
  {
    path: '',
    component: SignInPage,
    title: $localize`Acceder`,
    data: { description: $localize`Entrá a tu cuenta de MU Dynasty.` },
  },
] satisfies Routes;
