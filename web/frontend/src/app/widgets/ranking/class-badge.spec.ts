import type { ClassFamily } from '@data-access/models';
import { render, screen } from '@testing-library/angular';
import { buildCharacterClass } from '../../../testing/factories';
import { ClassBadge } from './class-badge';
import { CLASS_FAMILY_LABELS } from './class-family-labels';
import { CLASS_ICONS } from './class-icons';

const FAMILIES = Object.keys(CLASS_FAMILY_LABELS) as ClassFamily[];

describe('ClassBadge', () => {
  it('shows the name of the evolution next to a decorative icon', async () => {
    const { container } = await render(ClassBadge, {
      inputs: { characterClass: buildCharacterClass() },
    });

    expect(screen.getByText('High Elf').classList).not.toContain('mu-sr-only');
    const icon = container.querySelector('mu-class-icon');
    expect(icon?.getAttribute('aria-hidden')).toBe('true');
  });

  it('keeps the name for a screen reader when it shows the icon alone', async () => {
    await render(ClassBadge, {
      inputs: { characterClass: buildCharacterClass(), display: 'icon' },
    });

    expect(screen.getByText('High Elf').classList).toContain('mu-sr-only');
  });

  it.each(FAMILIES)('draws the icon of the %s family', async (family) => {
    const { container } = await render(ClassBadge, {
      inputs: { characterClass: buildCharacterClass({ family }) },
    });

    const paths = [...container.querySelectorAll('path')];
    expect(paths.map((path) => path.getAttribute('d'))).toEqual(CLASS_ICONS[family]);
  });

  it('has a drawing of its own for each of the seven families', () => {
    expect(FAMILIES).toHaveLength(7);
    expect(new Set(FAMILIES.map((family) => CLASS_ICONS[family].join())).size).toBe(7);
  });
});
