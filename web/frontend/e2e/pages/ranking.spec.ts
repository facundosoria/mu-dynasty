/// <reference lib="dom" />
import type { Page } from '@playwright/test';
import type { ScenarioName } from '../../mocks/scenario';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP } from '../fixtures/shell';

// The tables are what a wide screen draws, also in the projects of the phones; the tests of the
// cards narrow it themselves.
test.use({ viewport: DESKTOP });

const LIVE = { headers: { cookie: 'mu_scenario=live' } };

const main = (page: Page) => page.getByRole('main');
const table = (page: Page, name = 'Ranking de personajes') =>
  page.getByRole('table', { name, exact: true });
const bodyRows = (page: Page, name?: string) => table(page, name).locator('tbody tr');
const podium = (page: Page) => page.getByRole('list', { name: 'Podio' });
const tab = (page: Page, name: string) => page.getByRole('tab', { name, exact: true });
const chip = (page: Page, group: string, name: string) =>
  page.getByRole('group', { name: group }).getByRole('button', { name, exact: true });
const onlineToggle = (page: Page) => page.getByRole('button', { name: 'Solo en línea' });
const search = (page: Page) => page.getByRole('searchbox', { name: 'Buscar personaje' });
const pageButton = (page: Page, number: number) =>
  page.getByRole('button', { name: `Página ${String(number)}`, exact: true });

/** The ranking requests of the browser, as paths with their parameters. */
function rankingRequests(page: Page): string[] {
  const requested: string[] = [];
  page.on('request', (request) => {
    const url = new URL(request.url());
    if (url.pathname.startsWith('/api/ranking/')) requested.push(url.pathname + url.search);
  });
  return requested;
}

async function searchFor(page: Page, name: string): Promise<void> {
  await search(page).fill(name);
  await page.getByRole('button', { name: 'Ir al puesto' }).click();
}

