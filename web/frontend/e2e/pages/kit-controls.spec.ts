/// <reference lib="dom" />
import type { Locator, Page } from '@playwright/test';
import { consoleProblems } from '../fixtures/console';
import { backToTop, exampleForm, liveToast, openControls } from '../fixtures/kit';
import { expect, test } from '../fixtures/scenario';

/** Moves forward with Tab until the element has the focus. */
async function tabTo(page: Page, target: Locator): Promise<void> {
  for (let step = 0; step < 40; step++) {
    if ((await target.and(page.locator(':focus')).count()) > 0) return;
    await page.keyboard.press('Tab');
  }
  await expect(target).toBeFocused();
}

/**
 * One journey through the kit, in three stretches so that each stays far from the time limit
 * on a loaded machine. A stretch starts on the element where the one before ends.
 */
test.describe('controls with the keyboard alone @w2d', () => {
  let problems: string[];
  let section: Locator;

  test.beforeEach(async ({ page }) => {
    problems = consoleProblems(page);
    section = await openControls(page);
  });

  test.afterEach(() => {
    expect(problems).toEqual([]);
  });

  test('field, password and checkbox', async ({ page }) => {
    const form = exampleForm(page);
    const name = form.getByRole('textbox', { name: 'Usuario' });
    const password = form.getByRole('textbox', { name: /^Contraseña/ });
    const secret = form.locator('mu-password-input input');
    const eye = form.getByRole('button', { name: 'Mostrar contraseña' });
    const checkbox = form.getByRole('checkbox');
    const press = (key: string) => page.keyboard.press(key);

    await name.focus();
    await page.keyboard.type('kundun');
    await tabTo(page, secret);
    await page.keyboard.type('secreta123');
    await press('Tab');
    await expect(eye).toBeFocused();
    await press('Space');
    await expect(password).toHaveValue('secreta123');
    await expect(eye).toHaveAttribute('aria-pressed', 'true');
    await press('Enter');
    await expect(secret).toHaveAttribute('type', 'password');

    await tabTo(page, checkbox);
    await press('Space');
    await expect(checkbox).toBeChecked();
  });

  test('tabs and disclosure', async ({ page }) => {
    const tab = (label: string) => section.getByRole('tab', { name: label });
    const press = (key: string) => page.keyboard.press(key);

    await exampleForm(page).getByRole('checkbox').focus();
    await tabTo(page, tab('Nivel'));
    await press('ArrowRight');
    await expect(tab('Resets')).toBeFocused();
    await expect(section.getByRole('tabpanel', { name: 'Resets' })).toBeVisible();
    await press('End');
    await expect(tab('Guilds')).toHaveAttribute('aria-selected', 'true');
    await press('Home');
    await expect(tab('Nivel')).toHaveAttribute('aria-selected', 'true');
    await press('ArrowLeft');
    await expect(tab('Guilds')).toBeFocused();
    await press('Tab');
    await expect(section.getByRole('tabpanel', { name: 'Guilds' })).toBeFocused();

    const question = section.getByText('¿Cuándo abre el servidor?');
    await tabTo(page, section.locator('summary').first());
    await press('Enter');
    await expect(section.getByText('La fecha se anuncia en la portada.')).toBeVisible();
    await expect(question).toBeVisible();
  });

  test('drawer and dialog', async ({ page }) => {
    const press = (key: string) => page.keyboard.press(key);

    await section.locator('summary').first().focus();
    const openDrawer = section.getByRole('button', { name: 'Abrir cajón', exact: true });
    await tabTo(page, openDrawer);
    await press('Enter');
    const drawer = page.getByRole('dialog', { name: 'Menú de ejemplo' });
    await expect(drawer.getByRole('button', { name: 'Cerrar' })).toBeFocused();
    // The focus goes round inside the drawer, both ways. Between the last control and the
    // first one, iOS stops on the panel itself.
    const inside = page.locator('[role=dialog]:focus, [role=dialog] :focus');
    for (const key of ['Tab', 'Shift+Tab']) {
      for (let step = 0; step < 5; step++) {
        await press(key);
        await expect(inside).toHaveCount(1);
      }
    }
    await press('Escape');
    await expect(drawer).toBeHidden();
    await expect(openDrawer).toBeFocused();

    const openDialog = section.getByRole('button', { name: 'Abrir diálogo' });
    await tabTo(page, openDialog);
    await press('Enter');
    const dialog = page.getByRole('dialog', { name: 'Confirmar la acción' });
    await expect(dialog.getByRole('button', { name: 'Aceptar' })).toBeFocused();
    await press('Shift+Tab');
    await expect(dialog.getByRole('button', { name: 'Cancelar' })).toBeFocused();
    await press('Escape');
    await expect(dialog).toBeHidden();
    await expect(openDialog).toBeFocused();
  });
});

