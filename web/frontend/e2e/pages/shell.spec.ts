import { consoleProblems } from '../fixtures/console';
import { fakeTurnstile } from '../fixtures/register';
import { expect, test } from '../fixtures/scenario';
import { MOCK_URL } from '../fixtures/servers';
import { DESKTOP, PHONE, overflowsSideways, watchLayoutShift } from '../fixtures/shell';
import { avoidWebKitTransitionCrash } from '../fixtures/wiki';

const DAY_MS = 86_400_000;

/** Path, title of the tab and the link that has to be marked as the current page. */
const ROUTES = [
  ['/', 'MU Dynasty · Reforge', 'Inicio'],
  ['/informacion', 'Información del servidor · MU Dynasty', 'Información'],
  ['/noticias', 'Noticias · MU Dynasty', 'Noticias'],
  ['/ranking', 'Ranking · MU Dynasty', 'Ranking'],
  ['/descargas', 'Descargas · MU Dynasty', 'Descargas'],
  ['/registro', 'Pre-registro · MU Dynasty', 'Crear cuenta'],
  ['/acceder', 'Acceder · MU Dynasty', 'Acceder'],
  ['/legal/terminos', 'Términos · MU Dynasty', 'Términos'],
  ['/legal/privacidad', 'Privacidad · MU Dynasty', 'Privacidad'],
  ['/legal/reglas', 'Reglas · MU Dynasty', 'Reglas'],
  ['/wiki', 'Wiki de items · MU Dynasty', 'Wiki'],
] as const;

const NOTICE = { name: 'Aviso del sitio' };

