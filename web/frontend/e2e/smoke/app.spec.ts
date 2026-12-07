import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { MOCK_URL } from '../fixtures/servers';

const TITLE = 'MU Dynasty · Reforge';
const LAUNCH = `${MOCK_URL}/api/launch`;

test.describe('application @w1', () => {
  test('is rendered on the server', async ({ request }) => {
    const html = await (await request.get('/')).text();

    expect(html).toContain('ng-server-context="ssr"');
    expect(html).toContain(TITLE);
  });

  test('loads without errors or warnings in the console', async ({ page }) => {
    const problems = consoleProblems(page);

    await page.goto('/', { waitUntil: 'networkidle' });

    await expect(page).toHaveTitle(TITLE);
    expect(problems).toEqual([]);
  });

  test('gets another launch answer when the scenario changes', async ({ page, scenario }) => {
    const phase = async (): Promise<unknown> => (await page.request.get(LAUNCH)).json();

    expect(await phase()).toMatchObject({ phase: 'pre-launch' });

    await scenario('live');

    expect(await phase()).toMatchObject({ phase: 'live' });
  });
});
