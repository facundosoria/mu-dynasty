import { fireEvent, render, screen } from '@testing-library/angular';
import { LoginNameSuggestions } from './login-name-suggestions';

describe('LoginNameSuggestions', () => {
  it('offers each name as a button that picks it', async () => {
    const picked: string[] = [];
    await render(LoginNameSuggestions, {
      inputs: { suggestions: ['korven02', 'korven77'] },
      on: { pick: (name: string) => picked.push(name) },
    });
    const list = screen.getByRole('list', { name: 'Usuarios sugeridos' });

    fireEvent.click(screen.getByRole('button', { name: 'korven77' }));

    expect(list.querySelectorAll('button')).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'korven02' }).getAttribute('type')).toBe('button');
    expect(picked).toEqual(['korven77']);
  });
});