test.describe('example form @w2d', () => {
  test('validates on blur, links each error and keeps the values', async ({ page }) => {
    await openControls(page);
    const form = exampleForm(page);
    const name = form.getByRole('textbox', { name: 'Usuario' });

    await name.pressSequentially('ab');
    await expect(form.getByText('Usá 4 caracteres o más.')).toBeHidden();
    await name.blur();
    await expect(name).toHaveAccessibleDescription(/Usá 4 caracteres o más\./);
    await expect(name).toHaveAttribute('aria-invalid', 'true');

    await form.getByRole('button', { name: 'Enviar' }).click();
    const secret = form.locator('mu-password-input input');
    const world = form.getByRole('combobox', { name: /^Mundo/ });
    await expect(secret).toHaveAccessibleDescription('Escribí una contraseña.');
    await expect(form.getByRole('checkbox')).toHaveAccessibleDescription(
      'Tenés que aceptar las reglas.',
    );
    await expect(world).toHaveAccessibleDescription('Elegí un mundo.');
    await expect(name).toBeFocused();

    await name.fill('ocupado');
    await secret.fill('Secreta123!');
    await form.getByRole('checkbox').check();
    await world.selectOption('noria');
    await form.getByRole('button', { name: 'Enviar' }).click();

    await expect(name).toHaveAccessibleDescription(/Ese usuario ya existe/);
    await expect(name).toHaveValue('ocupado');
    await expect(secret).toHaveValue('Secreta123!');
    await expect(form.getByRole('checkbox')).toBeChecked();
    await expect(world).toHaveValue('noria');

    await name.fill('kundun');
    await form.getByRole('button', { name: 'Enviar' }).click();
    await expect(form.getByText('Formulario válido.')).toBeVisible();
  });
});

test.describe('disclosure without JavaScript @w2d', () => {
  test('a group opens one at a time', async ({ page, browser, baseURL }) => {
    await openControls(page);
    // The kit renders in the browser: its markup and styles are replayed with scripts off.
    const html = await page.content();
    const context = await browser.newContext({
      javaScriptEnabled: false,
      ...(baseURL ? { baseURL } : {}),
    });
    const still = await context.newPage();
    await still.route('**/_kit-without-js', (route) =>
      route.fulfill({
        contentType: 'text/html',
        body: html.replace(/<script\b[^>]*>.*?<\/script>/gs, ''),
      }),
    );
    await still.goto('/_kit-without-js');
    const first = still.locator('details[name="faq"]').nth(0);
    const second = still.locator('details[name="faq"]').nth(1);

    await first.locator('summary').click();
    await expect(first).toHaveAttribute('open', '');

    await second.locator('summary').click();
    await expect(second).toHaveAttribute('open', '');
    await expect(first).not.toHaveAttribute('open');

    await second.locator('summary').press('Enter');
    await expect(second).not.toHaveAttribute('open');
    await context.close();
  });
});

