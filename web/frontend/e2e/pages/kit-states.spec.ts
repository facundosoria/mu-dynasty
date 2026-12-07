/// <reference lib="dom" />
import type { ElementHandle, Locator, Page } from '@playwright/test';
import { openControls } from '../fixtures/kit';
import { expect, test } from '../fixtures/scenario';

type State = 'normal' | 'hover' | 'focus' | 'disabled' | 'error' | 'value';

const ALL: readonly State[] = ['normal', 'hover', 'focus', 'disabled', 'error', 'value'];
const POINTER: readonly State[] = ['normal', 'hover', 'focus'];

/**
 * The states that apply to each of the 21 controls, and what proves the ones that carry data:
 * a selector inside the specimen.
 */
const CONTROLS: Record<
  string,
  { states: readonly State[]; proof?: Partial<Record<State, string>> }
> = {
  field: {
    states: ['normal', 'error', 'value'],
    proof: { error: 'input[aria-invalid=true]', value: 'input[aria-describedby]' },
  },
  input: { states: ALL },
  'password-input': { states: ALL },
  'strength-meter': {
    states: ['normal', 'value'],
    proof: { value: 'mu-strength-meter:not([data-score="0"])' },
  },
  select: { states: ALL },
  'search-input': { states: ALL },
  checkbox: { states: ALL, proof: { value: 'input:checked' } },
  toggle: {
    states: ['normal', 'hover', 'focus', 'disabled', 'value'],
    proof: { value: 'button[aria-pressed=true]' },
  },
  slider: { states: ['normal', 'hover', 'focus', 'disabled', 'value'] },
  tabs: {
    states: [...POINTER, 'value'],
    proof: { value: '[role=tab]:nth-child(2)[aria-selected=true]' },
  },
  disclosure: { states: [...POINTER, 'value'], proof: { value: 'details[open]' } },
  toc: { states: [...POINTER, 'value'], proof: { value: 'a[data-force=current]' } },
  table: { states: [...POINTER, 'value'], proof: { value: 'table[data-density=compact]' } },
  pagination: {
    states: [...POINTER, 'disabled', 'value'],
    proof: { value: 'button[aria-current=page]' },
  },
  'load-more': { states: [...POINTER, 'disabled'] },
  breadcrumbs: { states: [...POINTER, 'value'], proof: { value: '[aria-current=page]' } },
  'copy-button': { states: [...POINTER, 'disabled'] },
  'back-to-top': { states: POINTER },
  dialog: { states: POINTER, proof: { normal: '.mu-dialog button' } },
  drawer: { states: POINTER, proof: { normal: '.mu-drawer button' } },
  toast: {
    states: [...POINTER, 'error'],
    proof: { normal: '.toast', error: '.toast[data-tone=danger]' },
  },
};

const FIELDS = 'input, textarea, select';

async function expectProof(specimen: Locator, state: State, selector?: string): Promise<void> {
  if (selector) {
    await expect(specimen.locator(selector).first()).toBeVisible();
    return;
  }
  if (state === 'disabled') {
    await expect(specimen.locator(':disabled, [aria-disabled=true]').first()).toBeVisible();
  } else if (state === 'error') {
    await expect(specimen.locator('[aria-invalid=true]').first()).toBeVisible();
  } else if (state === 'value') {
    await expect(specimen.locator(FIELDS).first()).toHaveValue(/.+/);
  }
}

/** The element and the room around it, where the focus ring is drawn. */
async function shotAround(page: Page, element: ElementHandle): Promise<Buffer> {
  // To the middle: at the edge, whatever floats over the page would hide a change.
  await element.evaluate((node) => {
    (node as Element).scrollIntoView({ block: 'center' });
  });
  const box = await element.boundingBox();
  if (!box) throw new Error('The element is not on screen');
  const margin = 8;
  return page.screenshot({
    clip: {
      x: Math.max(0, box.x - margin),
      y: Math.max(0, box.y - margin),
      width: box.width + 2 * margin,
      height: box.height + 2 * margin,
    },
  });
}

test.describe('states of the controls in the design kit @w2d', () => {
  test.use({ contextOptions: { reducedMotion: 'reduce' } });

  test('lists the 21 controls', async ({ page }) => {
    const section = await openControls(page);

    const shown: (string | null)[] = [];
    for (const group of await section.locator('[data-control]').all()) {
      shown.push(await group.getAttribute('data-control'));
    }

    expect(shown).toEqual(expect.arrayContaining(Object.keys(CONTROLS)));
    expect(Object.keys(CONTROLS)).toHaveLength(21);
  });

  for (const [control, { states, proof }] of Object.entries(CONTROLS)) {
    test(`${control} shows ${states.join(', ')} without any interaction`, async ({ page }) => {
      const section = await openControls(page);
      const group = section.locator(`[data-control="${control}"]`);

      for (const state of states) {
        const specimen = group.locator(`mu-specimen[data-state="${state}"]`).first();
        await expect(specimen, state).toBeVisible();
        await expectProof(specimen, state, proof?.[state]);
      }
      for (const state of ['hover', 'focus'] as const) {
        if (!states.includes(state)) continue;
        const forced = group.locator(`mu-specimen[data-state="${state}"] [data-force="${state}"]`);
        await expect(forced.first(), state).toBeVisible();
      }
    });
  }

  test('a forced hover or focus changes how the element looks', async ({ page }) => {
    test.setTimeout(120_000);
    const section = await openControls(page);
    const forced = section.locator('[data-force=hover], [data-force=focus]');
    await expect(forced.first()).toBeVisible();
    // Handles keep pointing at the element once its forced state is taken away.
    const elements = await forced.elementHandles();
    const unchanged: string[] = [];

    for (const element of elements) {
      const state = (await element.getAttribute('data-force')) ?? '';
      const still = await shotAround(page, element);
      await element.evaluate((node) => {
        (node as Element).removeAttribute('data-force');
      });
      const plain = await shotAround(page, element);
      await element.evaluate((node, value) => {
        (node as Element).setAttribute('data-force', value);
      }, state);
      if (still.equals(plain)) {
        const markup = String(await (await element.getProperty('outerHTML')).jsonValue());
        unchanged.push(`${state} ${markup.slice(0, 160)}`);
      }
    }

    expect(unchanged).toEqual([]);
  });
});
