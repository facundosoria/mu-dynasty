import { render, screen } from '@testing-library/angular';
import { buildCommunity } from '../../../../../testing/factories';
import { CommunityBand } from './community-band';

describe('CommunityBand', () => {
  it('invites to the community with its two channels', async () => {
    await render(CommunityBand, { inputs: { community: buildCommunity() } });

    expect(screen.getByRole('heading', { level: 2, name: 'Sumate a la comunidad' })).toBeTruthy();
    expect(screen.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual([
      'https://discord.gg/ejemplo',
      'https://whatsapp.com/channel/ejemplo',
    ]);
  });
});
