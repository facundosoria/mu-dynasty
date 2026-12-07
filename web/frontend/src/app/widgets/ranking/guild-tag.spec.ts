import { render, screen } from '@testing-library/angular';
import { buildGuildRef } from '../../../testing/factories';
import { GuildTag } from './guild-tag';

describe('GuildTag', () => {
  it('shows the crest and the name', async () => {
    const { container } = await render(GuildTag, { inputs: { guild: buildGuildRef() } });

    expect(screen.getByText('Umbra')).toBeTruthy();
    expect(container.querySelector('mu-guild-logo svg')).toBeTruthy();
  });

  it('shows a dash that reads «Sin guild» to whoever has none', async () => {
    const { container } = await render(GuildTag, { inputs: { guild: null } });

    expect(screen.getByText('—').getAttribute('aria-hidden')).toBe('true');
    expect(screen.getByText('Sin guild').classList).toContain('mu-sr-only');
    expect(container.querySelector('mu-guild-logo')).toBeNull();
  });
});
