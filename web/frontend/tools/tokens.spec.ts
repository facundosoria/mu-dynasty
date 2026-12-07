import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';

const css = readFileSync(join(import.meta.dirname, '../src/styles/tokens.generated.css'), 'utf8');

const group = (prefix: string, names: string): string[] =>
  names.split(' ').map((name) => `--mu-${prefix}-${name}`);

/** Every token of 05-sistema-de-diseno.md §1 and 02-frontend.md §7.2. */
const EXPECTED = [
  ...group(
    'color-palette',
    'obsidian night abyss ink violet-deep violet-mid violet amethyst-strong amethyst amethyst-light amethyst-pale rose rose-light white-violet silver mist-bright mist mist-body mist-soft mist-dim green amber',
  ),
  ...group(
    'color-bg',
    'page section footer header surface surface-strong surface-quiet strip announcement action tag',
  ),
  ...group(
    'color-text',
    'heading default body muted dim link link-hover accent rose on-action success',
  ),
  ...group('color-border', 'subtle default strong control neutral active rose'),
  '--mu-color-focus-ring',
  ...group('color-glow', 'outer inner inner-soft'),
  ...group('color-status', 'online offline maintenance'),
  ...group('color-item', 'excellent ancient'),
  ...group('font-family', 'display body'),
  ...group('font-weight', 'light regular semibold display-medium display-bold'),
  ...group(
    'font-size',
    'display-xl display-lg display-md heading-lg heading-md heading-sm body-lg body body-compact ui ui-sm label',
  ),
  ...group('font-line', 'tight heading body'),
  ...group('font-tracking', 'nav button label eyebrow'),
  ...group('space', '1 2 3 4 5 6 7 8 10 12 14 16 20 24'),
  ...group('size', 'gutter content prose header announcement bottom-bar touch hero section-gap'),
  ...group('breakpoint', 'sm md lg xl 2xl'),
  ...group('shape-cut', 'sm md lg xl'),
  '--mu-shape-border',
  ...group('shape-focus', 'width offset'),
  ...group('glow', 'button cell hover'),
  ...group('layer', 'base raised sticky overlay toast'),
  ...group('duration', 'instant quick base slow entrance'),
  ...group('ease', 'out-soft in-out emphasis'),
  '--mu-distance-rise',
  '--mu-parallax-max',
];

const values = new Map(
  [...css.matchAll(/^\s*(--mu-[a-z0-9-]+):\s*(.+);\r?$/gm)].map((match) => [
    match[1] ?? '',
    match[2] ?? '',
  ]),
);

describe('design tokens', () => {
  it('generates exactly the tokens of the architecture', () => {
    expect([...values.keys()].sort()).toEqual([...EXPECTED].sort());
  });

  it('declares them in the tokens layer', () => {
    expect(css).toMatch(/@layer tokens \{\s*:root \{/);
  });

  it.each([
    ['--mu-color-bg-page', '#0b0912'],
    ['--mu-color-text-rose', '#e8a2b8'],
    ['--mu-font-size-display-xl', 'clamp(4rem, 2.67rem + 5.93vw, 6.5rem)'],
    ['--mu-glow-button', '0 0 16px rgb(183 155 255 / 0.3), inset 0 0 10px rgb(183 155 255 / 0.2)'],
    ['--mu-ease-out-soft', 'cubic-bezier(.2, .7, .3, 1)'],
  ])('resolves %s', (name, value) => {
    expect(values.get(name)).toBe(value);
  });

  it('declares the breakpoints as custom media', () => {
    expect(css).toContain('@custom-media --mu-md (min-width: 768px);');
  });
});
