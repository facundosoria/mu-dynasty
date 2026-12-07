import type { Locator, Page } from '@playwright/test';
import { expect } from './scenario';

/** The parts of the search palette that the suites ask for. */
export const palette = (page: Page): Locator =>
  page.getByRole('dialog', { name: 'Buscar en el sitio' });

export const searchField = (page: Page): Locator =>
  palette(page).getByRole('combobox', { name: 'Buscar en el sitio' });

export const results = (page: Page): Locator => palette(page).getByRole('option');

/** Opens a page and waits until its keys are being listened to. */
export async function visit(page: Page, path = '/'): Promise<void> {
  await page.goto(path, { waitUntil: 'networkidle' });
}

export async function openPalette(page: Page): Promise<void> {
  await page.keyboard.press('Control+k');
  await expect(searchField(page)).toBeFocused();
}

/** Types a query and waits until the list answers it. */
export async function searchFor(page: Page, query: string): Promise<void> {
  await searchField(page).fill(query);
  await expect(palette(page).getByRole('status').filter({ hasText: 'resultado' })).toBeAttached();
}
