import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { PHONE, overflowsSideways } from '../fixtures/shell';

const ROBOTS = 'meta[name="robots"]';

test.describe('sign in @w4e', () => {
  test('says it is coming soon, with nothing to fill in', async ({ page }) => {
    const problems = consoleProblems(page);

    await page.goto('/acceder', { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Acceder');
    await expect(page.getByRole('main')).toContainText('Muy pronto');
    await expect(page.getByRole('main').locator('input, form, textarea, select')).toHaveCount(0);
    expect(problems).toEqual([]);
  });

  test('asks not to be indexed, from the server and only on this page', async ({
    page,
    request,
  }) => {
    const html = await (await request.get('/acceder')).text();
    expect(html).toMatch(/<meta name="robots" content="noindex">/);

    await page.goto('/acceder', { waitUntil: 'networkidle' });
    await expect(page.locator(ROBOTS)).toHaveAttribute('content', 'noindex');
    await page.getByRole('main').getByRole('link', { name: 'Descargar cliente' }).click();

    await expect(page).toHaveURL(/\/descargas$/);
    await expect(page.locator(ROBOTS)).toHaveCount(0);
  });

  test('leads to create an account', async ({ page }) => {
    await page.setViewportSize(PHONE);
    await page.goto('/acceder', { waitUntil: 'networkidle' });
    expect(await overflowsSideways(page)).toBe(false);

    await page.getByRole('main').getByRole('link', { name: 'Crear cuenta' }).click();

    await expect(page).toHaveURL(/\/registro$/);
  });
});
