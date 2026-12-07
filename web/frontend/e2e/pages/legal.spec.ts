/// <reference lib="dom" />
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';

test.describe('legal pages @w4d', () => {
  test.use({ viewport: { width: 1440, height: 900 } });

  test('shows the rules with their path, date and index', async ({ page }) => {
    const problems = consoleProblems(page);

    await page.goto('/legal/reglas', { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Reglas del servidor');
    await expect(page.getByRole('main')).toContainText(
      'Última actualización: 30 de noviembre de 2026',
    );
    await expect(page.getByRole('main').getByRole('link', { name: 'Inicio' })).toBeVisible();
    const rules = page.locator('mu-rich-text ol').first().getByRole('listitem');
    await expect(rules).toHaveCount(8);
    await expect(rules.nth(5)).toHaveText('Los GM nunca te piden la contraseña.');
    const index = page.getByRole('navigation', { name: 'En esta página' });
    await index.getByRole('link', { name: 'Sanciones' }).click();
    await expect(page).toHaveURL(/\/legal\/reglas#sanciones$/);
    // Under the sticky header, not behind it.
    const header = await page.locator('mu-header').boundingBox();
    const heading = page.getByRole('heading', { name: 'Sanciones' });
    await expect(heading).toBeInViewport();
    await expect
      .poll(async () => (await heading.boundingBox())?.y)
      .toBeGreaterThanOrEqual(header?.height ?? Number.NaN);
    expect(problems).toEqual([]);
  });

  for (const [slug, title] of [
    ['terminos', 'Términos y condiciones'],
    ['privacidad', 'Privacidad'],
  ] as const) {
    test(`marks ${slug} as a draft`, async ({ page }) => {
      await page.goto(`/legal/${slug}`, { waitUntil: 'networkidle' });

      await expect(page.getByRole('heading', { level: 1 })).toHaveText(title);
      await expect(page.getByRole('main')).toContainText(
        'Borrador a revisar: este texto todavía no fue aprobado.',
      );
    });
  }

  test('answers 404 for a document that does not exist', async ({ page, request }) => {
    expect((await request.get('/legal/otra')).status()).toBe(404);

    await page.goto('/legal/otra', { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { level: 1 })).toHaveText(
      'Esta página se perdió en la niebla',
    );
  });

  test('keeps its title and offers to retry when it fails', async ({ page, scenario }) => {
    await scenario('errors');

    await page.goto('/legal/reglas', { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Reglas');
    await expect(page.getByRole('button', { name: 'Reintentar' })).toBeVisible();
  });

  test.describe('on a phone', () => {
    test.use({ viewport: { width: 390, height: 844 } });

    test('folds the index above the text, without sideways scroll', async ({ page }) => {
      const problems = consoleProblems(page);

      await page.goto('/legal/privacidad', { waitUntil: 'networkidle' });
      const index = page.getByRole('navigation', { name: 'En esta página' });
      await expect(index).toBeHidden();
      await page.locator('summary', { hasText: 'En esta página' }).click();

      await expect(index.getByRole('link', { name: 'Qué guardamos' })).toBeVisible();
      expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBe(390);
      expect(problems).toEqual([]);
    });
  });
});
