import { fireEvent, render, screen } from '@testing-library/angular';
import { Field } from '../field/field';
import { Slider, sliderFill } from './slider';

describe('Slider', () => {
  it.each([
    [5, 0, 10, 50],
    [-1, 0, 10, 0],
    [20, 0, 10, 100],
    [5, 5, 5, 0],
  ])('fills the track for %i between %i and %i', (value, min, max, expected) => {
    expect(sliderFill(value, min, max)).toBe(expected);
  });

  it('stays a native range and paints the filled part as it moves', async () => {
    const { fixture } = await render(
      `<mu-field label="Nivel">
         <input muSlider type="range" min="0" max="20" [value]="5" />
       </mu-field>`,
      { imports: [Field, Slider] },
    );
    await fixture.whenStable();
    const slider = screen.getByRole<HTMLInputElement>('slider', { name: 'Nivel' });
    expect(slider.style.getPropertyValue('--slider-fill')).toBe('25%');

    fireEvent.input(slider, { target: { value: '15' } });

    expect(slider.style.getPropertyValue('--slider-fill')).toBe('75%');
  });

  it('assumes the native limits when none are given', async () => {
    const { fixture } = await render(`<input muSlider type="range" aria-label="Volumen" />`, {
      imports: [Slider],
    });
    await fixture.whenStable();

    expect(screen.getByRole('slider').style.getPropertyValue('--slider-fill')).toBe('50%');
  });
});
