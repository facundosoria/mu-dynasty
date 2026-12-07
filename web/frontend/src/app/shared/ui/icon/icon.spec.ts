import { render } from '@testing-library/angular';
import { Icon } from './icon';
import { ICONS, type IconName } from './icons';

const NAMES = Object.keys(ICONS) as IconName[];

async function show(template: string) {
  const { container } = await render(template, { imports: [Icon] });
  const icon = container.querySelector('mu-icon');
  if (!icon) throw new Error('The template drew no icon');
  return icon;
}

describe('Icon', () => {
  it('has the whole initial set', () => {
    expect(NAMES).toEqual([
      'download',
      'discord',
      'whatsapp',
      'calendar',
      'close',
      'menu',
      'search',
      'chevron-down',
      'chevron-right',
      'arrow-up',
      'copy',
      'check',
      'external',
      'alert',
      'info',
      'clock',
      'scroll',
      'shield',
      'sword',
      'crown',
      'users',
      'offline',
      'refresh',
      'eye',
      'eye-off',
      'filter',
      'share',
      'heart',
    ]);
  });

  it('is hidden from assistive technology and takes the current colour', async () => {
    const icon = await show('<mu-icon name="download" />');

    expect(icon.getAttribute('aria-hidden')).toBe('true');
    expect(icon.getAttribute('data-size')).toBe('md');
    const svg = icon.querySelector('svg');
    expect(svg?.getAttribute('stroke')).toBe('currentColor');
    expect(svg?.getAttribute('stroke-width')).toBe('1.8');
    expect(icon.querySelector('path')?.getAttribute('d')).toBe(ICONS.download.paths[0]);
  });

  it('draws the circles of a drawing, filled where it says so', async () => {
    const icon = await show('<mu-icon name="discord" size="lg" />');

    expect(icon.getAttribute('data-size')).toBe('lg');
    const circles = icon.querySelectorAll('circle');
    expect(circles).toHaveLength(2);
    expect(circles[0]?.getAttribute('fill')).toBe('currentColor');
  });

  it('leaves the other circles hollow', async () => {
    const icon = await show('<mu-icon name="search" size="sm" />');

    expect(icon.querySelector('circle')?.hasAttribute('fill')).toBe(false);
  });
});
