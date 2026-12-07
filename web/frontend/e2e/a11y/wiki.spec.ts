import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';
import { WIKI_SCREENS, openWikiScreen } from '../fixtures/wiki';

test.describe('accessibility of the wiki @w5b', () => {
  for (const { name, path } of WIKI_SCREENS) {
    for (const width of [390, 1440]) {
      test(`${name} at ${String(width)} px`, async ({ page }) => {
        await page.setViewportSize({ width, height: 900 });
        await openWikiScreen(page, path);

        await expectNoA11yViolations(page);
      });
    }
  }

  test('filters in their drawer', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await openWikiScreen(page, '/wiki');
    await page.getByRole('button', { name: 'Filtros (0)' }).click();
    await expect(page.getByRole('dialog', { name: 'Filtros' })).toBeVisible();

    await expectNoA11yViolations(page);
  });

  for (const [name, path] of [
    ['a catalog without results', '/wiki?q=zzzz'],
    ['an item that does not exist', '/wiki/items/nada-99-99'],
    ['an orb', '/wiki/items/12-7'],
  ] as const) {
    test(name, async ({ page }) => {
      await openWikiScreen(page, path);

      await expectNoA11yViolations(page);
    });
  }

  test('a card whose data cannot be loaded', async ({ page }) => {
    await page.route('**/wiki/wiki-data.json', (route) => route.abort());
    await page.goto('/wiki/ancient');
    await expect(page.getByRole('button', { name: 'Reintentar' })).toBeVisible();

    await expectNoA11yViolations(page);
  });
});
