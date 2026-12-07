/**
 * Converts the art of the hero (`art-src/hero/`) into what the site publishes under
 * `public/img/hero/`: the landscape and the texture of the wings in AVIF and WebP, and the aura
 * of the wings as a static SVG drawn from their outlines. The results are versioned, so this
 * only runs when the art changes.
 */
import { mkdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import sharp from 'sharp';

const ROOT = fileURLToPath(new URL('..', import.meta.url));
const SOURCES = join(ROOT, 'art-src', 'hero');
const OUTPUT = join(ROOT, 'public', 'img', 'hero');

/** The widths `mu-picture` asks for. The original is 2000 px wide: the last one is upscaled. */
const STORM_WIDTHS = [640, 1280, 1920, 2560] as const;
const WINGS_WIDTHS = [640, 1280] as const;
const QUALITY = { avif: 50, webp: 74 } as const;

export interface WingOutlines {
  readonly red: { readonly paths: readonly string[] };
  readonly green: { readonly paths: readonly string[] };
}

interface Stroke {
  readonly colour: string;
  readonly width: number;
  readonly opacity: number;
}

/** A pass of the aura: the outlines filled or stroked, then blurred. */
interface Pass {
  readonly blur: number;
  /** Room around the drawing the blur needs, in per cent. */
  readonly margin: number;
  readonly opacity: number;
  readonly green: string | Stroke;
  readonly red: string | Stroke;
}

/** The three passes of the approved design (Apertura.dc.html), with its colours. */
const PASSES: readonly Pass[] = [
  { blur: 14, margin: 30, opacity: 0.35, green: '#2cff94', red: '#ff3a10' },
  {
    blur: 7,
    margin: 20,
    opacity: 1,
    green: { colour: '#3dffa0', width: 10, opacity: 0.7 },
    red: { colour: '#ff4a1c', width: 11, opacity: 0.8 },
  },
  {
    blur: 1.6,
    margin: 20,
    opacity: 1,
    green: { colour: '#6dffbc', width: 2.6, opacity: 0.75 },
    red: { colour: '#ff7a3c', width: 2.8, opacity: 0.8 },
  },
];

function shapes(paths: readonly string[], paint: string | Stroke): string {
  const attributes =
    typeof paint === 'string'
      ? `fill="${paint}"`
      : `stroke="${paint.colour}" stroke-width="${String(paint.width)}" stroke-opacity="${String(paint.opacity)}"`;
  return paths.map((d) => `<path d="${d}" ${attributes}/>`).join('\n');
}

/** The aura of the wings, on the 670 × 660 drawing their outlines were taken from. */
export function auraSvg({ green, red }: WingOutlines): string {
  const filters = PASSES.map(({ blur, margin }, index) => {
    const offset = `-${String(margin)}%`;
    const size = `${String(100 + 2 * margin)}%`;
    return `<filter id="blur${String(index)}" x="${offset}" y="${offset}" width="${size}" height="${size}"><feGaussianBlur stdDeviation="${String(blur)}"/></filter>`;
  });
  const passes = PASSES.map((pass, index) => {
    const fill = typeof pass.green === 'string' ? '' : ' fill="none"';
    return [
      `<g filter="url(#blur${String(index)})" opacity="${String(pass.opacity)}"${fill}>`,
      shapes(green.paths, pass.green),
      shapes(red.paths, pass.red),
      '</g>',
    ].join('\n');
  });
  return [
    '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 670 660" width="670" height="660">',
    `<defs>${filters.join('\n')}</defs>`,
    '<g opacity="0.55" stroke-linejoin="round">',
    ...passes,
    '</g>',
    '</svg>',
    '',
  ].join('\n');
}

function report(file: string): void {
  console.log(`${file.slice(ROOT.length)}  ${(statSync(file).size / 1024).toFixed(1)} KB`);
}

async function convert(source: string, name: string, widths: readonly number[]): Promise<void> {
  for (const width of widths) {
    for (const format of ['avif', 'webp'] as const) {
      const file = join(OUTPUT, `${name}-${String(width)}.${format}`);
      await sharp(join(SOURCES, source))
        .resize({ width })
        .toFormat(format, { quality: QUALITY[format] })
        .toFile(file);
      report(file);
    }
  }
}

async function build(): Promise<void> {
  mkdirSync(OUTPUT, { recursive: true });
  await convert('fondo-tormenta-sin-firma.jpg', 'storm', STORM_WIDTHS);
  await convert('alas-textura.webp', 'wings', WINGS_WIDTHS);
  const outlines = JSON.parse(
    readFileSync(join(SOURCES, 'alas-contornos.json'), 'utf8'),
  ) as WingOutlines;
  const aura = join(OUTPUT, 'aura.svg');
  // CRLF, as the rest of the text of the project.
  writeFileSync(aura, auraSvg(outlines).replaceAll('\n', '\r\n'));
  report(aura);
}

if (import.meta.url === pathToFileURL(process.argv[1] ?? '').href) await build();
