import { expect, test } from '../fixtures/scenario';

const NOTE = '/noticias/como-se-refina-en-mu-dynasty';
const LINK = 'página de refinamiento de la wiki';

test.describe('text from the API @w7b', () => {
  test('keeps the focus on a link of it while the page hydrates', async ({ page, scenario }) => {
    await scenario('live');
    let release = (): void => undefined;
    const held = new Promise<void>((resolve) => (release = resolve));
    // The scripts wait: whoever reads with the keyboard gets to the link before the page runs.
    await page.route('**/*.js', async (route) => {
      await held;
      await route.continue();
    });
    await page.goto(NOTE, { waitUntil: 'commit' });
    const link = page.getByRole('link', { name: LINK });
    await link.focus();
    const served = await link.elementHandle();

    release();

    // The HTML was written again, so the element of the server is gone.
    await expect.poll(() => served.evaluate((element) => element.isConnected)).toBe(false);
    await expect(link).toBeFocused();
  });
});
