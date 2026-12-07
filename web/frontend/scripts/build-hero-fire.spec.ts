import { describe, expect, it } from 'vitest';
import { BOLTS, GLINTS } from '../src/app/features/home/components/hero-scene/hero-bolts.data';
import {
  FIRE_EMBERS,
  FIRE_TONGUES,
} from '../src/app/features/home/components/hero-scene/hero-fire.data';
import { fireCss, stormCss } from './build-hero-fire';

describe('fire of the hero', () => {
  const css = fireCss(FIRE_TONGUES, FIRE_EMBERS);

  it('writes one rule for each particle', () => {
    expect(css.match(/\.hero__tongue:nth-child\(\d+\)/g)).toHaveLength(14);
    expect(css.match(/\.hero__ember:nth-child\(\d+\)/g)).toHaveLength(28);
  });

  it('places and times a particle', () => {
    expect(css).toContain(
      [
        '  .hero__ember:nth-child(1) {',
        '    inset-inline-start: 78.955%;',
        '    inset-block-start: 3.939%;',
        '    animation-duration: 5.47s;',
        '    animation-delay: -0.4s;',
        '    inline-size: 0.537cqi;',
        '    --drift: -0.299cqi;',
        '  }',
      ].join('\n'),
    );
  });
});

describe('storm of the hero', () => {
  const css = stormCss(BOLTS, GLINTS);

  it('times each bolt and each glint with the data', () => {
    expect(css.match(/\.hero__bolt-group:nth-child\(\d+\)/g)).toHaveLength(BOLTS.length);
    expect(css.match(/\.hero__glint:nth-child\(\d+\)/g)).toHaveLength(GLINTS.length);
    expect(css).toContain(
      '  .hero__bolt-group:nth-child(2) {\n    --period: 9s;\n    --wait: 3.5s;\n  }',
    );
  });

  it('gives the sky its periods', () => {
    expect(css).toContain('--hero-flash-period: 11s;\n    --hero-drift-period: 20s;');
  });
});
