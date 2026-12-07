import { FIRE_EMBERS, FIRE_TONGUES } from './hero-fire.data';

/** The layer of the wings in the approved design. */
const WIDTH = 670;
const HEIGHT = 660;

const percent = (value: number, total: number): number => (value / total) * 100;

describe('hero fire', () => {
  it('has the fourteen tongues and the twenty eight embers of the design', () => {
    expect(FIRE_TONGUES).toHaveLength(14);
    expect(FIRE_EMBERS).toHaveLength(28);
  });

  // cx, cy, duration, delay of the design.
  it.each([
    [0, 529, 26, 2.6, 0],
    [5, 590, 148, 3.05, 1.2],
    [13, 114, 46, 3.05, 1.29],
  ])('places tongue %i in per cent of the layer', (index, cx, cy, duration, delay) => {
    const tongue = FIRE_TONGUES[index];

    expect(tongue?.left).toBeCloseTo(percent(cx, WIDTH), 2);
    expect(tongue?.top).toBeCloseTo(percent(cy, HEIGHT), 2);
    expect(tongue).toMatchObject({ duration, delay });
  });

  // cx, cy, r, duration, delay, dx of the design.
  it.each([
    [0, 529, 26, 1.8, 5.47, -0.4, -2],
    [11, 598, 148, 2.1, 3.92, -2.86, 1],
    [27, 120, 46, 1.9, 5.48, -0.3, 6],
  ])('places ember %i in per cent of the layer', (index, cx, cy, r, duration, delay, dx) => {
    const ember = FIRE_EMBERS[index];

    expect(ember?.left).toBeCloseTo(percent(cx, WIDTH), 2);
    expect(ember?.top).toBeCloseTo(percent(cy, HEIGHT), 2);
    expect(ember?.size).toBeCloseTo(percent(2 * r, WIDTH), 2);
    expect(ember?.drift).toBeCloseTo(percent(dx, WIDTH), 2);
    expect(ember).toMatchObject({ duration, delay });
  });
});
