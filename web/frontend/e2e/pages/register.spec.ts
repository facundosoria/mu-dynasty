import { randomUUID } from 'node:crypto';
import type { Locator, Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { expectNoCspViolations, watchCspViolations } from '../fixtures/csp';
import {
  accountRequests,
  fakeTurnstile,
  fillRegister,
  openRegister,
  ownAccountSession,
  registerScreen,
} from '../fixtures/register';
import { expect, test } from '../fixtures/scenario';
import { DESKTOP, PHONE } from '../fixtures/shell';

const UUID = /^[\da-f]{8}-[\da-f]{4}-4[\da-f]{3}-[89ab][\da-f]{3}-[\da-f]{12}$/;

/** The message is shown, and the control says it is wrong and points at it. */
async function expectFieldError(page: Page, control: Locator, message: string): Promise<void> {
  const error = page.locator('p', { hasText: message });
  await expect(error).toBeVisible();
  await expect(control).toHaveAttribute('aria-invalid', 'true');
  const id = (await error.getAttribute('id')) ?? 'missing';
  await expect(control).toHaveAttribute('aria-describedby', new RegExp(id));
}

/** What a link of the application does: the router moves, and no document is asked for. */
async function navigateInside(page: Page, url: string): Promise<void> {
  await page.evaluate(
    `history.pushState({}, '', '${url}'); dispatchEvent(new PopStateEvent('popstate'));`,
  );
}

/** The documents the page asks for, leaving out those of its frames. */
function documentRequests(page: Page): readonly string[] {
  const documents: string[] = [];
  page.on('request', (request) => {
    if (request.resourceType() !== 'document' || request.frame().parentFrame()) return;
    const { pathname, search } = new URL(request.url());
    documents.push(pathname + search);
  });
  return documents;
}

test.describe('registration @w4f', () => {
  test.beforeEach(async ({ page }) => {
    await ownAccountSession(page);
  });

  test('is rendered on the server as a pre-registration', async ({ request }) => {
    const html = await (await request.get('/registro')).text();

    expect(html).toContain('<title>Pre-registro · MU Dynasty</title>');
    expect(html).toContain('Tu cuenta queda creada para entrar el día de la apertura.');
    expect(html).toContain('Creá tu cuenta de MU Dynasty · Reforge en un minuto.');
    expect(html).not.toContain('challenges.cloudflare.com/turnstile');
  });

  test('creates an account before the opening, with one request', async ({ page }) => {
    const problems = consoleProblems(page);
    await watchCspViolations(page);
    const asked = await fakeTurnstile(page);
    const requests = accountRequests(page);
    const screen = await openRegister(page);
    await fillRegister(screen);

    await screen.submit.dblclick();

    const welcome = page.getByRole('heading', { level: 1, name: '¡Listo, korven01!' });
    await expect(welcome).toBeFocused();
    await expect(page.getByText('Vas a poder entrar el día de la apertura.')).toBeVisible();
    await expect(page.getByRole('link', { name: 'Descargar cliente' })).toHaveAttribute(
      'href',
      '/descargas',
    );
    await expect(page.getByRole('link', { name: /Unirme al Discord/ })).toHaveAttribute(
      'target',
      '_blank',
    );
    expect(requests).toHaveLength(1);
    expect(requests[0]?.headers()['idempotency-key']).toMatch(UUID);
    expect(requests[0]?.postDataJSON()).toEqual({
      loginName: 'korven01',
      email: 'korven@example.com',
      password: 'una-clave-larga-1',
      acceptedTerms: true,
      turnstileToken: 'XXXX.DUMMY.TOKEN.XXXX',
    });
    expect(asked).toEqual([
      'https://challenges.cloudflare.com/turnstile/v0/api.js?render=explicit',
    ]);
    await expectNoCspViolations(page);
    expect(problems).toEqual([]);
  });

  test('welcomes to the game once the server is open', async ({ page, scenario }) => {
    await scenario('live');
    await fakeTurnstile(page);
    await page.goto('/registro', { waitUntil: 'networkidle' });
    await expect(page.getByRole('heading', { level: 1, name: 'Crear cuenta' })).toBeVisible();
    await expect(page).toHaveTitle('Crear cuenta · MU Dynasty');
    const screen = registerScreen(page);
    await screen.submit.scrollIntoViewIfNeeded();
    await expect(screen.waiting).toBeHidden();
    await fillRegister(screen);

    await screen.submit.click();

    await expect(page.getByText('Ya podés entrar al juego.')).toBeVisible();
  });

  test('says how to fix each field when it is left', async ({ page }) => {
    await fakeTurnstile(page);
    const requests = accountRequests(page);
    const screen = await openRegister(page);
    const cases: readonly (readonly [Locator, string, string])[] = [
      [screen.loginName, '', 'Elegí un nombre de usuario.'],
      [screen.loginName, 'abc', 'Tiene que tener entre 4 y 10 caracteres.'],
      [screen.loginName, 'a b c d', 'Usá solo letras y números, sin espacios.'],
      [screen.email, '', 'Escribí tu email.'],
      [screen.email, 'nombre@', 'Revisá el email: tiene que ser como nombre@ejemplo.com.'],
      [screen.password, '', 'Elegí una contraseña.'],
      [screen.password, 'abc', 'Usá al menos 4 caracteres.'],
      [screen.password, 'a'.repeat(21), 'El juego admite hasta 20 caracteres.'],
      [screen.password, 'contraseña', 'Usá letras sin tilde, números y símbolos comunes.'],
      [screen.repeat, 'otra', 'Las contraseñas no coinciden.'],
    ];

    for (const [control, value, message] of cases) {
      await control.fill(value);
      await control.blur();
      // The password field counts as left only when the focus leaves its show button too.
      await screen.email.focus();
      await screen.email.blur();
      await expectFieldError(page, control, message);
    }
    await screen.terms.check();
    await screen.terms.uncheck();
    // A click gives no focus to a checkbox in Safari, and a control that never had it is not left.
    await screen.terms.focus();
    await screen.terms.blur();
    await expectFieldError(page, screen.terms, 'Tenés que aceptar los términos y las reglas.');
    await expect(screen.loginName).toHaveAttribute('maxlength', '10');
    expect(requests).toHaveLength(0);
  });

  test('can be filled in and sent with the keyboard alone, in order', async ({
    page,
    browserName,
  }) => {
    await fakeTurnstile(page);
    const requests = accountRequests(page);
    const screen = await openRegister(page);
    const toggles = page.getByRole('button', { name: 'Mostrar contraseña' });

    await screen.submit.focus();
    await page.keyboard.press('Enter');
    await expect(screen.loginName).toBeFocused();
    await expect(
      page.locator('[aria-live]', { hasText: 'Hay 4 campos para corregir' }),
    ).toHaveCount(1);

    await page.keyboard.type('korven01');
    await page.keyboard.press('Tab');
    await expect(screen.email).toBeFocused();
    await page.keyboard.type('korven@example.com');
    await page.keyboard.press('Tab');
    await expect(screen.password).toBeFocused();
    await page.keyboard.type('una-clave-larga-1');
    await page.keyboard.press('Tab');
    await expect(toggles.first()).toBeFocused();
    await page.keyboard.press('Tab');
    await expect(screen.repeat).toBeFocused();
    await page.keyboard.type('una-clave-larga-1');
    await page.keyboard.press('Tab');
    await expect(toggles.last()).toBeFocused();
    await page.keyboard.press('Tab');
    await expect(screen.terms).toBeFocused();
    await page.keyboard.press('Space');
    // The WebKit of Playwright never tabs to a link: there the two of the terms are passed over.
    if (browserName !== 'webkit') {
      await page.keyboard.press('Tab');
      await expect(page.getByRole('link', { name: /^términos/ })).toBeFocused();
      await page.keyboard.press('Tab');
      await expect(page.getByRole('link', { name: /^reglas/ })).toBeFocused();
    }
    await page.keyboard.press('Tab');
    await expect(screen.submit).toBeFocused();
    await page.keyboard.press('Enter');

    await expect(page.getByRole('heading', { level: 1, name: '¡Listo, korven01!' })).toBeFocused();
    expect(requests).toHaveLength(1);
  });

  test('offers free names for a taken one, and creates the chosen one', async ({ page }) => {
    await fakeTurnstile(page);
    const screen = await openRegister(page);
    await fillRegister(screen, { loginName: 'aldara01' });

    await screen.submit.click();

    await expectFieldError(
      page,
      screen.loginName,
      'Ese usuario ya existe. Probá con uno de estos:',
    );
    const suggestions = page.getByRole('list', { name: 'Usuarios sugeridos' }).getByRole('button');
    await expect(suggestions).toHaveCount(3);
    // A name is read as it will be typed.
    await expect(suggestions.first()).toHaveCSS('text-transform', 'none');
    const chosen = (await suggestions.first().textContent())?.trim() ?? '';
    await suggestions.first().click();
    await expect(screen.loginName).toHaveValue(chosen);
    await expect(screen.loginName).toBeFocused();
    await expect(screen.waiting).toBeHidden();

    await screen.submit.click();

    await expect(page.getByRole('heading', { name: `¡Listo, ${chosen}!` })).toBeVisible();
  });

  test('keeps every field after a leaked password', async ({ page }) => {
    await fakeTurnstile(page);
    const screen = await openRegister(page);
    await fillRegister(screen, { password: 'password1' });

    await screen.submit.click();

    await expectFieldError(
      page,
      screen.password,
      'Esa contraseña apareció en filtraciones de otros sitios. Elegí otra.',
    );
    await expect(screen.password).toBeFocused();
    await expect(screen.loginName).toHaveValue('korven01');
    await expect(screen.email).toHaveValue('korven@example.com');
    await expect(screen.password).toHaveValue('password1');
    await expect(screen.repeat).toHaveValue('password1');
    await expect(screen.terms).toBeChecked();
  });

  test('counts down after too many attempts', async ({ page }) => {
    await page.clock.install();
    await fakeTurnstile(page);
    const screen = await openRegister(page);
    for (let attempt = 0; attempt < 5; attempt++) {
      await page.request.post('/api/accounts', {
        headers: { 'idempotency-key': randomUUID() },
        data: {},
      });
    }
    await fillRegister(screen);

    await screen.submit.click();

    const notice = page.getByRole('alert').filter({ hasText: 'Demasiados intentos' });
    await expect(notice).toBeFocused();
    await expect(notice).toContainText(/en (30|29) segundos/);
    await expect(screen.submit).toHaveAttribute('aria-disabled', 'true');
    await page.clock.fastForward(20_000);
    await expect(notice).toContainText(/en (10|9|8) segundos/);
    await page.clock.fastForward(11_000);
    await expect(notice).toBeHidden();
    await expect(screen.submit).not.toHaveAttribute('aria-disabled');
  });

  for (const [name, supportCode] of [
    ['errors', true],
    ['network-down', false],
  ] as const) {
    test(`loses nothing when the server fails (${name})`, async ({ page, scenario }) => {
      await watchCspViolations(page);
      await fakeTurnstile(page);
      const requests = accountRequests(page);
      const screen = await openRegister(page);
      await fillRegister(screen);
      // The page loaded well and the server fails afterwards.
      await scenario(name);

      await screen.submit.click();

      const notice = page.getByRole('alert').filter({ hasText: 'No pudimos crear la cuenta' });
      await expect(notice).toContainText('nada de lo que escribiste se perdió');
      await expect(notice).toBeFocused();
      await expect(notice.getByText(/Código de soporte/)).toHaveCount(supportCode ? 1 : 0);
      await expect(screen.loginName).toHaveValue('korven01');
      await expect(screen.email).toHaveValue('korven@example.com');
      await expect(screen.password).toHaveValue('una-clave-larga-1');
      await expect(screen.repeat).toHaveValue('una-clave-larga-1');
      await expect(screen.terms).toBeChecked();
      await expect(screen.submit).not.toHaveAttribute('aria-disabled');
      await expect(screen.waiting).toBeHidden();
      await screen.submit.click();
      await expect.poll(() => requests.length).toBe(2);
      const [first, second] = requests.map((request) => request.headers()['idempotency-key']);
      // Only a request without an answer is repeated with its key.
      expect(first === second).toBe(name === 'network-down');
      await expectNoCspViolations(page);
    });

    test(`offers to retry when the page cannot load (${name})`, async ({ page, scenario }) => {
      await scenario(name);

      await page.goto('/registro', { waitUntil: 'networkidle' });

      await expect(page.getByRole('button', { name: 'Reintentar' })).toBeVisible();
    });
  }

  test('says «muy pronto» while registration is off', async ({ page, scenario }) => {
    await scenario('registration-closed');
    await watchCspViolations(page);
    const asked = await fakeTurnstile(page);

    await page.goto('/registro', { waitUntil: 'networkidle' });

    await expect(page.getByRole('heading', { level: 1, name: 'Crear cuenta' })).toBeVisible();
    await expect(page.getByText('Muy pronto', { exact: true })).toBeVisible();
    await expect(page.getByRole('link', { name: /Seguinos en Discord/ })).toBeVisible();
    await expect(page.getByRole('button', { name: 'Crear cuenta' })).toHaveCount(0);
    expect(asked).toEqual([]);
    await expectNoCspViolations(page);
  });

  test('does not send while the challenge never passes', async ({ page, scenario }) => {
    await scenario('turnstile-fails');
    await fakeTurnstile(page);
    const requests = accountRequests(page);
    await page.goto('/registro', { waitUntil: 'networkidle' });
    const screen = registerScreen(page);
    await fillRegister(screen);

    await screen.submit.click();

    await expect(screen.waiting).toBeVisible();
    expect(requests).toHaveLength(0);
  });

  test('starts the challenge over when the server rejects it', async ({ page, scenario }) => {
    await fakeTurnstile(page);
    const screen = await openRegister(page);
    await fillRegister(screen);
    await scenario('turnstile-fails');

    await screen.submit.click();

    await expect(
      page.getByRole('alert').filter({ hasText: 'No pudimos verificar que no sos un robot.' }),
    ).toBeFocused();
    await expect(screen.waiting).toBeHidden();
  });

  test('loads its own document when reached from another page', async ({ page }) => {
    const problems = consoleProblems(page);
    await watchCspViolations(page);
    await fakeTurnstile(page);
    const documents = documentRequests(page);
    await page.goto('/', { waitUntil: 'networkidle' });

    // A navigation of the router, which loads no document by itself.
    await navigateInside(page, '/registro?from=home');

    const screen = registerScreen(page);
    await expect.poll(() => documents).toEqual(['/', '/registro?from=home']);
    await page.waitForLoadState('networkidle');
    await screen.submit.scrollIntoViewIfNeeded();
    await expect(screen.waiting).toBeHidden();
    await expect(page.locator('mu-turnstile iframe')).toHaveCount(1);
    expect(page.url()).toMatch(/\/registro\?from=home$/);

    // Inside its own document nothing is loaded again, and what was typed stays.
    await screen.loginName.fill('korven01');
    await navigateInside(page, '/registro?from=again');
    await expect(screen.loginName).toHaveValue('korven01');
    expect(documents).toHaveLength(2);
    await page.goBack();
    await page.goBack();
    await expect(
      page.getByRole('heading', { level: 1, name: 'MU Dynasty · Reforge' }),
    ).toBeVisible();
    await expectNoCspViolations(page);
    expect(problems).toEqual([]);
  });

  for (const [device, viewport] of [
    ['a phone', PHONE],
    ['a desktop', DESKTOP],
  ] as const) {
    test(`is reached with «Crear cuenta» of the header on ${device}`, async ({ page }) => {
      await page.setViewportSize(viewport);
      const problems = consoleProblems(page);
      await watchCspViolations(page);
      await fakeTurnstile(page);
      const documents = documentRequests(page);
      await page.goto('/ranking', { waitUntil: 'networkidle' });

      await page.getByRole('banner').getByRole('link', { name: 'Crear cuenta' }).click();

      const screen = registerScreen(page);
      await expect.poll(() => documents).toEqual(['/ranking', '/registro']);
      await page.waitForLoadState('networkidle');
      await screen.submit.scrollIntoViewIfNeeded();
      await expect(screen.waiting).toBeHidden();
      await expect(page.locator('mu-turnstile iframe')).toHaveCount(1);
      await page.goBack();
      await expect(page).toHaveURL(/\/ranking$/);
      await expectNoCspViolations(page);
      expect(problems).toEqual([]);
    });
  }

  test('keeps the bottom bar out of the way while a field has the focus', async ({ page }) => {
    await page.setViewportSize(PHONE);
    await fakeTurnstile(page);
    const screen = await openRegister(page);
    const bar = page.getByRole('navigation', { name: 'Barra de accesos' });
    await expect(bar).toBeVisible();

    for (const field of [screen.loginName, screen.email, screen.password, screen.repeat]) {
      await field.focus();
      await expect(bar).toBeHidden();
    }
    // A checkbox brings up no keyboard, and leaving the fields brings the bar back.
    await screen.terms.focus();
    await expect(bar).toBeVisible();
    await screen.loginName.focus();
    await screen.loginName.blur();
    await expect(bar).toBeVisible();
  });

  test('asks for the script of Turnstile only on this page', async ({ page }) => {
    const asked = await fakeTurnstile(page);

    for (const path of ['/', '/descargas', '/noticias', '/acceder']) {
      await page.goto(path, { waitUntil: 'networkidle' });
    }
    expect(asked).toEqual([]);
    await openRegister(page);

    expect(asked).toHaveLength(1);
  });
});
