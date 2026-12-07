import type { Page } from '@playwright/test';
import type { ScenarioName } from '../../mocks/scenario';
import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';

const SCREENS: readonly (readonly [string, ScenarioName, string, string])[] = [
  ['listing', 'pre-launch', '/noticias', 'Cómo se refina en MU Dynasty'],
  ['filtered listing', 'pre-launch', '/noticias?categoria=eventos', 'Pre-registro abierto'],
  ['empty listing', 'empty', '/noticias', 'Todavía no hay noticias'],
  ['listing in error', 'errors', '/noticias', 'Reintentar'],
  ['note', 'pre-launch', '/noticias/como-se-refina-en-mu-dynasty', 'Antes de refinar'],
  ['note with a table', 'pre-launch', '/noticias/notas-del-parche-de-ejemplo', 'Resumen'],
  ['note in error', 'errors', '/noticias/como-se-refina-en-mu-dynasty', 'Reintentar'],
  ['missing note', 'pre-launch', '/noticias/no-existe', 'Esa noticia no existe o se quitó.'],
];

async function expectOneHeading(page: Page): Promise<void> {
  await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
}

test.describe('accessibility of the news @w4b', () => {
  for (const [name, situation, path, text] of SCREENS) {
    test(name, async ({ page, scenario }) => {
      await scenario(situation);
      await page.goto(path, { waitUntil: 'networkidle' });
      await expect(page.getByRole('main')).toContainText(text);

      await expectOneHeading(page);
      await expectNoA11yViolations(page);
    });
  }

  test('note with its related notes in view', async ({ page }) => {
    await page.goto('/noticias/como-se-refina-en-mu-dynasty', { waitUntil: 'networkidle' });
    await page.getByRole('link', { name: 'Volver a noticias' }).scrollIntoViewIfNeeded();
    await expect(page.getByRole('heading', { name: 'Notas relacionadas' })).toBeVisible();

    await expectNoA11yViolations(page);
  });
});
