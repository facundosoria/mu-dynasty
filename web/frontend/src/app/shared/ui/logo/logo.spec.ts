import { render, screen } from '@testing-library/angular';
import { Logo, type LogoVariant } from './logo';

function referencesOf(svg: Element): string[] {
  return Array.from(svg.querySelectorAll('[fill^="url("], [stroke^="url("], [mask^="url("]'))
    .flatMap((node) => ['fill', 'stroke', 'mask'].map((name) => node.getAttribute(name) ?? ''))
    .filter((value) => value.startsWith('url('));
}

describe('Logo', () => {
  it.each([
    ['full', 'MU Dynasty · Reforge'],
    ['horizontal', 'MU Dynasty · Reforge'],
    ['emblem', 'MU Dynasty'],
    ['mono', 'MU Dynasty · Reforge'],
  ] as const)('draws the %s variant inline, named %s', async (variant: LogoVariant, name) => {
    await render(`<mu-logo variant="${variant}" />`, { imports: [Logo] });

    const svg = screen.getByRole('img', { name });

    expect(svg.tagName.toLowerCase()).toBe('svg');
    expect(svg.querySelectorAll('.wing')).toHaveLength(2);
    expect(svg.querySelector('.aura')).toBeNull();
    const references = referencesOf(svg);
    expect(references.length).toBeGreaterThan(0);
    for (const reference of references) {
      expect(svg.querySelector(`#${reference.slice(5, -1)}`)).not.toBeNull();
    }
  });

  it('keeps the ids of two logos apart', async () => {
    const { container } = await render('<mu-logo /><mu-logo />', { imports: [Logo] });

    const ids = Array.from(container.querySelectorAll('[id]'), (node) => node.id);

    expect(ids.length).toBeGreaterThan(0);
    expect(new Set(ids).size).toBe(ids.length);
  });

  it.each([
    ['full', 1],
    ['emblem', 1],
    ['horizontal', 0],
    ['mono', 0],
  ])('brings the %s logo to life', async (variant, auras) => {
    const { container } = await render(`<mu-logo variant="${variant}" animated />`, {
      imports: [Logo],
    });

    expect(container.querySelector('mu-logo')?.classList).toContain('is-animated');
    expect(container.querySelectorAll('.aura')).toHaveLength(auras);
  });
});
