import { Component } from '@angular/core';
import { provideRouter } from '@angular/router';
import { PreferencesStore } from '@core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import { buildCommunity } from '../../../testing/factories';
import { fakeStores } from '../stores.testing';
import { Footer } from './footer';

const { localStorage } = globalThis;

@Component({ template: '' })
class Page {}

async function show(world: Parameters<typeof fakeStores>[0] = {}) {
  const view = await render(Footer, {
    providers: [provideRouter([{ path: '**', component: Page }]), ...fakeStores(world).providers],
  });
  const hrefs = (column: string): (string | null)[] =>
    within(screen.getByRole('navigation', { name: column }))
      .getAllByRole('link')
      .map((link) => link.getAttribute('href'));
  return { ...view, hrefs };
}

describe('Footer', () => {
  beforeEach(() => {
    localStorage.clear();
  });
  // Test files share the storage of the process.
  afterEach(() => {
    localStorage.clear();
  });

  it('has the three columns of links of the site', async () => {
    const community = buildCommunity();
    const { hrefs } = await show({ community });

    expect(hrefs('Jugar')).toEqual(['/descargas', '/registro', '/informacion', '/ranking']);
    expect(hrefs('Comunidad')).toEqual([
      community.discordUrl,
      community.whatsappChannelUrl,
      '/noticias',
      '/wiki',
    ]);
    expect(hrefs('Legal')).toEqual([
      '/legal/terminos',
      '/legal/privacidad',
      '/legal/reglas',
      '/.well-known/security.txt',
    ]);
  });

  it('marks the page on screen', async () => {
    const { navigate, fixture } = await show();

    await navigate('/legal/privacidad');
    fixture.detectChanges();

    expect(screen.getByRole('link', { name: 'Privacidad' }).getAttribute('aria-current')).toBe(
      'page',
    );
    expect(screen.getByRole('link', { name: 'Términos' }).getAttribute('aria-current')).toBeNull();
  });

  it('says what the server is, who it is not and what it is built with', async () => {
    const { container } = await show({ tagline: 'Un MU sin resets.' });

    const text = container.textContent.replace(/\s+/g, ' ');
    expect(text).toContain('Un MU sin resets.');
    expect(text).toContain('MU Dynasty es un servidor privado sin relación con Webzen.');
    expect(text).toContain('OpenMU (licencia MIT)');
    expect(text).toContain('(licencia OFL)');
  });

  it('is whole while the settings of the site are missing, without their parts', async () => {
    const { hrefs, container } = await show({ community: null, tagline: null });

    expect(hrefs('Comunidad')).toEqual(['/noticias', '/wiki']);
    expect(container.querySelector('.tagline')).toBeNull();
  });

  it('turns the animations off and remembers it', async () => {
    const { fixture } = await show();
    const toggle = screen.getByRole('button', { name: 'Reducir animaciones' });
    expect(toggle.getAttribute('aria-pressed')).toBe('false');

    fireEvent.click(toggle);
    fixture.detectChanges();

    expect(toggle.getAttribute('aria-pressed')).toBe('true');
    expect(fixture.debugElement.injector.get(PreferencesStore).reducedMotion()).toBe(true);
    expect(localStorage.getItem('mu:preferences')).toContain('"reducedMotion":true');
  });
});
