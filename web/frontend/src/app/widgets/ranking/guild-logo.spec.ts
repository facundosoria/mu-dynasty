import { render } from '@testing-library/angular';
import { buildGuildRef } from '../../../testing/factories';
import { GuildLogo } from './guild-logo';
import { GUILD_LOGO_PALETTE } from './guild-logo.palette';

/** Every pixel painted: the fifteen colours, without the transparent one, over and over. */
const OPAQUE = Array.from({ length: 64 }, (_, index) => ((index % 15) + 1).toString(16)).join('');

async function draw(logo: string, size?: 'md' | 'lg') {
  const { container } = await render(GuildLogo, { inputs: { logo, ...(size && { size }) } });
  const host = container;
  return { host, cells: () => [...host.querySelectorAll('rect')] };
}

describe('GuildLogo', () => {
  it('draws the sixty four cells of a crest, row by row', async () => {
    const { host, cells } = await draw(OPAQUE);

    expect(cells()).toHaveLength(64);
    expect(host.querySelector('svg')?.getAttribute('viewBox')).toBe('0 0 8 8');
    const tenth = cells()[9];
    expect([tenth?.getAttribute('x'), tenth?.getAttribute('y')]).toEqual(['1', '1']);
    expect(tenth?.getAttribute('fill')).toBe(GUILD_LOGO_PALETTE[10]);
  });

  it('paints nothing where the crest is transparent', async () => {
    const { logo } = buildGuildRef();

    const { cells } = await draw(logo);

    expect(cells()).toHaveLength(Array.from(logo).filter((digit) => digit !== '0').length);
  });

  it.each(['', 'no-es-un-escudo', OPAQUE.slice(1), `${OPAQUE}0`, OPAQUE.replace('a', 'g')])(
    'draws nothing, without breaking, for «%s»',
    async (logo) => {
      const { host } = await draw(logo);

      expect(host.querySelector('svg')).toBeNull();
    },
  );

  it('is decorative, and small unless told otherwise', async () => {
    const small = await draw(OPAQUE);
    expect(small.host.getAttribute('aria-hidden')).toBe('true');
    expect(small.host.dataset['size']).toBe('sm');
  });

  it('takes the size it is asked for', async () => {
    const { host } = await draw(OPAQUE, 'lg');

    expect(host.dataset['size']).toBe('lg');
  });
});
