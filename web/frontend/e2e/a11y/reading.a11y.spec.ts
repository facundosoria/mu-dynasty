import { openSitePage, SITE_PAGES } from '../fixtures/pages';
import { cutTexts, outlineProblems, tabThrough } from '../fixtures/reading';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE, overflowsSideways } from '../fixtures/shell';

/** At 200 % of zoom a screen of 1280 × 800 has room for half of its pixels. */
const ZOOMED = { width: 640, height: 400 };

test.describe('keyboard, zoom and outline of every page @w7a', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' } });

  for (const target of SITE_PAGES) {
    for (const size of [PHONE, DESKTOP]) {
      test(`${target.name} is walked with the keyboard at ${String(size.width)} px`, async ({
        page,
        scenario,
        browserName,
      }) => {
        test.skip(browserName === 'webkit', 'The WebKit of Playwright never tabs to a link');
        test.setTimeout(120_000);
        await scenario(target.scenario);
        await page.setViewportSize(size);
        await openSitePage(page, target);

        expect(await tabThrough(page)).toEqual([]);
      });
    }

    test(`${target.name} loses nothing at 200 % of zoom`, async ({ page, scenario }) => {
      await scenario(target.scenario);
      await page.setViewportSize(ZOOMED);
      await openSitePage(page, target);

      expect(await overflowsSideways(page)).toBe(false);
      expect(await cutTexts(page)).toEqual([]);
    });

    test(`${target.name} loses nothing with the text at 200 %`, async ({ page, scenario }) => {
      await scenario(target.scenario);
      await page.setViewportSize({ width: 1280, height: 800 });
      await openSitePage(page, target);
      // Through the object model: the policy of the page refuses an injected style.
      await page.evaluate("document.documentElement.style.fontSize = '200%'");
      await page.evaluate('document.fonts.ready');

      expect(await overflowsSideways(page)).toBe(false);
      expect(await cutTexts(page)).toEqual([]);
    });

    test(`${target.name} has its headings and landmarks in order`, async ({ page, scenario }) => {
      await scenario(target.scenario);
      await page.setViewportSize(DESKTOP);
      await openSitePage(page, target);

      expect(await outlineProblems(page)).toEqual([]);
    });
  }

  for (const width of [1024, 1280, 1440, 1920]) {
    test(`the header answers large text with its menu button at ${String(width)} px`, async ({
      page,
    }) => {
      await page.setViewportSize({ width, height: 800 });
      await page.goto('/informacion', { waitUntil: 'networkidle' });
      const header = page.getByRole('banner');
      await expect(header.getByRole('navigation', { name: 'Principal' })).toBeVisible();
      const designed = (await header.boundingBox())?.height ?? 0;

      await page.evaluate("document.documentElement.style.fontSize = '200%'");

      // One row still, twice as tall as the text in it.
      await expect
        .poll(async () => (await header.boundingBox())?.height)
        .toBeCloseTo(designed * 2, -1);
      await expect(header.getByRole('navigation', { name: 'Principal' })).toBeHidden();
      const menu = header.getByRole('button', { name: 'Menú', exact: true });
      await expect(menu).toBeInViewport({ ratio: 1 });
      expect(await header.evaluate((node) => node.scrollWidth <= node.clientWidth)).toBe(true);
      await menu.click();
      const drawer = page.getByRole('dialog', { name: 'Menú' });
      await expect(drawer.getByRole('link', { name: 'Ranking' })).toBeVisible();
    });
  }

  test('the ranking of the home page keeps its names whole on the narrowest phone', async ({
    page,
    scenario,
  }) => {
    await scenario('live');
    await page.setViewportSize({ width: 360, height: 800 });
    const target = SITE_PAGES.find((candidate) => candidate.name === 'home-live');
    if (!target) throw new Error('The list has no live home page');
    await openSitePage(page, target);

    const names = page.locator('mu-ranking-list .name');
    await expect(names).toHaveCount(8);
    const cut = await names.evaluateAll((nodes) =>
      nodes.filter((node) => node.scrollWidth > node.clientWidth).map((node) => node.textContent),
    );
    expect(cut).toEqual([]);
    expect(await overflowsSideways(page)).toBe(false);
  });

  test('the home page reads in order, with every region and control named', async ({
    page,
    scenario,
  }) => {
    await scenario('pre-launch');
    const target = SITE_PAGES.find((candidate) => candidate.name === 'home');
    if (!target) throw new Error('The list has no home page');
    await openSitePage(page, target);

    await expect(page.getByRole('main')).toMatchAriaSnapshot(`
      - main:
        - heading "MU Dynasty · Reforge" [level=1]
        - timer "Falta para la apertura"
        - link "Pre-registrarme"
        - navigation "Accesos rápidos"
        - group "Datos clave del servidor"
        - heading "Qué tiene de especial" [level=2]
        - heading "Noticias" [level=2]
        - heading "Preguntas frecuentes" [level=2]
        - heading "Sumate a la comunidad" [level=2]
    `);
  });

  test('the registration reads in order, with every control named', async ({ page, scenario }) => {
    await scenario('pre-launch');
    const target = SITE_PAGES.find((candidate) => candidate.name === 'register');
    if (!target) throw new Error('The list has no registration');
    await openSitePage(page, target);

    await expect(page.getByRole('main')).toMatchAriaSnapshot(`
      - main:
        - heading "Pre-registro" [level=1]
        - textbox /Usuario/
        - textbox /Email/
        - textbox /^Contraseña/
        - button "Mostrar contraseña"
        - textbox /Repetir contraseña/
        - checkbox
        - button "Crear cuenta"
    `);
  });

  test('a card of the wiki reads in order, with every control named', async ({ page }) => {
    const target = SITE_PAGES.find((candidate) => candidate.name === 'wiki-item');
    if (!target) throw new Error('The list has no card');
    await openSitePage(page, target);

    await expect(page.getByRole('main')).toMatchAriaSnapshot(`
      - main:
        - navigation "Secciones de la wiki"
        - navigation "Ruta de navegación"
        - heading "Dragon Armor" [level=1]
        - group "Simulador":
          - slider "Nivel del item"
          - button "Excellent" [pressed]
        - list "Stats"
        - region "Progresión de +0 a +15":
          - heading "Progresión de +0 a +15" [level=2]
        - heading "Tabla de niveles" [level=2]
        - region "Tabla de niveles"
        - heading "Set Dragon" [level=2]
        - link "Comparar el set"
    `);
  });
});
