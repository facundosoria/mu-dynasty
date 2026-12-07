import { fireEvent, render, screen } from '@testing-library/angular';
import { Toggle } from './toggle';

describe('Toggle', () => {
  it('tells and changes its pressed state', async () => {
    const changes: boolean[] = [];
    const { fixture } = await render(
      `<button mu-toggle (pressedChange)="changed($event)">Excellent</button>`,
      {
        imports: [Toggle],
        componentProperties: { changed: (value: boolean) => changes.push(value) },
      },
    );
    const button = screen.getByRole('button', { name: 'Excellent', pressed: false });

    fireEvent.click(button);
    await fixture.whenStable();
    expect(button.getAttribute('aria-pressed')).toBe('true');

    fireEvent.click(button);
    await fixture.whenStable();
    expect(changes).toEqual([true, false]);
  });

  it('does not submit forms unless asked to, and respects disabled', async () => {
    const changes: boolean[] = [];
    await render(
      `<button mu-toggle>Uno</button>
       <button mu-toggle type="submit">Dos</button>
       <button mu-toggle disabled (pressedChange)="changed($event)">Tres</button>`,
      {
        imports: [Toggle],
        componentProperties: { changed: (value: boolean) => changes.push(value) },
      },
    );

    expect(screen.getByRole('button', { name: 'Uno' }).getAttribute('type')).toBe('button');
    expect(screen.getByRole('button', { name: 'Dos' }).getAttribute('type')).toBe('submit');
    screen.getByRole('button', { name: 'Tres' }).click();
    expect(changes).toEqual([]);
  });
});
