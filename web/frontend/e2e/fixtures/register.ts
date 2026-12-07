import { randomUUID } from 'node:crypto';
import type { Locator, Page, Request } from '@playwright/test';
import { ACCOUNTS_SESSION_COOKIE } from '../../mocks/fixtures/accounts';
import { expect } from './scenario';
import { APP_URL } from './servers';

const TURNSTILE_HOST = 'https://challenges.cloudflare.com/**';

/**
 * Stands in for the script of Cloudflare, so the suite needs no network (06-seguridad.md §8).
 * It draws nothing: the key that passes gives a token at once, the blocking one never does.
 * Like the real widget it opens a frame of Cloudflare, so a policy that forbids it is noticed.
 * Written as text: the end to end sources are type checked without the DOM.
 */
const DOUBLE = `
  window.turnstile = (() => {
    const widgets = new Map();
    const solve = (options) => setTimeout(() => {
      if (options.sitekey.startsWith('1x')) options.callback('XXXX.DUMMY.TOKEN.XXXX');
      else options['error-callback']();
    }, 0);
    return {
      render(container, options) {
        const id = 'widget-' + widgets.size;
        const frame = document.createElement('iframe');
        frame.hidden = true;
        frame.src = 'https://challenges.cloudflare.com/frame';
        container.append(frame);
        widgets.set(id, { options, frame });
        solve(options);
        return id;
      },
      reset(id) { solve(widgets.get(id).options); },
      remove(id) {
        widgets.get(id).frame.remove();
        widgets.delete(id);
      },
    };
  })();
`;

/** Serves the double, and records the scripts asked to Cloudflare. */
export async function fakeTurnstile(page: Page): Promise<readonly string[]> {
  const asked: string[] = [];
  await page.route(TURNSTILE_HOST, (route) => {
    if (route.request().resourceType() !== 'script') {
      // With its doctype: without one Firefox warns of quirks mode in the console.
      return route.fulfill({ contentType: 'text/html', body: '<!doctype html>' });
    }
    asked.push(route.request().url());
    return route.fulfill({ contentType: 'application/javascript', body: DOUBLE });
  });
  return asked;
}

/** Keeps what the mock remembers for this test apart from the rest of the run. */
export async function ownAccountSession(page: Page): Promise<void> {
  await page
    .context()
    .addCookies([{ name: ACCOUNTS_SESSION_COOKIE, value: randomUUID(), url: APP_URL }]);
}

export interface RegisterScreen {
  readonly loginName: Locator;
  readonly email: Locator;
  readonly password: Locator;
  readonly repeat: Locator;
  readonly terms: Locator;
  readonly submit: Locator;
  readonly waiting: Locator;
}

export function registerScreen(page: Page): RegisterScreen {
  return {
    loginName: page.getByRole('textbox', { name: 'Usuario' }),
    email: page.getByRole('textbox', { name: 'Email' }),
    password: page.getByLabel(/^Contraseña/),
    repeat: page.getByLabel(/^Repetir contraseña/),
    terms: page.getByRole('checkbox'),
    submit: page.getByRole('button', { name: 'Crear cuenta' }),
    waiting: page.getByText('Esperando la verificación…'),
  };
}

/** Opens `/registro` ready to be sent: hydrated, and with the token of the challenge. */
export async function openRegister(page: Page): Promise<RegisterScreen> {
  await page.goto('/registro', { waitUntil: 'networkidle' });
  const screen = registerScreen(page);
  await screen.submit.scrollIntoViewIfNeeded();
  await expect(screen.waiting).toBeHidden();
  return screen;
}

export interface Account {
  readonly loginName?: string;
  readonly email?: string;
  readonly password?: string;
}

export async function fillRegister(screen: RegisterScreen, account: Account = {}): Promise<void> {
  const {
    loginName = 'korven01',
    email = 'korven@example.com',
    password = 'una-clave-larga-1',
  } = account;
  await screen.loginName.fill(loginName);
  await screen.email.fill(email);
  await screen.password.fill(password);
  await screen.repeat.fill(password);
  await screen.terms.check();
}

/** The creations of accounts the page asks for. */
export function accountRequests(page: Page): readonly Request[] {
  const requests: Request[] = [];
  page.on('request', (request) => {
    if (new URL(request.url()).pathname === '/api/accounts') requests.push(request);
  });
  return requests;
}
