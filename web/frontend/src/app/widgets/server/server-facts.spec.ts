import { render, screen, within } from '@testing-library/angular';
import { buildServerFacts } from '../../../testing/factories';
import { ServerFacts } from './server-facts';
import { ServerFactsSkeleton } from './server-facts-skeleton';

describe('ServerFacts', () => {
  it('shows each fact with its figure, in a named group', async () => {
    await render(ServerFacts, { inputs: { facts: buildServerFacts().facts } });

    const strip = within(screen.getByRole('group', { name: 'Datos clave del servidor' }));
    for (const { label, value } of buildServerFacts().facts) {
      expect(strip.getByText(label)).toBeTruthy();
      expect(strip.getByText(value)).toBeTruthy();
    }
  });
});

describe('ServerFactsSkeleton', () => {
  it.each([
    [{}, 5],
    [{ count: 3 }, 3],
  ])('draws the shape of the facts to come (%o)', async (inputs, drawn) => {
    const { container } = await render(ServerFactsSkeleton, { inputs });

    expect(container.querySelectorAll('.fact')).toHaveLength(drawn);
  });
});
