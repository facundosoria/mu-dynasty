import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';
import { openPalette, palette, results, searchField, searchFor, visit } from '../fixtures/search';
import { DESKTOP, PHONE } from '../fixtures/shell';

const SIZES = [
  ['wide', DESKTOP],
  ['narrow', PHONE],
] as const;

test.describe('accessibility of the search @w6', () => {
  for (const [name, size] of SIZES) {
    test.describe(`${name} screen`, () => {
      test.use({ viewport: size, contextOptions: { reducedMotion: 'reduce' } });

      test.beforeEach(async ({ page }) => {
        await visit(page);
        await openPalette(page);
        await expect(results(page)).toHaveCount(4);
      });

      test('palette before anything is typed', async ({ page }) => {
        await expectNoA11yViolations(page);
      });

      test('palette with results', async ({ page }) => {
        await searchFor(page, 'dragon');
        await page.keyboard.press('ArrowDown');

        await expectNoA11yViolations(page);
      });

      test('palette without results', async ({ page }) => {
        await searchFor(page, 'zzzzqqqq');

        await expectNoA11yViolations(page);
      });
    });
  }

  test('palette whose index did not arrive', async ({ page }) => {
    await page.route('**/search/**', (route) => route.abort());
    await visit(page);
    await openPalette(page);
    await searchField(page).fill('dragon');
    await expect(palette(page).getByRole('button', { name: 'Reintentar' })).toBeVisible();

    await expectNoA11yViolations(page);
  });

  test('page that does not exist, with its search field', async ({ page }) => {
    await visit(page, '/no-existe');
    await expect(page.getByRole('searchbox')).toBeVisible();

    await expectNoA11yViolations(page);
  });
});
