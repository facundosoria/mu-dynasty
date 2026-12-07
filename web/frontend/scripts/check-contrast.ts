/**
 * Measures the WCAG contrast of the pairs of colours the design system declares
 * (05-sistema-de-diseno.md §1.4), laying translucent colours over their background.
 *
 * `npm run contrast` fails when a pair does not reach its minimum. `--table` prints the table
 * of `docs/design-system.md`.
 */
import { readFileSync } from 'node:fs';
import { resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

export interface Rgba {
  readonly r: number;
  readonly g: number;
  readonly b: number;
  readonly a: number;
}

export interface Pair {
  readonly text: string;
  /** The layers behind, from the bottom one, which is opaque. */
  readonly background: readonly string[];
  readonly minimum: number;
}

export interface Measure extends Pair {
  readonly ratio: number;
}

export type Palette = (name: string) => Rgba;

const HEX = /^#([0-9a-f]{6})$/i;
const RGB = /^rgb\(\s*(\d+)\s+(\d+)\s+(\d+)\s*(?:\/\s*([\d.]+)\s*)?\)$/;

export function parseColor(value: string): Rgba {
  const hex = HEX.exec(value)?.[1];
  if (hex) {
    const number = Number.parseInt(hex, 16);
    return { r: number >> 16, g: (number >> 8) & 0xff, b: number & 0xff, a: 1 };
  }
  const rgb = RGB.exec(value);
  if (rgb) {
    const [, r, g, b, a = '1'] = rgb;
    return { r: Number(r), g: Number(g), b: Number(b), a: Number(a) };
  }
  throw new Error(`Not a colour this script reads: ${value}`);
}

/** The colour seen when `top` is painted over the opaque `bottom`. */
export function composite(top: Rgba, bottom: Rgba): Rgba {
  const mix = (above: number, below: number): number => above * top.a + below * (1 - top.a);
  return { r: mix(top.r, bottom.r), g: mix(top.g, bottom.g), b: mix(top.b, bottom.b), a: 1 };
}

/** Relative luminance, as WCAG 2 defines it. */
export function luminance({ r, g, b }: Rgba): number {
  const linear = (channel: number): number => {
    const value = channel / 255;
    return value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4;
  };
  return 0.2126 * linear(r) + 0.7152 * linear(g) + 0.0722 * linear(b);
}

export function contrastRatio(first: Rgba, second: Rgba): number {
  const [light, dark] = [luminance(first), luminance(second)].sort((x, y) => y - x) as [
    number,
    number,
  ];
  return (light + 0.05) / (dark + 0.05);
}

type TokenTree = Readonly<Record<string, unknown>>;

function isTree(value: unknown): value is TokenTree {
  return typeof value === 'object' && value !== null;
}

/** Reads a colour of the token file by its name without `color.`, following references. */
export function paletteOf(source: TokenTree): Palette {
  const read = (path: string): string => {
    let node: unknown = source;
    for (const key of path.split('.')) node = isTree(node) ? node[key] : undefined;
    const value = isTree(node) ? node['$value'] : undefined;
    if (typeof value !== 'string') throw new Error(`There is no colour token ${path}`);
    const reference = /^\{(.+)\}$/.exec(value)?.[1];
    return reference ? read(reference) : value;
  };
  // A literal colour, such as a stop of a gradient, is accepted too.
  return (name) => parseColor(name.startsWith('#') ? name : read(`color.${name}`));
}

export function measure(palette: Palette, pair: Pair): Measure {
  const [base, ...layers] = pair.background.map(palette);
  if (!base) throw new Error(`The pair of ${pair.text} has no background`);
  const background = layers.reduce((below, layer) => composite(layer, below), base);
  const ratio = contrastRatio(composite(palette(pair.text), background), background);
  return { ...pair, ratio };
}

const TEXT = 4.5;
const NON_TEXT = 3;

const SURFACES: readonly (readonly string[])[] = [
  ['bg.page'],
  ['bg.section'],
  ['bg.page', 'bg.surface'],
];

function pairs(
  texts: readonly string[],
  backgrounds: readonly (readonly string[])[],
  minimum: number,
): Pair[] {
  return texts.flatMap((text) => backgrounds.map((background) => ({ text, background, minimum })));
}

/** The pairs of the architecture. */
export const REQUIRED: readonly Pair[] = [
  ...pairs(
    [
      'text.default',
      'text.body',
      'text.muted',
      'text.link',
      'text.accent',
      'text.rose',
      'text.success',
    ],
    SURFACES,
    TEXT,
  ),
  ...pairs(['text.dim'], [['bg.footer']], TEXT),
  ...pairs(['text.heading'], SURFACES, TEXT),
  // The darkest end of the gradient of the main button.
  ...pairs(['text.on-action'], [['#a688f5'], ['bg.tag']], TEXT),
  ...pairs(['text.heading'], [['#2a1a45'], ['#4a2f78']], TEXT),
  ...pairs(['border.neutral', 'focus.ring'], [['bg.page']], NON_TEXT),
  // The border that alone identifies a control. `border.strong` is left out on purpose: it
  // only outlines what its text already identifies, or what is no control at all.
  ...pairs(['border.control'], [...SURFACES, ['bg.page', 'bg.surface-quiet']], NON_TEXT),
];

/** Combinations the components of `shared/ui` add to the list of the architecture. */
export const COMPONENTS: readonly Pair[] = [
  ...pairs(['text.heading', 'text.default', 'text.link'], [['bg.page', 'bg.surface-quiet']], TEXT),
  ...pairs(['text.heading', 'text.muted'], [['bg.page', 'bg.surface-strong']], TEXT),
  ...pairs(['text.heading', 'text.muted'], [['bg.page', 'bg.strip']], TEXT),
  ...pairs(['status.maintenance'], SURFACES, TEXT),
  ...pairs(
    ['text.on-action'],
    [['border.active'], ['text.default'], ['text.success'], ['status.maintenance']],
    TEXT,
  ),
  ...pairs(['border.active', 'border.rose'], [['bg.page']], NON_TEXT),
  // A field inside a dialog, a drawer or a surface paints its border over its own fill.
  ...pairs(
    ['border.control'],
    [
      ['bg.section', 'bg.surface-quiet'],
      ['bg.page', 'bg.surface', 'bg.surface-quiet'],
    ],
    NON_TEXT,
  ),
];

export function keyOf({ text, background }: Pair): string {
  return `${text} on ${background.join(' + ')}`;
}

/** One sentence for each pair below its minimum. */
export function problems(measures: readonly Measure[]): string[] {
  return measures
    .filter(({ ratio, minimum }) => ratio < minimum)
    .map((measured) => {
      const ratio = measured.ratio.toFixed(2);
      return `${keyOf(measured)} is ${ratio}:1, below ${String(measured.minimum)}:1.`;
    });
}

export function table(measures: readonly Measure[]): string {
  const rows = measures.map((measured) => {
    const result = measured.ratio >= measured.minimum ? 'Pasa' : '**No llega**';
    const background = measured.background.map((layer) => `\`${layer}\``).join(' + ');
    return `| \`${measured.text}\` | ${background} | ${measured.ratio.toFixed(2)}:1 | ${String(measured.minimum)}:1 | ${result} |`;
  });
  return [
    '| Texto o borde | Fondo | Medido | Mínimo | Resultado |',
    '| --- | --- | --- | --- | --- |',
    ...rows,
  ].join('\n');
}

function main(): void {
  const file = resolve(import.meta.dirname, '../tokens/color.tokens.json');
  const palette = paletteOf(JSON.parse(readFileSync(file, 'utf8')) as TokenTree);
  const measures = [...REQUIRED, ...COMPONENTS].map((pair) => measure(palette, pair));
  if (process.argv.includes('--table')) console.log(table(measures));
  const found = problems(measures);
  for (const problem of found) console.error(problem);
  console.log(
    `check-contrast: ${String(measures.length)} pairs, ${String(found.length)} below their minimum.`,
  );
  if (found.length > 0) process.exitCode = 1;
}

if (import.meta.url === pathToFileURL(process.argv[1] ?? '').href) main();