test.describe('frame of the site @w2c', () => {
  test.use({ viewport: DESKTOP });

  for (const [path, title, current] of ROUTES) {
    test(`frames ${path} and marks it as the current page`, async ({ page }) => {
      const problems = consoleProblems(page);
      // `/registro` brings the script of Cloudflare: a local double stands in, so the suite
      // needs no network (06-seguridad.md §8) and the network can become idle.
      await fakeTurnstile(page);

      await page.goto(path, { waitUntil: 'networkidle' });

      await expect(page).toHaveTitle(title);
      await expect(page.getByRole('banner')).toBeVisible();
      await expect(page.getByRole('main')).toBeVisible();
      await expect(page.getByRole('contentinfo')).toBeVisible();
      await expect(
        page
          .getByRole('link', { name: current, exact: true })
          .and(page.locator('[aria-current="page"]'))
          .first(),
      ).toBeVisible();
      expect(problems).toEqual([]);
    });
  }

  for (const width of [320, 390, 768, 1024, 1280, 1440, 1920]) {
    test(`never scrolls sideways at ${String(width)} px`, async ({ page, scenario }) => {
      await scenario('pre-launch-confirmed');
      await page.setViewportSize({ width, height: 800 });

      for (const path of ['/', '/ranking', '/no-existe']) {
        await page.goto(path, { waitUntil: 'networkidle' });
        expect(await overflowsSideways(page), path).toBe(false);
        // The logo is never squeezed out of the header by the menu.
        const logo = await page.getByRole('banner').getByRole('img').boundingBox();
        expect(logo?.width, path).toBeGreaterThan(50);
      }
    });
  }

  test('keeps the header on top, at the same height, while scrolling', async ({ page }) => {
    await page.goto('/_kit', { waitUntil: 'networkidle' });
    const header = page.getByRole('banner');
    const before = await header.boundingBox();

    // By script: mobile WebKit has no wheel to turn.
    await page.evaluate('window.scrollTo(0, 3000)');

    await expect.poll(async () => (await header.boundingBox())?.y).toBe(0);
    expect((await header.boundingBox())?.height).toBe(before?.height);
    await expect(page.locator('mu-header mu-logo:visible')).toHaveCount(1);
    await expect(page.locator('mu-header .brand')).toHaveCSS('view-transition-name', 'mu-logo');
  });

  test('announces the opening with the days left, closes and remembers it', async ({
    page,
    scenario,
  }) => {
    await scenario('pre-launch-confirmed');
    await page.goto('/', { waitUntil: 'networkidle' });
    const launch = (await (await page.request.get(`${MOCK_URL}/api/launch`)).json()) as {
      opensAt: string;
      serverTime: string;
    };
    const days = Math.floor((Date.parse(launch.opensAt) - Date.parse(launch.serverTime)) / DAY_MS);
    const notice = page.getByRole('complementary', NOTICE);

    await expect(notice).toContainText(/Gran apertura: \d+ de \S+, \d\d:\d\d \(ARG\)/);
    // The scenario opens exactly that long after each answer, so a tick of the clock more
    // or less already shows one day less.
    await expect(notice).toContainText(
      new RegExp(`faltan (${String(days - 1)}|${String(days)}) días`),
    );
    await expect(notice.getByRole('link', { name: 'Pre-registrate' })).toHaveAttribute(
      'href',
      '/registro',
    );

    await notice.getByRole('button', { name: 'Cerrar aviso' }).click();
    await expect(notice).toHaveCount(0);
    // Nothing is left in its place.
    expect((await page.getByRole('banner').boundingBox())?.y).toBe(0);

    await page.reload({ waitUntil: 'networkidle' });
    await expect(notice).toHaveCount(0);
    expect(await page.context().cookies()).toEqual([
      expect.objectContaining({ name: 'mu_scenario' }),
    ]);

    // Another notice has another id.
    await scenario('maintenance');
    await page.reload({ waitUntil: 'networkidle' });
    await expect(notice).toContainText('Estamos en mantenimiento');
  });

  test('gives no date while it is not confirmed', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' });

    await expect(page.getByRole('complementary', NOTICE)).toContainText(
      'Gran apertura: fecha a confirmar · Pre-registrate',
    );
  });

  test('stays whole and usable when the API fails', async ({ page, scenario }) => {
    await scenario('errors');
    await page.goto('/', { waitUntil: 'networkidle' });
    const menu = page.getByRole('banner').getByRole('navigation', { name: 'Principal' });
    const community = page.getByRole('navigation', { name: 'Comunidad' });

    await expect(menu.getByRole('link')).toHaveCount(6);
    await expect(community.getByRole('link')).toHaveText(['Noticias', 'Wiki']);
    await expect(page.getByRole('complementary', NOTICE)).toHaveCount(0);

    await menu.getByRole('link', { name: 'Ranking' }).click();
    await expect(page.getByRole('heading', { level: 1, name: 'Ranking' })).toBeVisible();
  });

  test('is walked with the keyboard: skip link and focus on each new page', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' });
    const skip = page.getByRole('link', { name: 'Saltar al contenido' });

    await skip.focus();
    await expect(skip).toBeInViewport();
    await page.keyboard.press('Enter');
    await expect(page.getByRole('main')).toBeFocused();

    const menu = page.getByRole('banner').getByRole('navigation', { name: 'Principal' });
    for (const [link, heading] of [
      ['Ranking', 'Ranking'],
      ['Noticias', 'Noticias'],
    ] as const) {
      await menu.getByRole('link', { name: link }).focus();
      await page.keyboard.press('Enter');

      await expect(page.getByRole('heading', { level: 1, name: heading })).toBeFocused();
      await expect(page.locator('.cdk-live-announcer-element')).toHaveText(`${link} · MU Dynasty`);
    }

    await page.goBack();
    await expect(page.getByRole('heading', { level: 1, name: 'Ranking' })).toBeFocused();
  });

  test('answers 404 for an address that does not exist', async ({ page }) => {
    const response = await page.goto('/no-existe', { waitUntil: 'networkidle' });

    expect(response?.status()).toBe(404);
    await expect(
      page.getByRole('heading', { level: 1, name: 'Esta página se perdió en la niebla' }),
    ).toBeVisible();
    await expect(page.getByRole('searchbox', { name: 'Buscar en el sitio' })).toBeVisible();
    await expect(page.getByRole('main').getByRole('link')).toHaveText([
      'Inicio',
      'Wiki',
      'Descargas',
    ]);
    await expect(page.getByRole('contentinfo')).toBeVisible();
  });

  test('turns the animations off from the footer and remembers it', async ({ page }) => {
    await page.goto('/', { waitUntil: 'networkidle' });
    const toggle = page.getByRole('button', { name: 'Reducir animaciones' });
    const root = page.locator('html');
    await expect(toggle).toHaveAttribute('aria-pressed', 'false');
    // The footer hydrates when it comes into view: a click in that very instant is lost.
    await toggle.scrollIntoViewIfNeeded();
    await expect(page.locator('mu-footer [jsaction]')).toHaveCount(0);

    await toggle.click();
    await expect(root).toHaveAttribute('data-motion', 'reduced');

    await page.reload({ waitUntil: 'networkidle' });
    await expect(root).toHaveAttribute('data-motion', 'reduced');
    await expect(toggle).toHaveAttribute('aria-pressed', 'true');
  });

  for (const viewport of [PHONE, DESKTOP]) {
    for (const [name, bar] of [
      ['pre-launch', 1],
      ['live', 0],
    ] as const) {
      test(`loads without moving, in ${name} at ${String(viewport.width)} px`, async ({
        page,
        scenario,
        browserName,
      }) => {
        test.skip(browserName !== 'chromium', 'Only Chromium reports layout shifts');
        await page.setViewportSize(viewport);
        await scenario(name);
        const shift = await watchLayoutShift(page);

        for (const path of ['/', '/ranking']) {
          await page.goto(path, { waitUntil: 'networkidle' });
          await page.evaluate('document.fonts.ready.then(() => true)');
          await expect(page.getByRole('complementary', NOTICE)).toHaveCount(bar);

          expect(await shift(), path).toBeLessThan(0.02);
        }
      });
    }
  }
});

