import { render } from '@testing-library/angular';
import { RollingDigit } from './rolling-digit';

describe('RollingDigit', () => {
  it('shows a first value still, and slides from the old one to a new one', async () => {
    const { container, rerender, fixture } = await render(RollingDigit, {
      inputs: { value: '4' },
    });
    const faces = (): string[] =>
      Array.from(container.querySelectorAll('.face'), (face) => face.textContent);

    expect(faces()).toEqual(['4']);
    expect(container.querySelector('.is-rolling')).toBeNull();

    await rerender({ inputs: { value: '3' } });
    fixture.detectChanges();

    expect(faces()).toEqual(['4', '3']);
    expect(container.querySelectorAll('.strip.is-rolling')).toHaveLength(1);
  });
});
