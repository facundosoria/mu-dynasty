import type { ScenarioName } from '../../mocks/scenario';
import { expectNoA11yViolations } from '../fixtures/axe';
import { expect, test } from '../fixtures/scenario';

/** Each screen with the text that tells that it is ready. */
const SCREENS: readonly (readonly [string, ScenarioName, string, string])[] = [
  ['characters', 'live', '/ranking', 'Aldara'],
  ['guilds', 'live', '/ranking?vista=guilds', 'Umbra'],
  ['second page of guilds', 'live', '/ranking?vista=guilds&pagina=2', 'Actualizado'],
  ['killers', 'live', '/ranking?vista=pk', 'Asesino buscado'],
  ['heroes', 'live', '/ranking?vista=pk&tipo=heroes', 'Héroe menor'],
  ['empty before the opening', 'pre-launch', '/ranking', 'El ranking arranca con la apertura'],
  ['error', 'errors', '/ranking', 'Algo salió mal'],
];

test.describe('ranking accessibility @w4c', () => {
  for (const [screen, name, address, ready] of SCREENS) {
    for (const width of [390, 1440]) {
      test(`${screen} has no violations at ${String(width)} px`, async ({ page, scenario }) => {
        await scenario(name);
        await page.setViewportSize({ width, height: 900 });
        await page.goto(address, { waitUntil: 'networkidle' });
        await expect(
          page.getByRole('main').getByText(ready).filter({ visible: true }).first(),
        ).toBeVisible();

        await expect(page.getByRole('heading', { level: 1 })).toHaveCount(1);
        await expectNoA11yViolations(page);
      });
    }
  }
});
