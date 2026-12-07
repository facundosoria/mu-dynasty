import { render } from '@testing-library/angular';
import { Skeleton } from './skeleton';

async function show(template: string) {
  const { container } = await render(template, { imports: [Skeleton] });
  const skeleton = container.querySelector('mu-skeleton');
  if (!skeleton) throw new Error('The template drew no skeleton');
  return { skeleton, pieces: skeleton.querySelectorAll('.piece').length };
}

describe('Skeleton', () => {
  it('is one hidden line of text by default', async () => {
    const { skeleton, pieces } = await show('<mu-skeleton />');

    expect(skeleton.getAttribute('aria-hidden')).toBe('true');
    expect(skeleton.getAttribute('data-shape')).toBe('text');
    expect(pieces).toBe(1);
  });

  it.each([
    ['<mu-skeleton lines="3" />', 3],
    ['<mu-skeleton lines="0" />', 1],
    ['<mu-skeleton shape="block" lines="3" />', 1],
    ['<mu-skeleton shape="circle" />', 1],
  ])('draws %s with %i pieces', async (template, expected) => {
    expect((await show(template)).pieces).toBe(expected);
  });
});
