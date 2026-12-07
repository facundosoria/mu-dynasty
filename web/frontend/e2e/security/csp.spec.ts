import type { Page } from '@playwright/test';
import { expectNoCspViolations, watchCspViolations } from '../fixtures/csp';
import { fakeTurnstile } from '../fixtures/register';
import { expect, test } from '../fixtures/scenario';
import { localPlaceholder, nonceOf, PRERENDERED, ROUTES } from './site';

/** A `<script>` or `<style>` the browser would run or apply; data blocks need no nonce. */
const ACTIVE_ELEMENT = /<(?:script|style)\b(?![^>]*type="application\/(?:ld\+)?json")[^>]*>/g;
const NONCE_ATTRIBUTE = /\b(?:nonce|ngcspnonce)="([^"]*)"/gi;

function expectOnlyThisNonce(html: string, nonce: string): void {
  const active = html.match(ACTIVE_ELEMENT) ?? [];
  expect(active.length).toBeGreaterThan(0);
  for (const element of active) expect(element).toContain(`nonce="${nonce}"`);
  for (const [, value] of html.matchAll(NONCE_ATTRIBUTE)) expect(value).toBe(nonce);
  const placeholder = localPlaceholder();
  if (placeholder) expect(html).not.toContain(placeholder);
}

const globalOf = (page: Page, name: string): Promise<unknown> => page.evaluate(`window.${name}`);

test.describe('content security policy @w1c', () => {
  for (const path of ROUTES) {
    test(`answers ${path} with a new nonce each time and no placeholder`, async ({ request }) => {
      const nonces = new Set<string>();

      for (let attempt = 0; attempt < 2; attempt++) {
        const response = await request.get(path);
        const policy = response.headers()['content-security-policy'] ?? '';

        expect(response.headers()['content-type']).toContain('text/html');
        expect(policy).not.toMatch(/unsafe-inline|unsafe-eval|unsafe-hashes/);
        expect(policy).toContain("'strict-dynamic'");
        const html = await response.text();
        expectOnlyThisNonce(html, nonceOf(policy));
        // Nor the token of the build: only hostile data may write it (a mock in a container
        // cannot read the placeholder, and sends the token instead).
        expect(html).not.toContain('MU_NONCE_PLACEHOLDER');
        nonces.add(nonceOf(policy));
      }

      expect(nonces.size).toBe(2);
    });

    test(`loads ${path} without breaking the policy`, async ({ page }) => {
      await watchCspViolations(page);
      // `/registro` brings the script of Cloudflare: a local double stands in, so the suite
      // needs no network (06-seguridad.md §8) and the network can become idle.
      await fakeTurnstile(page);
      const failed: string[] = [];
      page.on('requestfailed', (request) => failed.push(request.url()));

      await page.goto(path, { waitUntil: 'networkidle' });

      await expect(page.getByRole('main')).toBeVisible();
      expect(failed).toEqual([]);
      await expectNoCspViolations(page);
    });
  }

  for (const path of PRERENDERED) {
    test(`serves the prerendered ${path} whole to a conditional request`, async ({ request }) => {
      const first = await request.get(path);
      const again = await request.get(path, {
        headers: {
          'if-none-match': first.headers()['etag'] ?? '*',
          'if-modified-since': new Date(Date.now() + 60_000).toUTCString(),
          range: 'bytes=0-20',
        },
      });

      expect(await first.text()).toContain('ng-server-context="ssg"');
      expect(again.status()).toBe(200);
      expect(again.headers()).not.toHaveProperty('etag');
      expectOnlyThisNonce(await again.text(), nonceOf(again.headers()['content-security-policy']));
    });
  }

  test('sends the policy to a HEAD request', async ({ request }) => {
    const response = await request.head('/wiki');

    expect(nonceOf(response.headers()['content-security-policy'])).toBeTruthy();
  });

  test('keeps to the policy while the browser navigates and renders', async ({ page }) => {
    await watchCspViolations(page);
    await page.goto('/no-existe', { waitUntil: 'networkidle' });

    // The home page and its styles arrive with a lazy chunk, after hydration.
    await page.getByRole('main').getByRole('link', { name: 'Inicio' }).click();
    await expect(
      page.getByRole('heading', { level: 1, name: 'MU Dynasty · Reforge' }),
    ).toBeVisible();
    await page.getByRole('button', { name: 'Escenarios' }).click();
    await expect(page.getByRole('button', { name: /^live / })).toBeVisible();
    await page.waitForLoadState('networkidle');

    await expectNoCspViolations(page);
  });

  for (const path of ['/ranking', '/wiki']) {
    test(`does not run a script injected into ${path} without the nonce`, async ({ page }) => {
      const violations = await watchCspViolations(page);
      await page.route(`**${path}`, async (route) => {
        const response = await route.fetch();
        const nonce = nonceOf(response.headers()['content-security-policy']);
        const injected = [
          '<script>window.__bare = 1</script>',
          '<script nonce="guessed">window.__guessed = 1</script>',
          '<img src="/missing.png" alt="" onerror="window.__handler = 1">',
          // The control: with the nonce of this answer the same injection does run.
          `<script nonce="${nonce}">window.__control = 1</script>`,
        ].join('');
        const body = (await response.text()).replace('</body>', `${injected}</body>`);
        await route.fulfill({ response, body });
      });

      await page.goto(path, { waitUntil: 'networkidle' });
      // The same attempt from a script: Trusted Types or the policy stop it.
      await page.evaluate(`(() => {
        try {
          const script = document.createElement('script');
          script.textContent = 'window.__created = 1';
          document.body.append(script);
        } catch {}
      })()`);

      expect(await globalOf(page, '__control')).toBe(1);
      for (const name of ['__bare', '__guessed', '__handler', '__created']) {
        expect(await globalOf(page, name), name).toBeUndefined();
      }
      await expect
        .poll(() => violations.filter((entry) => entry.includes('script-src')).length)
        .toBeGreaterThan(0);
    });
  }

  test('receives the reports of the browser', async ({ request }) => {
    const response = await request.post('/csp-report', {
      headers: { 'content-type': 'application/csp-report' },
      data: JSON.stringify({ 'csp-report': { 'effective-directive': 'img-src' } }),
    });

    expect(response.status()).toBe(204);
  });
});

test.describe('hostile data @w1c', () => {
  test.beforeEach(async ({ scenario }) => {
    await scenario('xss');
  });

  for (const path of ROUTES) {
    test(`runs nothing of it on ${path}`, async ({ page }) => {
      await watchCspViolations(page);
      // `/registro` brings the script of Cloudflare: a local double stands in, so the suite
      // needs no network (06-seguridad.md §8) and the network can become idle.
      await fakeTurnstile(page);

      await page.goto(path, { waitUntil: 'networkidle' });

      expect(await globalOf(page, '__muXss')).toBeUndefined();
      await expectNoCspViolations(page);
    });
  }

  test('writes it as text, without a script of its own', async ({ page }) => {
    const response = await page.request.get('/');
    const html = await response.text();
    const nonce = nonceOf(response.headers()['content-security-policy']);

    expect(html).toContain('&lt;/script&gt;&lt;script&gt;__muXss=1');
    expect(html).not.toContain('<script>__muXss');
    expectOnlyThisNonce(html, nonce);

    await page.goto('/', { waitUntil: 'networkidle' });
    await expect(page.getByRole('main')).toContainText('</script><script>__muXss=1</script>');
    const scripts = await page.evaluate<number>(`[...document.querySelectorAll('script')]
      .filter((script) => !script.type.endsWith('json') && script.text.includes('__muXss')).length`);
    expect(scripts).toBe(0);
  });
});
