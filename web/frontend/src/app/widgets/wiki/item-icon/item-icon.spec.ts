import { fireEvent, render, screen } from '@testing-library/angular';
import { ItemIcon, iconCanvas } from './item-icon';

const ARMOR = { width: 2, height: 3 };

describe('iconCanvas', () => {
  it.each([
    [
      { width: 1, height: 1 },
      { width: 120, height: 126 },
    ],
    [ARMOR, { width: 160, height: 210 }],
  ])('measures the canvas of %o', (cells, canvas) => {
    expect(iconCanvas(cells)).toEqual(canvas);
  });
});

describe('ItemIcon', () => {
  const show = (inputs: Record<string, unknown> = {}) =>
    render(ItemIcon, { inputs: { src: '/a.png', alt: 'Dragon Armor', cells: ARMOR, ...inputs } });

  it('reserves the proportion of the canvas before the image loads', async () => {
    await show();

    const image = screen.getByRole('img', { name: 'Dragon Armor' });
    expect(image.getAttribute('width')).toBe('160');
    expect(image.getAttribute('height')).toBe('210');
    expect(image.getAttribute('loading')).toBe('lazy');
    expect(image.getAttribute('decoding')).toBe('async');
  });

  it('loads the large icon at once', async () => {
    await show({ size: 'lg' });

    expect(screen.getByRole('img').getAttribute('loading')).toBe('eager');
  });

  it('leaves a neutral mark, with the name, when the image fails', async () => {
    const { fixture } = await show();
    const host = fixture.nativeElement as HTMLElement;

    fireEvent.error(screen.getByRole('img'));
    fixture.detectChanges();

    expect(host.classList.contains('is-broken')).toBe(true);
    expect(host.getAttribute('role')).toBe('img');
    expect(host.getAttribute('aria-label')).toBe('Dragon Armor');

    // Another source gets another chance.
    fixture.componentRef.setInput('src', '/b.png');
    fixture.detectChanges();
    expect(host.classList.contains('is-broken')).toBe(false);
    expect(host.getAttribute('role')).toBeNull();
  });

  it('keeps a decorative icon out of the accessibility tree when it fails', async () => {
    const { fixture, container } = await show({ alt: '' });
    const image = container.querySelector('img');
    if (!image) throw new Error('No image');

    fireEvent.error(image);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).getAttribute('role')).toBeNull();
  });
});
