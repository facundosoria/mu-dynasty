import { render } from '@testing-library/angular';
import { Ornament } from './ornament';

describe('Ornament', () => {
  it.each([
    ['diamond', '◆'],
    ['line', ''],
  ])('draws a decorative %s', async (variant, text) => {
    const { container } = await render(`<mu-ornament variant="${variant}" />`, {
      imports: [Ornament],
    });
    const ornament = container.querySelector('mu-ornament');

    expect(ornament?.getAttribute('aria-hidden')).toBe('true');
    expect(ornament?.textContent.trim()).toBe(text);
  });
});
