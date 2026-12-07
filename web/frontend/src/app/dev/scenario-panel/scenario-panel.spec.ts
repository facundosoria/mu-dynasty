import { CookieService, PageService } from '@core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ScenarioPanel } from './scenario-panel';

async function show(active: string | null = null) {
  const cookies = { read: vi.fn(() => active), write: vi.fn() };
  const page = { reload: vi.fn() };
  await render(ScenarioPanel, {
    providers: [
      { provide: CookieService, useValue: cookies },
      { provide: PageService, useValue: page },
    ],
  });
  const toggle = screen.getByRole('button', { name: 'Escenarios' });
  return { cookies, page, toggle };
}

describe('ScenarioPanel', () => {
  it('starts closed', async () => {
    const { toggle } = await show();

    expect(toggle.getAttribute('aria-expanded')).toBe('false');
    expect(screen.queryByRole('list')).toBeNull();
  });

  it('lists the fourteen scenarios and marks the active one', async () => {
    const { toggle } = await show('live');

    fireEvent.click(toggle);

    expect(screen.getAllByRole('listitem')).toHaveLength(14);
    expect(screen.getByRole('button', { pressed: true }).textContent).toContain('live');
  });

  it('marks the default scenario without a cookie', async () => {
    const { toggle } = await show();

    fireEvent.click(toggle);

    expect(screen.getByRole('button', { pressed: true }).textContent).toContain('pre-launch');
  });

  it('stores the chosen scenario and reloads', async () => {
    const { toggle, cookies, page } = await show();
    fireEvent.click(toggle);

    fireEvent.click(screen.getByRole('button', { name: /^errors/ }));

    expect(cookies.write).toHaveBeenCalledWith('mu_scenario', 'errors');
    expect(page.reload).toHaveBeenCalled();
  });

  it('closes with Escape and returns the focus to its button', async () => {
    const { toggle } = await show();
    fireEvent.keyDown(toggle, { key: 'Escape' });
    fireEvent.click(toggle);

    fireEvent.keyDown(screen.getByRole('button', { name: /^slow/ }), { key: 'Escape' });

    expect(screen.queryByRole('list')).toBeNull();
    expect(toggle.ownerDocument.activeElement).toBe(toggle);
  });
});