test.describe('frame of the site on a phone @w2c', () => {
  test.use({ viewport: PHONE });

  test('has the emblem, the account and a menu that opens in a drawer', async ({
    page,
    browserName,
  }) => {
    await avoidWebKitTransitionCrash(page, browserName);
    await page.goto('/ranking', { waitUntil: 'networkidle' });
    const header = page.getByRole('banner');
    // By selector: while the drawer is open the page behind it is inert, out of every role.
    const toggle = page.locator('mu-header button[aria-controls="mu-menu"]');
    await expect(toggle).toHaveAccessibleName('Menú');

    await expect(header.locator('mu-logo:visible')).toHaveAttribute('data-variant', 'emblem');
    await expect(header.getByRole('link', { name: 'Crear cuenta' })).toBeVisible();
    await expect(header.getByRole('link', { name: 'Noticias' })).toBeHidden();
    await expect(toggle).toHaveAttribute('aria-expanded', 'false');

    await toggle.click();
    const drawer = page.getByRole('dialog', { name: 'Menú' });
    await expect(drawer).toBeVisible();
    await expect(toggle).toHaveAttribute('aria-expanded', 'true');
    await expect(drawer.getByRole('link', { name: 'Ranking' })).toHaveAttribute(
      'aria-current',
      'page',
    );
    // The focus goes round inside it.
    for (let step = 0; step < 16; step++) {
      await page.keyboard.press('Tab');
      await expect(drawer.locator(':focus')).toHaveCount(1);
    }

    await page.keyboard.press('Escape');
    await expect(drawer).toBeHidden();
    await expect(toggle).toBeFocused();

    await toggle.click();
    await drawer.getByRole('link', { name: 'Noticias' }).click();
    await expect(drawer).toBeHidden();
    await expect(page.getByRole('heading', { level: 1, name: 'Noticias' })).toBeFocused();
  });

  test('keeps the bar at the bottom without covering the end of the page', async ({ page }) => {
    await page.goto('/ranking', { waitUntil: 'networkidle' });
    const bar = page.getByRole('navigation', { name: 'Barra de accesos' });
    await expect(bar.getByRole('link')).toHaveCount(3);
    const bottom = async (): Promise<number> => {
      const box = await bar.boundingBox();
      return Math.round((box?.y ?? 0) + (box?.height ?? 0));
    };
    expect(await bottom()).toBe(PHONE.height);

    await page.keyboard.press('End');
    const toggle = page.getByRole('button', { name: 'Reducir animaciones' });
    await expect(toggle).toBeInViewport({ ratio: 1 });
    expect(await bottom()).toBe(PHONE.height);
    const end = await toggle.boundingBox();
    expect((end?.y ?? 0) + (end?.height ?? 0)).toBeLessThanOrEqual(
      (await bar.boundingBox())?.y ?? 0,
    );
  });

  test('hides the bar while a field has the focus', async ({ page }) => {
    await page.goto('/_kit', { waitUntil: 'networkidle' });
    const bar = page.getByRole('navigation', { name: 'Barra de accesos' });
    const field = page.locator('#controls form input').first();

    await field.focus();
    await expect(bar).toBeHidden();

    await field.blur();
    await expect(bar).toBeVisible();
  });
});