test.describe('modals and toasts @w2d', () => {
  for (const reducedMotion of ['reduce', 'no-preference'] as const) {
    test(`animate according to the motion preference: ${reducedMotion}`, async ({ page }) => {
      await page.emulateMedia({ reducedMotion });
      const section = await openControls(page);
      const animated = (name: string) => (reducedMotion === 'reduce' ? 'none' : name);

      await section.getByRole('button', { name: 'Abrir cajón', exact: true }).click();
      const panel = page.locator('cdk-dialog-container');
      await expect(panel).toHaveCSS('animation-name', animated('mu-drawer-enter'));
      await page.keyboard.press('Escape');

      await section.getByRole('button', { name: 'Abrir diálogo' }).click();
      await expect(panel).toHaveCSS('animation-name', animated('mu-rise'));
      await page.keyboard.press('Escape');

      await section.getByRole('button', { name: 'Aviso de éxito' }).click();
      await expect(liveToast(page)).toHaveCSS('animation-name', animated('mu-rise'));
    });
  }

  test('lock the scroll without moving the page, and close on the backdrop', async ({
    page,
    browserName,
    isMobile,
  }) => {
    await openControls(page);
    // By text: while the drawer is open the button is hidden from the accessibility tree.
    const trigger = page.locator('mu-overlay-demo button').first();
    await trigger.scrollIntoViewIfNeeded();
    const before = await trigger.boundingBox();

    // With the keyboard: WebKit, as Safari, does not focus a button that is clicked, so
    // there would be no focus to give back to it.
    await trigger.press('Enter');
    const drawer = page.getByRole('dialog', { name: 'Menú de ejemplo' });
    await expect(drawer).toBeVisible();
    expect(await trigger.boundingBox()).toEqual(before);
    // The page behind is inert, up to the outlet of the shell, which has to stay usable.
    await expect(page.locator('[inert] mu-overlay-demo')).toHaveCount(1);
    const scrollTop = async () => (await page.locator('html').boundingBox())?.y;
    const locked = await scrollTop();
    await page.evaluate('window.scrollBy(0, 600)');
    expect(await scrollTop()).toBe(locked);
    // Mobile WebKit has no wheel to turn: there the scroll by script is the whole check.
    if (!(isMobile && browserName === 'webkit')) {
      await page.mouse.move(20, 300);
      await page.mouse.wheel(0, 600);
      expect(await scrollTop()).toBe(locked);
    }

    await page.mouse.click(20, 300);
    await expect(drawer).toBeHidden();
    await expect(trigger).toBeFocused();
    await expect(page.locator('[inert]')).toHaveCount(0);
    expect(await trigger.boundingBox()).toEqual(before);
  });

  test('show the toast above an open drawer, where it can be closed', async ({ page }) => {
    const section = await openControls(page);
    await section.getByRole('button', { name: 'Abrir cajón', exact: true }).click();

    await page.getByRole('button', { name: 'Avisar desde el cajón' }).click();
    const close = liveToast(page).locator('button');
    await expect(liveToast(page)).toContainText('Cambios guardados.');
    await close.click();

    await expect(liveToast(page)).toHaveCount(0);
    await expect(page.getByRole('dialog')).toBeVisible();
  });

  test('keep a toast while the pointer is on it', async ({ page }) => {
    await page.clock.install();
    const section = await openControls(page);
    await section.getByRole('button', { name: 'Aviso informativo' }).click();
    const toast = liveToast(page);

    await toast.hover();
    await page.clock.runFor(10_000);
    await expect(toast).toBeVisible();

    await page.mouse.move(0, 0);
    await page.clock.runFor(4100);
    await expect(toast).toBeHidden();
  });

  test('confirm a copy', async ({ page }) => {
    // Each engine guards the clipboard its own way, and the machine has only one: the page
    // gets one that records what it is given.
    await page.addInitScript(`
      window.copied = [];
      Object.defineProperty(Navigator.prototype, 'clipboard', {
        configurable: true,
        get: () => ({ writeText: async (text) => void window.copied.push(text) }),
      });
    `);
    const section = await openControls(page);

    await section.getByRole('button', { name: 'Copiar dirección' }).click();

    await expect(liveToast(page)).toContainText('Copiado');
    expect(await page.evaluate('window.copied')).toEqual(['mu.example.net']);
  });

  test('put the copy in the clipboard of the browser', async ({ page, context, browserName }) => {
    test.skip(browserName !== 'chromium', 'Only Chromium lets a test read the clipboard');
    await context.grantPermissions(['clipboard-read', 'clipboard-write']);
    const section = await openControls(page);

    await section.getByRole('button', { name: 'Copiar dirección' }).click();

    await expect(liveToast(page)).toContainText('Copiado');
    expect(await page.evaluate('navigator.clipboard.readText()')).toBe('mu.example.net');
  });
});

test.describe('layout of the controls @w2d', () => {
  test('index and back to top follow the scroll', async ({ page }) => {
    await page.emulateMedia({ reducedMotion: 'reduce' });
    const section = await openControls(page);
    const up = backToTop(page);
    await expect(up).toBeHidden();

    await section.getByRole('link', { name: 'Tabla' }).click();
    await expect(page).toHaveURL(/\/_kit#controles-tabla$/);
    await expect(page.locator('#controles-tabla')).toBeFocused();
    await page.evaluate('window.scrollTo(0, document.documentElement.scrollHeight)');
    await expect(section.getByRole('link', { name: 'Tabla' })).toHaveAttribute(
      'aria-current',
      'location',
    );

    await up.click();
    await expect.poll(() => page.evaluate('window.scrollY')).toBe(0);
    await expect(up).toBeHidden();
  });

  test('keep the pagination in one row at 390 px', async ({ page }) => {
    await page.setViewportSize({ width: 390, height: 800 });
    const section = await openControls(page);
    const pages = section.getByRole('navigation', { name: 'Páginas del ejemplo' });

    const rows = new Set<number | undefined>();
    for (const button of await pages.getByRole('button').all()) {
      rows.add((await button.boundingBox())?.y);
    }

    expect(rows.size).toBe(1);
  });

  for (const width of [320, 390]) {
    test(`fit in ${String(width)} px with touch sized controls`, async ({ page }) => {
      await page.setViewportSize({ width, height: 800 });
      const section = await openControls(page);

      expect(await page.evaluate('document.documentElement.scrollWidth')).toBe(width);
      // Measured in one go: a round trip per control takes the test close to its time limit.
      const controls = await section.evaluate(
        (root, selector) =>
          Array.from(root.querySelectorAll(selector))
            .filter((node) => node.getClientRects().length > 0)
            .map((node) => ({
              markup: node.outerHTML.slice(0, 160),
              height: node.getBoundingClientRect().height,
            })),
        'input:not([type=checkbox]), select, textarea, button, summary, label.checkbox, .toc__link',
      );
      expect(controls.length).toBeGreaterThan(0);
      expect(controls.filter(({ height }) => height < 44)).toEqual([]);
    });
  }
});
