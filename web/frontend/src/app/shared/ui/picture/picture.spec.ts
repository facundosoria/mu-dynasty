import { render, screen } from '@testing-library/angular';
import { Picture } from './picture';

async function show(priority: boolean) {
  const { container } = await render(
    `<mu-picture name="hero" alt="Paisaje" sizes="100vw" width="1920" height="1080"
      [priority]="${String(priority)}" />`,
    { imports: [Picture] },
  );
  return { container, image: screen.getByRole('img', { name: 'Paisaje' }) };
}

describe('Picture', () => {
  it('offers AVIF and then WebP in every width, with its size', async () => {
    const { container, image } = await show(false);

    const sources = Array.from(container.querySelectorAll('source'), (source) => [
      source.getAttribute('type'),
      source.getAttribute('srcset'),
    ]);
    expect(sources).toEqual(
      ['avif', 'webp'].map((format) => [
        `image/${format}`,
        [640, 1280, 1920, 2560]
          .map((width) => `/img/hero-${String(width)}.${format} ${String(width)}w`)
          .join(', '),
      ]),
    );
    expect(image.getAttribute('src')).toBe('/img/hero-1280.webp');
    expect(image.getAttribute('width')).toBe('1920');
    expect(image.getAttribute('height')).toBe('1080');
    expect(image.getAttribute('sizes')).toBe('100vw');
    expect(image.getAttribute('loading')).toBe('lazy');
    expect(image.hasAttribute('fetchpriority')).toBe(false);
  });

  it('fetches a priority image first and never lazily', async () => {
    const { image } = await show(true);

    expect(image.getAttribute('fetchpriority')).toBe('high');
    expect(image.hasAttribute('loading')).toBe(false);
  });
});
