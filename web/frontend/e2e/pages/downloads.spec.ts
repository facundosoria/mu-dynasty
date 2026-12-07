/// <reference lib="dom" />
import type { Page } from '@playwright/test';
import { CLIENT_SUM } from '../../mocks/fixtures/downloads';
import { consoleProblems } from '../fixtures/console';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE, overflowsSideways, watchLayoutShift } from '../fixtures/shell';

const NEW_TAB = '(se abre en otra pestaña)';
const NOTICE = 'El juego es para PC con Windows';
const QUESTIONS = [
  'El antivirus bloquea el juego, ¿qué hago?',
  'El juego abre con la pantalla negra, ¿qué hago?',
  '¿Cómo cambio la resolución?',
  'Me sale un error de DirectX u OpenGL, ¿qué hago?',
];

/** The buttons of the page that are filled: only the main action may be one. */
const filled = (page: Page) => page.getByRole('main').locator('[data-variant="primary"]');
const download = (page: Page, name: string) =>
  page.getByRole('main').getByRole('link', { name: `${name} ${NEW_TAB}` });
const heading = (page: Page, name: string) =>
  page.getByRole('main').getByRole('heading', { name, exact: true });

test.describe('downloads @w4e', () => {
  test.use({ viewport: DESKTOP });

  test('offers the full client as the one main action', async ({ page }) => {
    const problems = consoleProblems(page);

    await page.goto('/descargas', { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { level: 1 })).toHaveText('Descargas');
    await expect(filled(page)).toHaveCount(1);
    const link = download(page, 'Descargar cliente completo');
    await expect(link).toHaveAttribute('href', 'https://mega.nz/file/ejemplo');
    await expect(link).toHaveAttribute('target', '_blank');
    await expect(link).toHaveAttribute('rel', 'noopener noreferrer');
    await expect(page.getByRole('main')).toContainText(
      'Publicado el 10 de enero de 2027 · 1,8 GB · alojado en MEGA',
    );
    await expect(heading(page, 'Parche')).toHaveCount(0);
    await expect(heading(page, 'Launcher')).toHaveCount(0);
    await expect(page.getByRole('row', { name: /^Memoria 4 GB 8 GB$/ })).toBeVisible();
    await expect(page.getByText(NOTICE)).toHaveCount(0);
    expect(problems).toEqual([]);
  });

  test('loads without moving and without a notice for phones', async ({ page, browserName }) => {
    test.skip(browserName !== 'chromium', 'Only Chromium reports layout shifts');
    const shift = await watchLayoutShift(page);

    await page.goto('/descargas', { waitUntil: 'networkidle' });

    await expect(download(page, 'Descargar cliente completo')).toBeVisible();
    await expect(page.getByText(NOTICE)).toHaveCount(0);
    expect(await shift()).toBeLessThan(0.05);
  });

  test('lists the four questions about downloads, the steps and the help', async ({ page }) => {
    await page.goto('/descargas', { waitUntil: 'networkidle' });

    const questions = page.locator('mu-faq-list summary');
    await expect(questions).toHaveText(QUESTIONS);
    // The block hydrates when it comes into view: a click in that very instant is lost.
    await questions.first().scrollIntoViewIfNeeded();
    await expect(page.locator('mu-faq-list [jsaction]')).toHaveCount(0);
    await questions.first().click();
    await expect(page.locator('mu-faq-list details[open]')).toContainText('SHA-256');
    await expect(page.getByRole('main').locator('ol > li h3')).toHaveText([
      'Descargá',
      'Descomprimí',
      'Ejecutá',
      'Entrá',
    ]);
    await expect(download(page, 'Abrir Discord')).toHaveAttribute(
      'href',
      'https://discord.gg/ejemplo',
    );
    await page.getByRole('link', { name: '¿Todavía no tenés cuenta? Creala acá' }).click();
    await expect(page).toHaveURL(/\/registro$/);
  });

  test('copies the 64 characters of the sum and says so', async ({
    page,
    context,
    browserName,
  }) => {
    test.skip(browserName !== 'chromium', 'Only Chromium lets a test read the clipboard');
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    await page.goto('/descargas', { waitUntil: 'networkidle' });

    await page.getByRole('button', { name: 'Copiar la suma SHA-256 de Cliente completo' }).click();

    await expect(page.locator('mu-toast-outlet')).toContainText('Suma copiada');
    const copied = await page.evaluate(() => navigator.clipboard.readText());
    expect(copied).toBe(CLIENT_SUM);
    expect(copied).toHaveLength(64);
  });

  test('gives the main action to the launcher and shows the patch', async ({ page, scenario }) => {
    const problems = consoleProblems(page);
    await scenario('launcher');

    await page.goto('/descargas', { waitUntil: 'networkidle' });

    await expect(filled(page)).toHaveCount(1);
    await expect(download(page, 'Descargar launcher')).toHaveAttribute('data-variant', 'primary');
    await expect(download(page, 'Descargar cliente completo')).toHaveAttribute(
      'data-variant',
      'outline',
    );
    await expect(heading(page, 'Parche')).toBeVisible();
    await expect(heading(page, 'Launcher')).toBeVisible();
    await expect(page.getByRole('main')).toContainText('Versión 1.0.1');
    expect(problems).toEqual([]);
  });

  test('shows no patch when there is none', async ({ page, scenario }) => {
    await scenario('empty');

    await page.goto('/descargas', { waitUntil: 'networkidle' });

    await expect(download(page, 'Descargar cliente completo')).toBeVisible();
    await expect(heading(page, 'Parche')).toHaveCount(0);
  });

  test('keeps the steps and the help when the API fails', async ({ page, scenario }) => {
    await scenario('errors');

    await page.goto('/descargas', { waitUntil: 'networkidle' });

    await expect(
      page.getByRole('main').getByRole('button', { name: 'Reintentar' }),
    ).not.toHaveCount(0);
    await expect(heading(page, 'Cómo instalarlo')).toBeVisible();
    await expect(heading(page, '¿No funciona? Escribinos en Discord')).toBeVisible();
    await expect(download(page, 'Descargar cliente completo')).toHaveCount(0);
  });

  test.describe('on a phone', () => {
    test.use({ viewport: PHONE, hasTouch: true, isMobile: true });
    test.skip(({ browserName }) => browserName === 'firefox', 'Firefox cannot emulate a phone');

    test('warns that the game is for a PC', async ({ page }) => {
      const problems = consoleProblems(page);

      await page.goto('/descargas', { waitUntil: 'networkidle' });

      await expect(page.getByText(NOTICE)).toBeVisible();
      const whatsapp = page.getByRole('link', { name: `Mandármelo por WhatsApp ${NEW_TAB}` });
      const address = await whatsapp.getAttribute('href');
      expect(address).toMatch(/^https:\/\/wa\.me\/\?text=/);
      expect(decodeURIComponent(address ?? '')).toMatch(/\/descargas$/);
      expect(await overflowsSideways(page)).toBe(false);
      expect(problems).toEqual([]);
    });

    test('adds the notice without moving what is on screen', async ({ page, browserName }) => {
      test.skip(browserName !== 'chromium', 'Only Chromium reports layout shifts');
      const shift = await watchLayoutShift(page);

      await page.goto('/descargas', { waitUntil: 'networkidle' });

      await expect(page.getByText(NOTICE)).toBeVisible();
      expect(await shift()).toBeLessThan(0.05);
    });

    test('hands the link to the sheet of the device', async ({ page }) => {
      // Written as text: the end to end sources are type checked without the DOM.
      await page.addInitScript(`
        Navigator.prototype.share = function (data) {
          window.__muShared = data;
          return Promise.resolve();
        };
      `);
      await page.goto('/descargas', { waitUntil: 'networkidle' });

      await page.getByRole('button', { name: 'Enviarme el enlace' }).click();

      const shared = await page.evaluate<{ title: string; url: string }>('window.__muShared');
      expect(shared.title).toBe('MU Dynasty · Descargas');
      expect(shared.url).toMatch(/\/descargas$/);
    });

    test('copies the link where there is no sheet', async ({ page, context, browserName }) => {
      test.skip(browserName !== 'chromium', 'Only Chromium lets a test read the clipboard');
      await context.grantPermissions(['clipboard-read', 'clipboard-write']);
      await page.addInitScript(`delete Navigator.prototype.share;`);
      await page.goto('/descargas', { waitUntil: 'networkidle' });

      await page.getByRole('button', { name: 'Enviarme el enlace' }).click();

      await expect(page.locator('mu-toast-outlet')).toContainText('Enlace copiado');
      expect(await page.evaluate(() => navigator.clipboard.readText())).toMatch(/\/descargas$/);
    });
  });
});