test.describe('ranking in a live server @w4c', () => {
  test.beforeEach(async ({ scenario }) => {
    await scenario('live');
  });

  test('shows the podium, the table from the fourth place and five pages', async ({ page }) => {
    const problems = consoleProblems(page);

    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { level: 1, name: 'Ranking' })).toBeVisible();
    await expect(main(page)).toContainText('Sin resets: el orden es por nivel + nivel master.');
    await expect(podium(page).getByRole('listitem')).toHaveCount(3);
    await expect(podium(page).getByRole('heading', { name: 'Aldara' })).toBeVisible();
    await expect(bodyRows(page)).toHaveCount(47);
    await expect(bodyRows(page).first().locator('td').first()).toHaveText('4');
    await expect(pageButton(page, 5)).toBeVisible();
    await expect(pageButton(page, 6)).toHaveCount(0);
    await expect(main(page)).toContainText('Actualizado hace 3 min');
    expect(problems).toEqual([]);
  });

  test('renders the ranking on the server, with its title and description', async ({ request }) => {
    const response = await request.get('/ranking', LIVE);
    const html = await response.text();

    expect(response.status()).toBe(200);
    expect(html).toContain('<title>Ranking · MU Dynasty</title>');
    expect(html).toContain(
      'content="Los mejores personajes y guilds de MU Dynasty · Reforge, por nivel y nivel master."',
    );
    expect(html).toContain('Aldara');
    expect(html).toContain('Ranking de personajes');
  });

  test('opens the tab and the page of the address, also on the server', async ({
    page,
    request,
  }) => {
    const characters = await (await request.get('/ranking?pagina=2', LIVE)).text();
    expect(characters).toContain('Korven');
    // The sixty guilds of the sample leave ten for the second page.
    const guilds = await (await request.get('/ranking?vista=guilds&pagina=2', LIVE)).text();
    expect(guilds).toContain('El puntaje es la suma de nivel + nivel master de los miembros.');
    expect(guilds).toContain('Ranking de guilds');
    expect(guilds).toContain('aria-label="Página 2" aria-current="page"');
    expect(guilds).not.toContain('Ranking de personajes');

    const problems = consoleProblems(page);
    const requested = rankingRequests(page);
    await page.goto('/ranking?vista=guilds&pagina=2', { waitUntil: 'networkidle' });

    await expect(tab(page, 'Guilds')).toHaveAttribute('aria-selected', 'true');
    await expect(bodyRows(page, 'Ranking de guilds')).toHaveCount(10);
    await expect(bodyRows(page, 'Ranking de guilds').first().locator('td').first()).toHaveText(
      '51',
    );
    await expect(pageButton(page, 2)).toHaveAttribute('aria-current', 'page');
    // It came with the server render.
    expect(requested).toEqual([]);
    expect(problems).toEqual([]);
  });

  test('offers the first page to an address past the last one', async ({ page }) => {
    await page.goto('/ranking?vista=guilds&pagina=9', { waitUntil: 'networkidle' });

    await expect(main(page)).toContainText('Esta página no tiene puestos.');
    await page.getByRole('button', { name: 'Ir a la primera página' }).click();

    await expect(bodyRows(page, 'Ranking de guilds')).toHaveCount(50);
    await expect(page).toHaveURL(/\/ranking\?vista=guilds$/);
  });

  test('turns pages keeping the table, and keeps the page in the address', async ({ page }) => {
    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await pageButton(page, 2).click();

    await expect(page).toHaveURL(/\?pagina=2$/);
    await expect(bodyRows(page)).toHaveCount(50);
    await expect(bodyRows(page).first().locator('td').first()).toHaveText('51');
    await expect(podium(page)).toHaveCount(0);
  });

  test('filters by class, from the first page, changing podium and table', async ({ page }) => {
    await page.goto('/ranking?pagina=2', { waitUntil: 'networkidle' });

    await chip(page, 'Filtrar por clase', 'Fairy Elf').click();

    await expect(page).toHaveURL(/\/ranking\?clase=elf$/);
    await expect(podium(page).getByRole('listitem')).toHaveCount(3);
    await expect(podium(page).locator('mu-class-icon')).toHaveCount(3);
    for (const icon of await podium(page).locator('mu-class-icon').all()) {
      await expect(icon).toHaveAttribute('data-family', 'elf');
    }
    await expect(bodyRows(page).first().locator('td').first()).toHaveText('4');
    await expect(chip(page, 'Filtrar por clase', 'Fairy Elf')).toHaveAttribute(
      'aria-pressed',
      'true',
    );
  });

  test('shows only who is online, without podium', async ({ page }) => {
    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await onlineToggle(page).click();

    await expect(page).toHaveURL(/\?online=true$/);
    await expect(bodyRows(page)).toHaveCount(36);
    await expect(podium(page)).toHaveCount(0);
  });

  test('takes a searched character to its page, row and announcement', async ({ page }) => {
    const problems = consoleProblems(page);
    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await searchFor(page, 'korven');

    await expect(page).toHaveURL(/\?pagina=2$/);
    const row = bodyRows(page).filter({ hasText: 'Korven' });
    await expect(row).toHaveAttribute('aria-current', 'true');
    await expect(row).toBeInViewport();
    await expect(
      main(page).getByRole('status').getByText('Korven está en el puesto 57'),
    ).toHaveCount(1);
    // Three seconds later the row is one more.
    await expect(row).not.toHaveAttribute('aria-current', 'true', { timeout: 6000 });
    expect(page.url()).not.toContain('korven');
    expect(problems).toEqual([]);
  });

  test('says that a name is not in the ranking, and stays', async ({ page }) => {
    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await search(page).fill('Nadie');
    await search(page).press('Enter');

    await expect(main(page)).toContainText('No encontramos a ese personaje en el ranking');
    await expect(page).toHaveURL(/\/ranking$/);
    await expect(bodyRows(page)).toHaveCount(47);
  });

  test('asks once for each tab that is opened, and for no other', async ({ page }) => {
    const requested = rankingRequests(page);
    await page.goto('/ranking', { waitUntil: 'networkidle' });
    // The first one came with the server render.
    expect(requested).toEqual([]);

    await tab(page, 'Guilds').click();
    await expect(bodyRows(page, 'Ranking de guilds')).toHaveCount(50);
    await page.waitForLoadState('networkidle');
    expect(requested).toEqual(['/api/ranking/guilds?page=1&size=50']);

    requested.length = 0;
    await tab(page, 'PK / Héroes').click();
    await expect(bodyRows(page, 'Ranking de asesinos')).toHaveCount(40);
    await page.waitForLoadState('networkidle');
    expect(requested).toEqual(['/api/ranking/pk?kind=killers&page=1&size=50']);
  });

  test('asks once when a tab is opened from a later page', async ({ page }) => {
    await page.goto('/ranking?pagina=3', { waitUntil: 'networkidle' });
    const requested = rankingRequests(page);

    await tab(page, 'Guilds').click();

    await expect(bodyRows(page, 'Ranking de guilds')).toHaveCount(50);
    await page.waitForLoadState('networkidle');
    expect(requested).toEqual(['/api/ranking/guilds?page=1&size=50']);
    await expect(page).toHaveURL(/\/ranking\?vista=guilds$/);
  });

  test('shows the guilds, and the killers and the heroes', async ({ page }) => {
    await page.goto('/ranking?vista=guilds', { waitUntil: 'networkidle' });
    // The guild of the first character of the ranking, who is its master.
    await expect(bodyRows(page, 'Ranking de guilds').filter({ hasText: 'Umbra' })).toContainText(
      'Aldara',
    );
    await expect(table(page, 'Ranking de guilds').locator('mu-guild-logo svg')).toHaveCount(50);

    await tab(page, 'PK / Héroes').click();
    await expect(bodyRows(page, 'Ranking de asesinos').first()).toContainText('Morgath');
    await expect(bodyRows(page, 'Ranking de asesinos').first()).toContainText('Asesino buscado');

    await chip(page, 'Lista de PK', 'Héroes').click();
    await expect(page).toHaveURL(/vista=pk&tipo=heroes$/);
    await expect(bodyRows(page, 'Ranking de héroes')).toHaveCount(25);
    await expect(bodyRows(page, 'Ranking de héroes').first()).toContainText('Héroe');
    await expect(table(page, 'Ranking de héroes')).not.toContainText('Muertes');
  });

  test('moves between the tabs with the arrows', async ({ page }) => {
    await page.goto('/ranking', { waitUntil: 'networkidle' });
    await tab(page, 'Personajes').focus();

    await page.keyboard.press('ArrowRight');
    await expect(tab(page, 'Guilds')).toBeFocused();
    await expect(bodyRows(page, 'Ranking de guilds')).toHaveCount(50);
    await page.keyboard.press('ArrowRight');
    await expect(tab(page, 'PK / Héroes')).toHaveAttribute('aria-selected', 'true');
    await page.keyboard.press('ArrowRight');
    await expect(tab(page, 'Personajes')).toBeFocused();
  });

  test('turns into cards where it is narrow, without sideways scroll', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await expect(table(page)).toBeHidden();
    const cards = page.getByRole('list', { name: 'Ranking de personajes' }).locator('> li');
    await expect(cards).toHaveCount(47);
    const first = cards.first();
    await expect(first.locator('.rank')).toHaveText('4');
    await expect(first.locator('.name')).toBeVisible();
    await expect(first.locator('mu-class-badge')).toBeVisible();
    await expect(first.getByText('Nivel', { exact: true })).toBeVisible();
    await expect(first.getByText('Master', { exact: true })).toBeHidden();
    await first.getByText('Más datos').click();
    await expect(first.getByText('Master', { exact: true })).toBeVisible();

    for (const address of ['/ranking', '/ranking?vista=guilds', '/ranking?vista=pk']) {
      await page.goto(address, { waitUntil: 'networkidle' });
      await expect(main(page).getByRole('table')).toHaveCount(0);
      const overflow = await page.evaluate(
        () => document.documentElement.scrollWidth - document.documentElement.clientWidth,
      );
      expect(overflow, address).toBe(0);
    }
  });

  test('points at the card of a searched character where it is narrow', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 844 });
    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await searchFor(page, 'Korven');

    const card = page
      .getByRole('list', { name: 'Ranking de personajes' })
      .locator('> li')
      .filter({ hasText: 'Korven' });
    await expect(card).toHaveAttribute('aria-current', 'true');
    await expect(card).toBeInViewport();
  });
});

