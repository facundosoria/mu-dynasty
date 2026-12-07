import { fireEvent, render, screen } from '@testing-library/angular';
import { Tab, Tabs, tabKeyTarget } from './tabs';

const { document } = globalThis;

async function setup(selected = 'level') {
  const changes: string[] = [];
  const view = await render(
    `<mu-tabs label="Ranking" [selected]="selected" (selectedChange)="changed($event)">
       <mu-tab value="level" label="Nivel"><p>Por nivel</p></mu-tab>
       <mu-tab value="resets" label="Resets"><p>Por resets</p></mu-tab>
       <mu-tab value="guilds" label="Guilds"><p>Por guild</p></mu-tab>
     </mu-tabs>`,
    {
      imports: [Tabs, Tab],
      componentProperties: { selected, changed: (value: string) => changes.push(value) },
    },
  );
  await view.fixture.whenStable();
  const tab = (name: string) => screen.getByRole('tab', { name });
  const press = async (from: string, key: string) => {
    fireEvent.keyDown(tab(from), { key });
    await view.fixture.whenStable();
  };
  const selectedName = () => screen.getByRole('tab', { selected: true }).textContent.trim();
  return { ...view, changes, tab, press, selectedName };
}

describe('Tabs', () => {
  it('names the list and links the selected tab with its panel', async () => {
    const { tab } = await setup();

    expect(screen.getByRole('tablist', { name: 'Ranking' })).toBeTruthy();
    const panel = screen.getByRole('tabpanel', { name: 'Nivel' });
    expect(tab('Nivel').getAttribute('aria-controls')).toBe(panel.id);
    expect(panel.getAttribute('tabindex')).toBe('0');
    expect(tab('Resets').hasAttribute('aria-controls')).toBe(false);
  });

  it('renders only the content of the selected tab, also when it comes back', async () => {
    const { tab, fixture } = await setup();
    expect(screen.queryByText('Por resets')).toBeNull();

    fireEvent.click(tab('Resets'));
    await fixture.whenStable();
    expect(screen.getByText('Por resets')).toBeTruthy();
    expect(screen.queryByText('Por nivel')).toBeNull();

    fireEvent.click(tab('Nivel'));
    await fixture.whenStable();
    expect(screen.getByText('Por nivel')).toBeTruthy();
    expect(screen.getAllByRole('tabpanel')).toHaveLength(1);
  });

  it('keeps one tab in the tab order', async () => {
    const { tab } = await setup('resets');

    expect(['Nivel', 'Resets', 'Guilds'].map((name) => tab(name).getAttribute('tabindex'))).toEqual(
      ['-1', '0', '-1'],
    );
  });

  it('moves with the arrows, Home and End, selecting and focusing', async () => {
    const { press, selectedName, tab, changes } = await setup();

    for (const [from, key, to] of [
      ['Nivel', 'ArrowRight', 'Resets'],
      ['Resets', 'End', 'Guilds'],
      ['Guilds', 'ArrowRight', 'Nivel'],
      ['Nivel', 'ArrowLeft', 'Guilds'],
      ['Guilds', 'Home', 'Nivel'],
    ] as const) {
      await press(from, key);
      expect(selectedName()).toBe(to);
      expect(document.activeElement).toBe(tab(to));
    }
    expect(changes).toEqual(['resets', 'guilds', 'level', 'guilds', 'level']);
  });

  it('leaves the other keys alone', async () => {
    const { press, changes } = await setup();

    await press('Nivel', 'a');

    expect(changes).toEqual([]);
    expect(tabKeyTarget('Tab', 0, 3)).toBeNull();
  });

  it('shows the first tab for a value that matches none', async () => {
    const { selectedName } = await setup('desconocido');

    expect(selectedName()).toBe('Nivel');
    expect(screen.getByText('Por nivel')).toBeTruthy();
  });
});
