import { provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { buildFaqItem } from '../../../testing/factories';
import { FaqList } from './faq-list';
import { FaqListSkeleton } from './faq-list-skeleton';

const items = [
  buildFaqItem(),
  buildFaqItem({ id: 'hay-resets', question: '¿Hay resets?', answerHtml: '<p>No.</p>' }),
];

const show = (inputs: Record<string, unknown> = {}) =>
  render(FaqList, { inputs: { items, ...inputs }, providers: [provideRouter([])] });

describe('FaqList', () => {
  it('lists each question closed, with its answer inside', async () => {
    const { container } = await show();

    expect(screen.getAllByRole('heading', { level: 3 }).map((h) => h.textContent)).toEqual([
      '¿Es gratis?',
      '¿Hay resets?',
    ]);
    const disclosures = container.querySelectorAll('details');
    expect([...disclosures].map((d) => d.open)).toEqual([false, false]);
    expect(disclosures[1]?.textContent).toContain('No.');
  });

  it('uses the heading level it is given and one name for the group', async () => {
    const { container } = await show({ headingLevel: 4, group: 'faq' });

    expect(screen.getAllByRole('heading', { level: 4 })).toHaveLength(2);
    const names = [...container.querySelectorAll('details')].map((d) => d.getAttribute('name'));
    expect(names).toEqual(['faq', 'faq']);
  });

  it('opens an answer from its question', async () => {
    const { container } = await show();

    fireEvent.click(screen.getByText('¿Es gratis?', { selector: 'summary span' }));

    expect(container.querySelector('details')?.open).toBe(true);
  });
});

describe('FaqListSkeleton', () => {
  it.each([
    [undefined, 5],
    [3, 3],
  ])('draws as many rows as asked (%s)', async (count, rows) => {
    const { container } = await render(FaqListSkeleton, {
      inputs: count === undefined ? {} : { count },
    });

    expect(container.querySelectorAll('mu-skeleton')).toHaveLength(rows);
  });
});
