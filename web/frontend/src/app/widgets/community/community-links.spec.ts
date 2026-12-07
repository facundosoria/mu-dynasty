import { render, screen } from '@testing-library/angular';
import { buildCommunity } from '../../../testing/factories';
import { CommunityLinks, type CommunityVariant } from './community-links';

const COMMUNITY = buildCommunity({ discordMembers: 1280 });
const NEW_TAB = '(se abre en otra pestaña)';

async function show(variant: CommunityVariant, community = COMMUNITY) {
  const view = await render(CommunityLinks, { inputs: { community, variant } });
  return view.container.textContent.replace(/\s+/g, ' ');
}

function link(name: string): HTMLElement {
  return screen.getByRole('link', { name: `${name} ${NEW_TAB}` });
}

describe('CommunityLinks', () => {
  it.each([
    ['buttons', 'Discord', 'Seguir el canal de WhatsApp'],
    ['band', 'Entrar al Discord', 'Seguir el canal de WhatsApp'],
    ['bar', 'Discord', 'WhatsApp: seguir el canal'],
  ] as const)('leads out to both places as %s', async (variant, discord, whatsapp) => {
    await show(variant);

    expect(link(discord).getAttribute('href')).toBe(COMMUNITY.discordUrl);
    expect(link(whatsapp).getAttribute('href')).toBe(COMMUNITY.whatsappChannelUrl);
    for (const each of screen.getAllByRole('link')) {
      expect(each.getAttribute('target')).toBe('_blank');
      expect(each.getAttribute('rel')).toBe('noopener noreferrer');
    }
  });

  it('speaks of following the WhatsApp channel, never of joining a group', async () => {
    const text = await show('buttons');

    expect(text).toContain('Seguir el canal');
    expect(text).not.toMatch(/grupo|unirme/i);
  });

  it('draws only the names in the bar', async () => {
    await show('bar');

    expect(screen.getAllByRole('link').map((each) => each.textContent.trim())).toEqual([
      'Discord',
      'WhatsApp',
    ]);
  });

  it('counts the members in the band when the API knows them', async () => {
    expect(await show('band')).toContain('1.280 miembros');
  });

  it('shows only the button when the API does not know them', async () => {
    const text = await show('band', buildCommunity({ discordMembers: null }));

    expect(text).not.toContain('miembros');
    expect(link('Entrar al Discord')).toBeTruthy();
  });
});
