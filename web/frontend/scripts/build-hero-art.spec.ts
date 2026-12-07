import { readFileSync } from 'node:fs';
import { describe, expect, it } from 'vitest';
import { type WingOutlines, auraSvg } from './build-hero-art';

const read = (path: string): string => readFileSync(new URL(path, import.meta.url), 'utf8');

describe('aura of the wings', () => {
  const outlines = JSON.parse(read('../art-src/hero/alas-contornos.json')) as WingOutlines;
  const svg = auraSvg(outlines);

  it('draws every outline in each of the three passes', () => {
    const paths = outlines.green.paths.length + outlines.red.paths.length;

    expect(svg.match(/<path /g)).toHaveLength(3 * paths);
    expect(svg.match(/<feGaussianBlur /g)).toHaveLength(3);
  });

  it('writes no style attribute', () => {
    expect(svg).not.toContain('style=');
  });

  it('is what the site publishes', () => {
    expect(read('../public/img/hero/aura.svg').replaceAll('\r\n', '\n')).toBe(svg);
  });
});
