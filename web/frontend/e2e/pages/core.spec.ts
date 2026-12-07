import { SCENARIO_NAMES, type ScenarioName } from '../../mocks/scenario';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { APP_URL } from '../fixtures/servers';

const ROUTES = [
  ['/', 'MU Dynasty · Reforge'],
  ['/informacion', 'Información del servidor'],
  ['/noticias', 'Noticias'],
  ['/noticias/anunciamos-la-gran-apertura', 'Anunciamos la gran apertura'],
  ['/ranking', 'Ranking'],
  ['/descargas', 'Descargas'],
  ['/registro', 'Pre-registro'],
  ['/acceder', 'Acceder'],
  ['/legal/terminos', 'Términos'],
  ['/legal/privacidad', 'Privacidad'],
  ['/legal/reglas', 'Reglas'],
  ['/wiki', 'Wiki de items'],
  ['/wiki/items/dragon-armor-8-1', 'Dragon Armor'],
  ['/wiki/sets', 'Comparador de sets'],
  ['/wiki/sets/dragon-1', 'Set Dragon'],
  ['/wiki/ancient', 'Ancient sets'],
  ['/wiki/refinamiento', 'Curva de refinamiento'],
] as const;

/** What the home page says in a scenario, in the server HTML and in the browser. */
const HOME: readonly (readonly [ScenarioName, readonly string[]])[] = [
  ['pre-launch', ['Gran apertura', 'a confirmar', 'Pre-registrarme']],
  ['live', ['Crear cuenta', 'En línea · 184 jugadores']],
  ['live-offline', ['Crear cuenta', 'Fuera de línea']],
  ['errors', ['Fecha a confirmar', 'Pre-registrarme']],
  ['network-down', ['Fecha a confirmar', 'Pre-registrarme']],
];

test.describe('home page @w1n', () => {
  for (const [name, texts] of HOME) {
    test(`is rendered on the server in the ${name} scenario`, async ({ request }) => {
      const response = await request.get('/', { headers: { cookie: `mu_scenario=${name}` } });
      const html = await response.text();

      expect(response.status()).toBe(200);
      for (const text of texts) expect(html).toContain(text);
    });

    test(`keeps showing the ${name} scenario after hydration`, async ({ page, scenario }) => {
      await scenario(name);

      await page.goto('/', { waitUntil: 'networkidle' });

      for (const text of texts) await expect(page.getByRole('main')).toContainText(text);
    });
  }

  for (const name of SCENARIO_NAMES) {
    test(`has a clean console in the ${name} scenario`, async ({ page, scenario }) => {
      const problems = consoleProblems(page);
      await scenario(name);

      await page.goto('/', { waitUntil: 'networkidle' });
      await expect(
        page.getByRole('heading', { level: 1, name: 'MU Dynasty · Reforge' }),
      ).toBeVisible();

      expect(problems).toEqual([]);
    });
  }

  test('goes live by itself when the countdown ends', async ({ page, scenario }) => {
    test.setTimeout(60_000);
    await scenario('launch-imminent');
    await page.goto('/');
    const main = page.getByRole('main');
    await expect(main.getByRole('link', { name: 'Pre-registrarme' })).toBeVisible();
    let navigations = 0;
    page.on('load', () => navigations++);

    await expect(main.getByRole('link', { name: 'Crear cuenta' })).toBeVisible({
      timeout: 40_000,
    });

    expect(navigations).toBe(0);
  });

  test('keeps the nodes the server rendered when it hydrates', async ({ page }) => {
    // Written as text: the end to end sources are type checked without the DOM.
    await page.addInitScript(`
      window.removed = [];
      new MutationObserver((records) => {
        for (const record of records) {
          for (const node of record.removedNodes) {
            if (node.nodeType === 1) window.removed.push(node.tagName);
          }
        }
      }).observe(document, { childList: true, subtree: true });
    `);

    await page.goto('/', { waitUntil: 'networkidle' });

    expect(await page.evaluate('window.removed')).toEqual([]);
  });

  test('asks again only for the live data when it hydrates', async ({ page }) => {
    const requested: string[] = [];
    page.on('request', (request) => requested.push(new URL(request.url()).pathname));

    await page.goto('/', { waitUntil: 'networkidle' });

    expect(requested.filter((path) => path.startsWith('/api/')).sort()).toEqual([
      '/api/launch',
      '/api/server/status',
    ]);
  });

  test('serves its fonts itself and asks nothing from other domains', async ({ page }) => {
    const requested: URL[] = [];
    page.on('request', (request) => requested.push(new URL(request.url())));

    await page.goto('/', { waitUntil: 'networkidle' });
    // Written as text: the end to end sources are type checked without the DOM.
    await page.evaluate('document.fonts.ready.then(() => true)');

    const own = new URL(APP_URL).host;
    const external = requested.filter((url) => url.protocol.startsWith('http') && url.host !== own);
    const fonts = requested.filter((url) => url.pathname.endsWith('.woff2'));
    expect(external).toEqual([]);
    expect(fonts.length).toBeGreaterThan(0);
    for (const font of fonts) expect(font.pathname).toMatch(/^\/fonts\//);
    expect(await page.evaluate(`document.fonts.check('700 16px "Cormorant Unicase"')`)).toBe(true);
  });

  test('changes with the scenario chosen in the panel', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' });
    const panel = page.getByRole('button', { name: 'Escenarios' });

    await panel.focus();
    await page.keyboard.press('Enter');
    await page.getByRole('button', { name: /^live Servidor en línea/ }).focus();
    // What the reloaded page asks for itself, well within the time the first answer may be
    // stored: the server render alone shows the new scenario only until that answer arrives.
    const asked = page.waitForResponse('**/api/server/status');
    await page.keyboard.press('Enter');

    expect(await (await asked).json()).toMatchObject({ state: 'online', playersOnline: 184 });
    await expect(page.getByRole('main')).toContainText('184 jugadores');
  });

  test('moves the focus to the content with the skip link', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' });

    // The first focusable element of the page. It is focused by code because the engines
    // disagree on which keys reach a link: Safari skips them with a plain Tab.
    const first = "document.querySelector('a[href], button, input, select, textarea')";
    expect(await page.evaluate(`${first}.textContent.trim()`)).toBe('Saltar al contenido');
    await page.getByRole('link', { name: 'Saltar al contenido' }).focus();
    await page.keyboard.press('Enter');

    await expect(page.getByRole('main')).toBeFocused();
  });
});

