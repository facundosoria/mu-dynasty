import type { Locator, Page } from '@playwright/test';
import { consoleProblems } from '../../fixtures/console';
import { desktopBrowsersOnly } from '../../fixtures/journeys';
import {
  fakeTurnstile,
  fillRegister,
  openRegister,
  ownAccountSession,
  registerScreen,
} from '../../fixtures/register';
import { expect, test } from '../../fixtures/scenario';
import { DESKTOP } from '../../fixtures/shell';
import { avoidWebKitTransitionCrash } from '../../fixtures/wiki';

const welcome = (page: Page, name: string) =>
  page.getByRole('heading', { level: 1, name: `¡Listo, ${name}!` });

/** The second half of the pre-registration: from the form to the downloads. */
async function registerAndGoDownload(page: Page): Promise<void> {
  const screen = registerScreen(page);
  await screen.submit.scrollIntoViewIfNeeded();
  await expect(screen.waiting).toBeHidden();
  await fillRegister(screen);
  await screen.submit.click();
  await expect(welcome(page, 'korven01')).toBeFocused();

  await page.getByRole('main').getByRole('link', { name: 'Descargar cliente' }).click();

  await expect(page).toHaveURL(/\/descargas$/);
  await expect(page.getByRole('heading', { level: 1, name: 'Descargas' })).toBeVisible();
}

test.describe('journey 1: pre-registration @w7a', () => {
  test.beforeEach(async ({ page, browserName }) => {
    await avoidWebKitTransitionCrash(page, browserName);
    await ownAccountSession(page);
    await fakeTurnstile(page);
  });

  test('from the home page to the downloads', async ({ page }) => {
    const problems = consoleProblems(page);
    await page.goto('/', { waitUntil: 'networkidle' });

    await page.getByRole('main').getByRole('link', { name: 'Pre-registrarme' }).click();

    await expect(page).toHaveURL(/\/registro$/);
    await page.waitForLoadState('networkidle');
    await registerAndGoDownload(page);
    expect(problems).toEqual([]);
  });

  test('from the form to the downloads', async ({ page }) => {
    const problems = consoleProblems(page);
    await openRegister(page);

    await registerAndGoDownload(page);

    expect(problems).toEqual([]);
  });
});

test.describe('journey 2: registration with mistakes @w7a', () => {
  test('keeps what was written through a taken name and a leaked password', async ({ page }) => {
    const problems = consoleProblems(page);
    await ownAccountSession(page);
    await fakeTurnstile(page);
    const screen = await openRegister(page);
    await fillRegister(screen, { loginName: 'aldara01', password: 'password1' });
    const kept = async (password: string): Promise<void> => {
      await expect(screen.email).toHaveValue('korven@example.com');
      await expect(screen.password).toHaveValue(password);
      await expect(screen.repeat).toHaveValue(password);
      await expect(screen.terms).toBeChecked();
    };

    // The password is looked at before the name.
    await screen.submit.click();
    await expect(page.getByText('Esa contraseña apareció en filtraciones')).toBeVisible();
    await expect(screen.loginName).toHaveValue('aldara01');
    await kept('password1');

    await screen.password.fill('una-clave-larga-1');
    await screen.repeat.fill('una-clave-larga-1');
    await expect(screen.waiting).toBeHidden();
    await screen.submit.click();

    const suggestions = page.getByRole('list', { name: 'Usuarios sugeridos' }).getByRole('button');
    await expect(suggestions).toHaveCount(3);
    await kept('una-clave-larga-1');
    const chosen = (await suggestions.first().textContent())?.trim() ?? '';
    await suggestions.first().click();
    await expect(screen.loginName).toHaveValue(chosen);
    await kept('una-clave-larga-1');
    await expect(screen.waiting).toBeHidden();
    await screen.submit.click();

    await expect(welcome(page, chosen)).toBeFocused();
    expect(problems).toEqual([]);
  });
});

/** Presses Tab until the target has the focus, as someone without a mouse does. */
async function tabTo(page: Page, target: Locator): Promise<void> {
  for (let presses = 0; presses < 60; presses++) {
    await page.keyboard.press('Tab');
    if (await target.evaluate((node) => node === node.ownerDocument.activeElement)) return;
  }
  throw new Error(`The focus never reached ${String(target)}`);
}

test.describe('journey 11: keyboard only @w7a', () => {
  desktopBrowsersOnly();
  test.use({ viewport: DESKTOP });

  test('pre-registers from another page to the downloads without a mouse', async ({
    page,
    browserName,
  }) => {
    // The WebKit of Playwright never tabs to a link, as Safari without its keyboard setting:
    // there the link is given the focus, and still followed with Enter.
    const follow = async (name: string): Promise<void> => {
      const link = page.getByRole('link', { name, exact: true }).first();
      if (browserName === 'webkit') await link.focus();
      else await tabTo(page, link);
      await expect(link).toBeFocused();
      await page.keyboard.press('Enter');
    };
    const problems = consoleProblems(page);
    await ownAccountSession(page);
    await fakeTurnstile(page);
    await page.goto('/noticias', { waitUntil: 'networkidle' });
    await follow('Crear cuenta');
    await expect(page).toHaveURL(/\/registro$/);
    await page.waitForLoadState('networkidle');
    const screen = registerScreen(page);
    await expect(screen.waiting).toBeHidden();

    await tabTo(page, screen.loginName);
    await expect(screen.loginName).toBeFocused();
    await page.keyboard.type('korven01');
    await page.keyboard.press('Tab');
    await page.keyboard.type('korven@example.com');
    await page.keyboard.press('Tab');
    await page.keyboard.type('una-clave-larga-1');
    // Past the button that shows the password.
    await page.keyboard.press('Tab');
    await page.keyboard.press('Tab');
    await expect(screen.repeat).toBeFocused();
    await page.keyboard.type('una-clave-larga-1');
    await page.keyboard.press('Tab');
    await page.keyboard.press('Tab');
    await expect(screen.terms).toBeFocused();
    await page.keyboard.press('Space');
    await tabTo(page, screen.submit);
    await page.keyboard.press('Enter');
    await expect(welcome(page, 'korven01')).toBeFocused();
    await follow('Descargar cliente');

    await expect(page.getByRole('heading', { level: 1, name: 'Descargas' })).toBeVisible();
    expect(problems).toEqual([]);
  });
});
