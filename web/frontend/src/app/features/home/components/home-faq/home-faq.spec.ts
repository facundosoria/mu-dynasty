import { screen } from '@testing-library/angular';
import { buildFaq, buildFaqItem } from '../../../../../testing/factories';
import { renderBlock } from '../home-block.testing';
import { HomeFaq } from './home-faq';

const questions = (count: number) =>
  buildFaq({
    items: Array.from({ length: count }, (_, index) =>
      buildFaqItem({ id: `pregunta-${String(index)}`, question: `Pregunta ${String(index)}` }),
    ),
  });

const title = () => screen.queryByRole('heading', { level: 2, name: 'Preguntas frecuentes' });

describe('HomeFaq', () => {
  it('shows five featured questions at most', async () => {
    const { answer } = await renderBlock(HomeFaq);

    const params = await answer('/api/faq', questions(7));

    expect(params).toEqual({ featured: 'true' });
    expect(title()).toBeTruthy();
    expect(screen.getAllByRole('heading', { level: 3 })).toHaveLength(5);
    expect(screen.getByRole('link', { name: 'Ver todas' }).getAttribute('href')).toBe(
      '/informacion#faq',
    );
  });

  it('keeps the shape of the questions while they are on their way', async () => {
    const { container } = await renderBlock(HomeFaq);

    expect(container.querySelector('mu-faq-list-skeleton')).toBeTruthy();
  });

  it('leaves the whole block out without questions', async () => {
    const { answer, container, warn } = await renderBlock(HomeFaq);

    await answer('/api/faq', questions(0));

    expect(title()).toBeNull();
    expect(container.querySelector('section')).toBeNull();
    expect(warn).not.toHaveBeenCalled();
  });

  it('leaves the whole block out when they cannot be asked, and writes it down', async () => {
    const { fail, container, warn } = await renderBlock(HomeFaq);

    await fail('/api/faq');

    expect(container.querySelector('section')).toBeNull();
    expect(screen.queryByRole('alert')).toBeNull();
    expect(warn).toHaveBeenCalledExactlyOnceWith(
      'The home page left out its FAQ',
      expect.objectContaining({ status: 500 }),
    );
  });
});
