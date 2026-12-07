import type { Page } from '@playwright/test';
import type { ScenarioName } from '../../mocks/scenario';
import { artLoaded } from './home';
import { answerFixedEvent, freezeLaunch } from './home-blocks';
import { fakeTurnstile, openRegister, ownAccountSession } from './register';
import { expect } from './scenario';
import { DRAGON_ARMOR, whenHydrated } from './wiki';

export interface SitePage {
  readonly name: string;
  readonly path: string;
  /** The situation in which the page shows what it is for. */
  readonly scenario: ScenarioName;
  /** The title of the page once it is ready. */
  readonly heading: string;
  /** What is photographed, when the whole content is too long for a picture. */
  readonly part?: string;
  /** For the home page, whose launch and next event are fixed so that it stays the same. */
  readonly phase?: 'pre-launch' | 'live';
}

const HOME = { path: '/', heading: 'MU Dynasty · Reforge' } as const;

const NOTE = '/noticias/como-se-refina-en-mu-dynasty';

/** Every page of the site; the home page once in each of its two phases. */
export const SITE_PAGES: readonly SitePage[] = [
  { ...HOME, name: 'home', scenario: 'pre-launch', phase: 'pre-launch' },
  { ...HOME, name: 'home-live', scenario: 'live', phase: 'live' },
  {
    name: 'information',
    path: '/informacion',
    scenario: 'live',
    heading: 'Información del servidor',
  },
  { name: 'news', path: '/noticias', scenario: 'live', heading: 'Noticias' },
  { name: 'note', path: NOTE, scenario: 'live', heading: 'Cómo se refina en MU Dynasty' },
  { name: 'ranking', path: '/ranking', scenario: 'live', heading: 'Ranking' },
  { name: 'ranking-guilds', path: '/ranking?vista=guilds', scenario: 'live', heading: 'Ranking' },
  { name: 'ranking-pk', path: '/ranking?vista=pk', scenario: 'live', heading: 'Ranking' },
  { name: 'downloads', path: '/descargas', scenario: 'live', heading: 'Descargas' },
  { name: 'register', path: '/registro', scenario: 'pre-launch', heading: 'Pre-registro' },
  { name: 'sign-in', path: '/acceder', scenario: 'live', heading: 'Acceder' },
  { name: 'terms', path: '/legal/terminos', scenario: 'live', heading: 'Términos y condiciones' },
  { name: 'privacy', path: '/legal/privacidad', scenario: 'live', heading: 'Privacidad' },
  { name: 'rules', path: '/legal/reglas', scenario: 'live', heading: 'Reglas del servidor' },
  // Filtered: the whole catalog is a picture of tens of thousands of pixels.
  { name: 'wiki', path: '/wiki?q=dragon+armor', scenario: 'live', heading: 'Wiki de items' },
  {
    name: 'wiki-item',
    path: `${DRAGON_ARMOR}?nivel=11&exc=true`,
    scenario: 'live',
    heading: 'Dragon Armor',
  },
  { name: 'wiki-sets', path: '/wiki/sets', scenario: 'live', heading: 'Comparador de sets' },
  {
    name: 'wiki-ancient',
    path: '/wiki/ancient',
    scenario: 'live',
    heading: 'Ancient sets',
    part: 'mu-ancient-view .sets > li:first-child',
  },
  {
    name: 'wiki-refinement',
    path: '/wiki/refinamiento',
    scenario: 'live',
    heading: 'Curva de refinamiento',
  },
  {
    name: 'not-found',
    path: '/no-existe',
    scenario: 'live',
    heading: 'Esta página se perdió en la niebla',
  },
];

/** Opens every folded section and answer, so that what is inside is seen. */
export async function unfold(page: Page): Promise<void> {
  // Written as text: the end to end sources are type checked without the DOM.
  await page.evaluate(`document.querySelectorAll('main details:not([name])').forEach((d) => {
    d.open = true;
  })`);
}

/** Brings every deferred block near the screen, and goes back to the top. */
export async function seeEverything(page: Page): Promise<void> {
  const height = await page.evaluate<number>('document.documentElement.scrollHeight');
  const screen = await page.evaluate<number>('innerHeight');
  for (let at = 0; at < height; at += screen / 2) {
    await page.evaluate(`scrollTo({ top: ${String(at)}, behavior: 'instant' })`);
    await page.evaluate('new Promise((done) => requestAnimationFrame(() => setTimeout(done, 20)))');
  }
  await page.evaluate("scrollTo({ top: 0, behavior: 'instant' })");
}

/** Opens a page of the list, hydrated and with all its blocks. The scenario is already set. */
export async function openSitePage(page: Page, target: SitePage): Promise<void> {
  if (target.phase) {
    await answerFixedEvent(page);
    await freezeLaunch(page, target.phase);
  }
  if (target.path === '/registro') {
    await ownAccountSession(page);
    await fakeTurnstile(page);
    await openRegister(page);
  } else {
    await page.goto(target.path, { waitUntil: 'networkidle' });
  }
  // By its name: the heading of the home page is the logo.
  await expect(page.getByRole('heading', { level: 1 })).toHaveAccessibleName(target.heading);
  if (target.path.startsWith('/wiki')) await whenHydrated(page);
  await seeEverything(page);
  await expect(page.getByRole('main').locator('[aria-busy="true"]')).toHaveCount(0);
  if (target.phase) {
    // The blocks below the fold arrive as they are seen, and the art of the hero on its own.
    await expect(page.getByRole('main').locator('mu-skeleton')).toHaveCount(0);
    await artLoaded(page);
    await page.waitForLoadState('networkidle');
  }
}
