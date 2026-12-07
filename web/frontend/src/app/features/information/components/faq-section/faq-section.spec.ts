import { provideRouter } from '@angular/router';
import type { Faq } from '@data-access/models';
import type { ViewState } from '@shared/util';
import { render, screen } from '@testing-library/angular';
import { buildFaq, buildFaqItem } from '../../../../../testing/factories';
import { FaqSection } from './faq-section';

const faq = buildFaq({
  items: [
    buildFaqItem({ id: 'bug', topic: 'soporte', question: '¿Dónde reporto un bug?' }),
    buildFaqItem(),
  ],
});

const show = (state: ViewState<Faq>, discordUrl: string | null = 'https://discord.gg/x') =>
  render(FaqSection, { inputs: { state, discordUrl }, providers: [provideRouter([])] });

describe('FaqSection', () => {
  it('groups the questions by topic, in the order of the topics', async () => {
    await show({ status: 'ready', value: faq, refreshing: false });

    expect(screen.getAllByRole('heading', { level: 3 }).map((h) => h.textContent)).toEqual([
      'General',
      'Soporte',
    ]);
    expect(screen.getAllByRole('heading', { level: 4 })).toHaveLength(2);
  });

  it('sends to Discord when there are no questions', async () => {
    await show({ status: 'empty' });

    expect(screen.getByText('Todavía no cargamos preguntas')).toBeTruthy();
    const link = screen.getByRole('link', { name: /Ir a Discord/ });
    expect(link.getAttribute('href')).toBe('https://discord.gg/x');
  });

  it('offers no link while the address is unknown', async () => {
    await show({ status: 'empty' }, null);

    expect(screen.queryByRole('link')).toBeNull();
  });

  it('keeps the shape of the list while it loads', async () => {
    const { container } = await show({ status: 'loading' });

    expect(container.querySelector('mu-faq-list-skeleton')).not.toBeNull();
  });
});
