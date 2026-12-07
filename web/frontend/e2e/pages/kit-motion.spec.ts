import { readFileSync, readdirSync } from 'node:fs';
import { join, relative } from 'node:path';
import { devices, type Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { backToTop } from '../fixtures/kit';
import { expect, test } from '../fixtures/scenario';

const SRC = join(import.meta.dirname, '..', '..', 'src');
const SCENE = '#movimiento [muparallaxscene]';
const AMBIENT = '#movimiento [muambient]';
const MOTION_ONLY = '#movimiento .mu-motion-only';
const REVEAL = '#movimiento .mu-reveal';

// Scripts are written as text: the end to end sources are type checked without the DOM.
// Everything that moves: the animations that only show state are checked apart.
const ANIMATIONS = `document
  .getAnimations()
  .filter((animation) => !animation.effect.target.matches('[data-motion="state"]')).length`;
// What an exempted animation changes besides visibility and opacity, which move nothing.
const MOVED_BY_STATE = `[...document.querySelectorAll('[data-motion="state"]')]
  .flatMap((element) => element.getAnimations())
  .flatMap((animation) => animation.effect.getKeyframes())
  .flatMap((frame) => Object.keys(frame))
  .filter((key) => !['offset', 'computedOffset', 'easing', 'composite', 'visibility', 'opacity']
    .includes(key))`;
const RUNNING_IN_SCENE = `document
  .querySelector('${SCENE}')
  .getAnimations({ subtree: true })
  .filter((animation) => animation.playState === 'running').length`;

async function openKit(page: Page): Promise<void> {
  await page.goto('/_kit', { waitUntil: 'networkidle' });
  await expect(page.locator(SCENE)).toBeAttached();
}

/** The criterion is about what runs 500 ms after the page is there. */
async function expectNothingMoving(page: Page): Promise<void> {
  await page.evaluate('new Promise((resolve) => setTimeout(resolve, 500))');
  expect(await page.evaluate(ANIMATIONS)).toBe(0);
  await expect(page.locator(MOTION_ONLY)).toBeHidden();
}

const position = (page: Page): Promise<string[]> =>
  page.evaluate<string[]>(`['--px', '--py'].map((name) =>
    document.querySelector('${SCENE}').style.getPropertyValue(name))`);

async function pointAt(page: Page, x: number, y: number): Promise<void> {
  await page.locator(SCENE).scrollIntoViewIfNeeded();
  const box = await page.locator(SCENE).boundingBox();
  if (!box) throw new Error('The scene is not on screen');
  await page.mouse.move(box.x + box.width * x, box.y + box.height * y);
}

test.describe('motion engine @w2b', () => {
  test('declares the shared keyframes and classes in motion.css and nowhere else', () => {
    const sheets = readdirSync(join(SRC, 'styles'))
      .filter((name) => name.endsWith('.css'))
      .map((name) => join(SRC, 'styles', name));
    const keyframes = sheets.flatMap((path) =>
      [...readFileSync(path, 'utf8').matchAll(/@keyframes\s+([\w-]+)/g)].map(
        (match) => `${relative(SRC, path).replaceAll('\\', '/')} ${match[1] ?? ''}`,
      ),
    );
    const motion = readFileSync(join(SRC, 'styles', 'motion.css'), 'utf8');

    expect(keyframes.sort()).toEqual(
      ['fade-in', 'fade-out', 'rise', 'roll-up', 'shimmer', 'spin'].map(
        (name) => `styles/motion.css mu-${name}`,
      ),
    );
    expect(motion).toContain('@layer motion {');
    for (const selector of [
      '.mu-enter-rise',
      '.mu-enter-fade',
      '.mu-leave-fade',
      '.mu-reveal',
      '.mu-motion-only',
      "[data-ambient='paused'] *",
      '.mu-parallax-layer',
      '::view-transition-group(mu-logo)',
      '::view-transition-group(mu-page-title)',
    ]) {
      expect(motion).toContain(selector);
    }
  });

  test('moves when nobody asks for less motion', async ({ page }) => {
    const problems = consoleProblems(page);
    await openKit(page);

    await expect(page.locator(MOTION_ONLY)).toBeVisible();
    await page.locator(SCENE).scrollIntoViewIfNeeded();
    await expect.poll(() => page.evaluate(RUNNING_IN_SCENE)).toBe(3);
    // A block further down waits for the scroll, and is complete once it has entered.
    const last = page.locator(REVEAL).last();
    await expect(last).toHaveCSS('opacity', '0');
    await page.evaluate('scrollTo(0, document.documentElement.scrollHeight)');
    await expect(last).toHaveCSS('opacity', '1');
    expect(problems).toEqual([]);
  });

  test('stays still when the system asks for reduced motion', async ({ page }) => {
    const problems = consoleProblems(page);
    await page.emulateMedia({ reducedMotion: 'reduce' });

    await openKit(page);

    await expectNothingMoving(page);
    for (const block of await page.locator(AMBIENT).all()) {
      await block.scrollIntoViewIfNeeded();
    }
    await expectNothingMoving(page);
    await expect(page.locator('html')).not.toHaveAttribute('data-motion');
    expect(problems).toEqual([]);
  });

  test('stays still when the user asks for it, also after a reload', async ({ page }) => {
    await openKit(page);
    const choice = page.getByRole('checkbox', { name: 'Reducir animaciones' });

    await choice.check();

    await expect(page.locator('html')).toHaveAttribute('data-motion', 'reduced');
    await expectNothingMoving(page);

    await page.reload({ waitUntil: 'networkidle' });

    await expect(choice).toBeChecked();
    await expect(page.locator('html')).toHaveAttribute('data-motion', 'reduced');
    await expectNothingMoving(page);

    await choice.uncheck();

    await expect(page.locator('html')).not.toHaveAttribute('data-motion');
    await expect(page.locator(MOTION_ONLY)).toBeVisible();
  });

  for (const reducedMotion of ['no-preference', 'reduce'] as const) {
    test(`takes elements away and back with motion: ${reducedMotion}`, async ({ page }) => {
      await page.emulateMedia({ reducedMotion });
      await openKit(page);
      const samples = page.locator('#movimiento').getByText(/^mu-enter-/);

      await page.getByRole('button', { name: 'Quitar los elementos' }).click();
      await expect(samples).toHaveCount(0);

      await page.getByRole('button', { name: 'Poner los elementos' }).click();
      await expect(samples).toHaveCount(2);
    });
  }

  test('exempts from reduced motion only animations that move nothing', async ({ page }) => {
    await openKit(page);
    const exempted = page.locator('[data-motion="state"]:not(html)');
    await expect(exempted.first()).toBeAttached();

    expect(await page.evaluate(MOVED_BY_STATE)).toEqual([]);
    await page.emulateMedia({ reducedMotion: 'reduce' });
    expect(await page.evaluate(MOVED_BY_STATE)).toEqual([]);

    // The check does see an exempted animation that moves something.
    // Built as an element: the policy of the site refuses markup written as text.
    await page.evaluate(`{
      const moving = document.body.appendChild(document.createElement('i'));
      moving.dataset.motion = 'state';
      moving.animate([{ transform: 'none' }, { transform: 'rotate(1turn)' }], 1000);
    }`);
    expect(await page.evaluate(MOVED_BY_STATE)).toContain('transform');
  });

  for (const asked of ['the system', 'the user'] as const) {
    test(`keeps "back to top" hidden at the top when ${asked} reduces motion`, async ({ page }) => {
      if (asked === 'the system') await page.emulateMedia({ reducedMotion: 'reduce' });
      await openKit(page);
      if (asked === 'the user') {
        await page.getByRole('checkbox', { name: 'Reducir animaciones' }).check();
        await expect(page.locator('html')).toHaveAttribute('data-motion', 'reduced');
      }
      const up = backToTop(page);

      await page.evaluate('scrollTo(0, 0)');
      await expect(up).toBeHidden();

      await page.evaluate('scrollTo(0, document.documentElement.scrollHeight)');
      await expect(up).toBeVisible();
    });
  }

  test('shows every revealed block without JavaScript', async ({ page, browser, baseURL }) => {
    // /_kit is rendered in the browser, so its finished HTML is served again to a context
    // that cannot run scripts: the same markup and style sheets, and nothing else.
    await openKit(page);
    const html = (await page.content()).replace(/<script\b[\s\S]*?<\/script>/g, '');
    const context = await browser.newContext({
      javaScriptEnabled: false,
      ...(baseURL ? { baseURL } : {}),
    });
    const still = await context.newPage();
    await still.route('**/_reveal', (route) =>
      route.fulfill({ contentType: 'text/html', body: html }),
    );
    await still.goto('/_reveal', { waitUntil: 'networkidle' });

    const blocks = await still.locator(REVEAL).all();
    expect(blocks).toHaveLength(8);
    for (const [index, block] of blocks.entries()) {
      // In the middle of the screen the block has fully entered.
      await still.evaluate(`document
        .querySelectorAll('${REVEAL}')[${String(index)}]
        .scrollIntoView({ block: 'center' })`);
      await expect(block).toBeVisible();
      await expect(block).toHaveCSS('opacity', '1');
    }
    await context.close();
  });

  test('follows a mouse, where there is one, and goes back when it leaves', async ({
    page,
    isMobile,
  }) => {
    await openKit(page);
    if (isMobile) {
      await expect(page.getByText('Sin puntero fino.')).toBeVisible();
      return;
    }
    const rounded = async (): Promise<number[]> =>
      (await position(page)).map((value) => Math.round(Number(value) * 10) / 10);

    await pointAt(page, 0.9, 0.9);
    // To one decimal: some browsers round the pointer to whole pixels.
    await expect.poll(rounded).toEqual([0.8, 0.8]);
    const near = page.locator(`${SCENE} [data-depth='near']`);
    // About 0.8 × depth 3 × 12 px.
    await expect(near).toHaveCSS('translate', /^(28|29)(\.\d+)?px (28|29)(\.\d+)?px$/);

    await page.mouse.move(0, 0);
    // It takes about 80 frames to arrive, and a headless browser may draw them slowly.
    await expect.poll(() => position(page), { timeout: 20_000 }).toEqual(['0.0000', '0.0000']);
  });

  test('does not follow the mouse with reduced motion', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await openKit(page);

    await pointAt(page, 0.9, 0.9);
    await page.evaluate('new Promise((resolve) => setTimeout(resolve, 300))');

    expect(await position(page)).toEqual(['', '']);
  });

  test('does not follow a finger', async ({ browser, baseURL }) => {
    const context = await browser.newContext({
      ...devices['Pixel 7'],
      ...(baseURL ? { baseURL } : {}),
    });
    const page = await context.newPage();
    await openKit(page);
    await expect(page.getByText('Sin puntero fino.')).toBeVisible();

    await page.locator(SCENE).tap({ position: { x: 20, y: 20 } });
    await page.evaluate('new Promise((resolve) => setTimeout(resolve, 300))');

    expect(await position(page)).toEqual(['', '']);
    await context.close();
  });

  test('pauses the animations of a scene that is off screen', async ({ page }) => {
    await openKit(page);
    const scene = page.locator(SCENE);
    await scene.scrollIntoViewIfNeeded();
    await expect(scene).not.toHaveAttribute('data-ambient');

    await page.locator(REVEAL).last().scrollIntoViewIfNeeded();
    await page.evaluate('scrollTo(0, 0)');

    await expect(scene).toHaveAttribute('data-ambient', 'paused');
    await expect.poll(() => page.evaluate(RUNNING_IN_SCENE)).toBe(0);

    await scene.scrollIntoViewIfNeeded();

    await expect(scene).not.toHaveAttribute('data-ambient');
    await expect.poll(() => page.evaluate(RUNNING_IN_SCENE)).toBe(3);
  });

  test('stops the beat of a logo that is off screen', async ({ page }) => {
    await openKit(page);
    const logo = page.locator('mu-logo.is-animated');
    const running = (): Promise<number> =>
      logo.evaluate(
        (element) =>
          element
            .getAnimations({ subtree: true })
            .filter((animation) => animation.playState === 'running').length,
      );

    await logo.scrollIntoViewIfNeeded();
    await expect.poll(running).toBe(3);

    await page.locator(SCENE).scrollIntoViewIfNeeded();

    await expect(logo.locator('svg')).toHaveAttribute('data-ambient', 'paused');
    await expect.poll(running).toBe(0);
  });

  for (const supported of [true, false]) {
    test(`changes page ${supported ? 'inside a view transition' : 'at once without the API'}`, async ({
      page,
    }) => {
      const problems = consoleProblems(page);
      await page.addInitScript(
        supported
          ? `window.transitions = 0;
             const start = Document.prototype.startViewTransition;
             Document.prototype.startViewTransition = function (...args) {
               window.transitions++;
               return start.apply(this, args);
             };`
          : 'delete Document.prototype.startViewTransition;',
      );
      await openKit(page);
      const transitions = (): Promise<unknown> => page.evaluate('window.transitions ?? 0');

      await page.getByRole('button', { name: 'Cambiar con transición' }).click();
      await expect(page.getByText('Segundo estado')).toBeVisible();
      expect(await transitions()).toBe(supported ? 1 : 0);

      await page.getByRole('link', { name: 'Ir al ranking con transición de página' }).click();

      await expect(page).toHaveURL(/\/ranking$/);
      await expect(page).toHaveTitle(/Ranking/);
      await expect(page.locator('#movimiento')).toHaveCount(0);
      expect(await transitions()).toBe(supported ? 2 : 0);
      expect(problems).toEqual([]);
    });
  }
});
