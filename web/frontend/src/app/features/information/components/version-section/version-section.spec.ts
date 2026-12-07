import { render, screen } from '@testing-library/angular';
import { buildServerInfo } from '../../../../../testing/factories';
import { VersionSection } from './version-section';

describe('VersionSection', () => {
  it('shows the version, each class with its evolutions and the maps', async () => {
    const { container } = await render(VersionSection, {
      inputs: { state: { status: 'ready', value: buildServerInfo(), refreshing: false } },
    });

    expect(screen.getByText('Season 6 Ep. 3')).toBeTruthy();
    expect(container.textContent.replace(/\s+/g, ' ')).toContain(
      'Dark Knight → Blade Knight › Blade Master',
    );
    expect(screen.getByText('Lorencia')).toBeTruthy();
  });

  it('shows that it is loading', async () => {
    const { container } = await render(VersionSection, {
      inputs: { state: { status: 'loading' } },
    });

    expect(container.querySelector('mu-table-skeleton')).not.toBeNull();
  });
});