test.describe('ranking in other situations @w4c', () => {
  test('hides who is online when the server is down', async ({ page, scenario }) => {
    await scenario('live-offline');
    const problems = consoleProblems(page);

    await page.goto('/ranking?online=true', { waitUntil: 'networkidle' });

    await expect(table(page).getByRole('columnheader', { name: 'Guild' })).toBeVisible();
    await expect(table(page).getByRole('columnheader', { name: 'Estado' })).toHaveCount(0);
    await expect(onlineToggle(page)).toHaveCount(0);
    await expect(podium(page).getByRole('listitem')).toHaveCount(3);
    expect(problems).toEqual([]);
  });

  const BEFORE: readonly (readonly [ScenarioName, RegExp])[] = [
    ['pre-launch', /Fecha a confirmar/],
    ['pre-launch-confirmed', /Apertura: \d{1,2} de \p{L}+ de \d{4}/u],
  ];

  for (const [name, date] of BEFORE) {
    test(`says that it starts with the opening in ${name}`, async ({ page, scenario }) => {
      await scenario(name);
      const problems = consoleProblems(page);

      await page.goto('/ranking', { waitUntil: 'networkidle' });

      await expect(main(page)).toContainText('El ranking arranca con la apertura');
      await expect(main(page)).toContainText(date);
      // The countdown to the opening, which keeps running.
      const countdown = main(page).getByRole('timer', { name: 'Falta para la apertura' });
      await expect(countdown).toBeVisible();
      expect((await countdown.boundingBox())?.width).toBeGreaterThan(300);
      const first = await countdown.innerText();
      await expect.poll(() => countdown.innerText()).not.toBe(first);
      await expect(page.getByRole('tab')).toHaveCount(3);
      await expect(search(page)).toHaveCount(0);
      await expect(main(page).getByRole('group')).toHaveCount(0);
      await expect(onlineToggle(page)).toHaveCount(0);

      await tab(page, 'Guilds').click();
      await expect(main(page)).toContainText('El ranking arranca con la apertura');
      await expect(countdown).toBeVisible();
      expect(problems).toEqual([]);
    });
  }

  test('says that there is nobody yet in an open server', async ({ page, scenario }) => {
    await scenario('empty');

    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await expect(main(page)).toContainText('Todavía no hay personajes en el ranking');
  });

  test('shows the error with a way to retry', async ({ page, scenario }) => {
    await scenario('errors');
    const problems = consoleProblems(page);

    await page.goto('/ranking', { waitUntil: 'networkidle' });

    await expect(main(page).getByRole('alert')).toContainText('Algo salió mal');
    await expect(main(page).getByRole('button', { name: 'Reintentar' })).toBeVisible();
    expect(problems).toEqual([]);
  });
});