test.describe('node server @w1n', () => {
  test('passes the API through in a mock build', async ({ request }) => {
    const response = await request.get('/api/launch', {
      headers: { cookie: 'mu_scenario=live' },
    });

    expect(await response.json()).toMatchObject({ phase: 'live' });
  });

  test('stays up when the browser leaves before the API answers', async ({ request }) => {
    const slow = { headers: { cookie: 'mu_scenario=slow' }, timeout: 500 };
    await expect(request.get('/api/launch', slow)).rejects.toThrow();

    // The slow answer arrives after this one was asked for.
    await expect(request.get('/api/site', { ...slow, timeout: 10_000 })).resolves.toBeTruthy();
    expect(await (await request.get('/healthz')).text()).toBe('ok');
  });

  test('caches hashed files for ever and revalidates the rest', async ({ request }) => {
    const html = await (await request.get('/')).text();
    const script = /main-[\w-]{8}\.js/.exec(html)?.[0] ?? '';
    const chunk = /chunk-[\w-]{8}\.js/.exec(html)?.[0] ?? '';
    const policy = async (path: string): Promise<string | undefined> =>
      (await request.get(path)).headers()['cache-control'];

    for (const file of [script, chunk]) {
      expect(await policy(`/${file}`)).toBe('public, max-age=31536000, immutable');
    }
    expect(await policy('/fonts/josefin-sans-latin-400-normal.woff2')).toBe('no-cache');
  });
});

test.describe('routes @w1n', () => {
  for (const [path, title] of ROUTES) {
    test(`answers ${path} with its title`, async ({ request }) => {
      const response = await request.get(path);
      const suffix = path === '/' ? '' : ' · MU Dynasty';

      expect(response.status()).toBe(200);
      expect(await response.text()).toContain(`<title>${title}${suffix}</title>`);
    });
  }

  test('answers 404 for an address that does not exist', async ({ request }) => {
    const response = await request.get('/no-existe');
    const html = await response.text();

    expect(response.status()).toBe(404);
    expect(html).toContain('Página no encontrada');
    expect(html).toContain('noindex');
  });

  test('navigates in the browser without errors', async ({ page }) => {
    const problems = consoleProblems(page);
    await page.goto('/no-existe', { waitUntil: 'networkidle' });

    await page.getByRole('main').getByRole('link', { name: 'Inicio' }).click();

    await expect(
      page.getByRole('heading', { level: 1, name: 'MU Dynasty · Reforge' }),
    ).toBeVisible();
    await expect(page.locator('meta[name="robots"]')).toHaveCount(0);
    expect(problems).toEqual([]);
  });
});
