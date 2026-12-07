import { render, screen } from '@testing-library/angular';
import { StrengthMeter } from './strength-meter';

describe('StrengthMeter', () => {
  it.each([0, 2, 4])('says the strength in text and fills %i segments', async (score) => {
    const { container } = await render(StrengthMeter, {
      inputs: { score: score as 0 | 2 | 4, label: `Nivel ${String(score)}` },
    });

    expect(screen.getByRole('status').textContent).toBe(`Nivel ${String(score)}`);
    expect(container.querySelectorAll('.meter__segment')).toHaveLength(4);
    expect(container.querySelectorAll('.is-active')).toHaveLength(score);
    expect(container.getAttribute('data-score')).toBe(String(score));
  });
});
