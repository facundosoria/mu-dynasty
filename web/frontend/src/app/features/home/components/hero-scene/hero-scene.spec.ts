import { DeferBlockBehavior } from '@angular/core/testing';
import { render } from '@testing-library/angular';
import { HERO_ART, type HeroArt } from './hero-art';
import { HeroScene } from './hero-scene';

const NO_ART: HeroArt = { wings: false, bolts: false, fog: false };

async function show(art: HeroArt = HERO_ART, entering = false) {
  const { container, fixture } = await render(HeroScene, {
    inputs: { art, entering },
    deferBlockBehavior: DeferBlockBehavior.Playthrough,
  });
  await fixture.whenStable();
  fixture.detectChanges();
  const count = (selector: string): number => container.querySelectorAll(selector).length;
  return { host: fixture.nativeElement as HTMLElement, count };
}

describe('HeroScene', () => {
  it('is decoration for assistive technology', async () => {
    const { host } = await show();

    expect(host.getAttribute('aria-hidden')).toBe('true');
  });

  it('draws every layer of the art by default', async () => {
    const { count } = await show();

    expect(HERO_ART).toEqual({ wings: true, bolts: true, fog: true });
    expect(count('.hero__tongue.mu-motion-only')).toBe(14);
    expect(count('.hero__ember.mu-motion-only')).toBe(28);
    expect(count('.hero__bolt-group')).toBe(4);
    expect(count('.hero__glint')).toBe(12);
    expect(count('.hero__texture, .hero__aura, .hero__flash, .hero__fog')).toBe(4);
    expect(count('.hero__bolts.mu-motion-only, .hero__flash.mu-motion-only')).toBe(2);
  });

  it('is complete with the landscape and the veil alone', async () => {
    const { count } = await show(NO_ART);

    expect(count('mu-picture img[fetchpriority="high"]')).toBe(1);
    expect(count('.hero__veil, .hero__tint')).toBe(2);
    expect(count('img')).toBe(1);
    expect(count('i, svg, .hero__fog, .hero__flash')).toBe(0);
  });

  it.each([
    ['wings', '.hero__tongue'],
    ['bolts', '.hero__bolts'],
    ['fog', '.hero__fog'],
  ] as const)('turns the %s on by themselves', async (layer, selector) => {
    const { count } = await show({ ...NO_ART, [layer]: true });

    expect(count(selector)).toBeGreaterThan(0);
  });

  it.each([
    [false, 0],
    [true, 1],
  ])('makes the entrance only when asked (%s)', async (entering, layers) => {
    const { count } = await show(HERO_ART, entering);

    expect(count('.mu-enter-fade')).toBe(layers);
  });

  it('writes no style attribute', async () => {
    const { count } = await show();

    expect(count('[style]')).toBe(0);
  });
});
