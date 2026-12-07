import type { Locator, Page } from '@playwright/test';

/** Opens the design kit and waits for the controls; returns their section. */
export async function openControls(page: Page): Promise<Locator> {
  await page.goto('/_kit', { waitUntil: 'networkidle' });
  // By id, here and for the form: after a search for a landmark by its name, Playwright's
  // Firefox crashes the page at a later heavy script, the axe scan among them.
  const section = page.locator('#controls');
  await section.getByRole('heading', { name: 'Formulario de ejemplo' }).waitFor();
  return section;
}

/** The toast of the outlet of the shell, apart from the still ones of the specimens. */
export function liveToast(page: Page): Locator {
  return page.locator('mu-shell > .mu-toast-slot > mu-toast-outlet .toast');
}

/** The «back to top» of the shell, apart from the still ones of the specimens. */
export function backToTop(page: Page): Locator {
  return page.locator('mu-shell > mu-back-to-top').getByRole('button', { name: 'Volver arriba' });
}

export function exampleForm(page: Page): Locator {
  return page.locator('#controls form[aria-labelledby="controles-formulario"]');
}
