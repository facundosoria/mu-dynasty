import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Card } from './card';

const CONTENT = `<h3 muCardTitle>Cada tier sube distinto</h3>
  <p>Una curva propia.</p>
  <a muCardFooter href="https://example.com">Más</a>`;

async function show(attributes: string) {
  const view = await render(`<mu-card ${attributes}>${CONTENT}</mu-card>`, {
    imports: [Card],
    providers: [provideRouter([])],
  });
  const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
  return { ...view, navigate };
}

describe('Card', () => {
  it('shows eyebrow, title, content and footer without being a link', async () => {
    const { container } = await show('eyebrow="Refinamiento"');

    expect(screen.getByRole('heading', { level: 3, name: 'Cada tier sube distinto' })).toBeTruthy();
    expect(screen.getByText('Refinamiento')).toBeTruthy();
    expect(screen.getByText('Una curva propia.')).toBeTruthy();
    expect(screen.getAllByRole('link')).toHaveLength(1);
    const card = container.querySelector('mu-card');
    expect(card?.getAttribute('data-tone')).toBe('amethyst');
    expect(card?.classList).not.toContain('is-linked');
  });

  it('makes its title the one link of the card and follows it with the router', async () => {
    const { container, navigate } = await show('tone="rose" href="/informacion"');
    const link = screen.getByRole('link', { name: 'Cada tier sube distinto' });

    fireEvent.click(link);

    expect(link.getAttribute('href')).toBe('/informacion');
    expect(navigate).toHaveBeenCalledWith('/informacion');
    expect(container.querySelector('mu-card')?.classList).toContain('is-linked');
    expect(screen.queryByText('Refinamiento')).toBeNull();
  });
});
