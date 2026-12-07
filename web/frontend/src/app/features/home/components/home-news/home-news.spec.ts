import { signal } from '@angular/core';
import { SiteStore } from '@data-access/site';
import { screen } from '@testing-library/angular';
import { buildCommunity, buildNewsPage, buildNewsSummary } from '../../../../../testing/factories';
import { renderBlock } from '../home-block.testing';
import { HomeNews } from './home-news';

const show = () =>
  renderBlock(HomeNews, [
    { provide: SiteStore, useValue: { community: signal(buildCommunity()) } },
  ]);

const notes = Array.from({ length: 3 }, (_, index) =>
  buildNewsSummary({ slug: `nota-${String(index)}`, title: `Nota ${String(index)}` }),
);

describe('HomeNews', () => {
  it('asks for the three latest notes and shows them under its title', async () => {
    const { answer } = await show();

    const params = await answer('/api/news', buildNewsPage({ items: notes }));

    expect(params).toEqual({ page: '1', size: '3' });
    expect(screen.getByRole('heading', { level: 2, name: 'Noticias' })).toBeTruthy();
    expect(screen.getAllByRole('heading', { level: 3 })).toHaveLength(3);
    expect(screen.getByRole('link', { name: 'Ver todas' }).getAttribute('href')).toBe('/noticias');
  });

  it('keeps the shape of the cards while they are on their way', async () => {
    const { container } = await show();

    expect(container.querySelector('mu-news-card-skeleton')).toBeTruthy();
  });

  it('invites to Discord when there are no news yet', async () => {
    const { answer } = await show();

    await answer('/api/news', buildNewsPage({ items: [], totalItems: 0 }));

    expect(screen.getByText('Todavía no hay noticias')).toBeTruthy();
    const discord = screen.getByRole('link', { name: /Seguinos en Discord/ });
    expect(discord.getAttribute('href')).toBe(buildCommunity().discordUrl);
  });

  it('offers to try again when they cannot be asked', async () => {
    const { fail } = await show();

    await fail('/api/news');

    expect(screen.getByRole('alert')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Reintentar' })).toBeTruthy();
  });
});
