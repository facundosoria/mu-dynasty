import { fireEvent, render, screen } from '@testing-library/angular';
import { Chip } from './chip';

describe('Chip', () => {
  it('toggles and tells its owner', async () => {
    const changed = vi.fn();
    await render('<button mu-chip (selectedChange)="changed($event)">Clases</button>', {
      imports: [Chip],
      componentProperties: { changed },
    });
    const chip = screen.getByRole('button', { name: 'Clases', pressed: false });
    expect(chip.getAttribute('type')).toBe('button');

    fireEvent.click(chip);

    expect(screen.getByRole('button', { name: 'Clases', pressed: true })).toBe(chip);
    expect(chip.querySelector('mu-icon')).not.toBeNull();
    expect(changed).toHaveBeenLastCalledWith(true);

    fireEvent.click(chip);

    expect(changed).toHaveBeenLastCalledWith(false);
    expect(chip.querySelector('mu-icon')).toBeNull();
  });

  it('does not toggle while disabled', async () => {
    await render('<button mu-chip [selected]="true" disabled>Fijo</button>', { imports: [Chip] });
    const chip = screen.getByRole('button', { name: 'Fijo', pressed: true });

    chip.click();

    expect(chip.getAttribute('aria-pressed')).toBe('true');
  });
});
