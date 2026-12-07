import { render, screen } from '@testing-library/angular';
import { OnlineDot } from './online-dot';

describe('OnlineDot', () => {
  it.each([
    [true, 'En línea'],
    [false, 'Desconectado'],
  ])('says in words whether it is online: %s', async (online, text) => {
    const { container } = await render(OnlineDot, { inputs: { online } });

    expect(screen.getByText(text).classList).toContain('mu-sr-only');
    expect(container.dataset['online']).toBe(String(online));
  });
});
