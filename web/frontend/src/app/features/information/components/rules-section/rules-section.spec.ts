import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { buildContentPage } from '../../../../../testing/factories';
import { rulesExcerpt } from './rules-excerpt';
import { RulesSection } from './rules-section';

const items = Array.from({ length: 10 }, (_, index) => `<li>Regla ${String(index + 1)}</li>`);
const bodyHtml = `<aside class="note"><p>Borrador a revisar</p></aside><ol>${items.join('')}</ol>
<h2 id="sanciones">Sanciones</h2><ol><li>Advertencia</li></ol>`;

describe('RulesSection', () => {
  it('shows the first eight rules, the draft notice and the way to the rest', async () => {
    await render(RulesSection, {
      inputs: {
        state: { status: 'ready', value: buildContentPage({ bodyHtml }), refreshing: false },
      },
      providers: [provideRouter([])],
    });

    const rules = screen.getAllByRole('listitem').map((item) => item.textContent);
    expect(rules).toHaveLength(8);
    expect(rules.at(-1)).toBe('Regla 8');
    expect(screen.getByText('Borrador a revisar')).toBeTruthy();
    expect(screen.queryByText('Sanciones')).toBeNull();
    const link = screen.getByRole('link', { name: 'Ver las reglas completas' });
    expect(link.getAttribute('href')).toBe('/legal/reglas');
  });

  it('keeps eight lines while it loads', async () => {
    const { container } = await render(RulesSection, {
      inputs: { state: { status: 'loading' } },
      providers: [provideRouter([])],
    });

    expect(container.querySelectorAll('mu-skeleton .piece')).toHaveLength(8);
  });
});

describe('rulesExcerpt', () => {
  it('keeps a page without a numbered list whole', () => {
    expect(rulesExcerpt('<p>Sin lista</p>', 8)).toBe('<p>Sin lista</p>');
  });

  it('gives an empty list for an empty one', () => {
    expect(rulesExcerpt('<ol></ol>', 8)).toBe('<ol></ol>');
  });

  it('counts the points of the list, not those of the lists inside them', () => {
    const nested = '<ol><li>Uno<ul><li>a</li><li>b</li></ul></li><li>Dos<ol><li>c</li></ol></li>';

    expect(rulesExcerpt(`${nested}<li>Tres</li></ol><p>Resto</p>`, 2)).toBe(`${nested}</ol>`);
  });

  it('keeps a shorter list as it is, without what follows it', () => {
    expect(rulesExcerpt('<p>Antes</p><ol><li>Uno</li></ol><ol><li>Otra</li></ol>', 8)).toBe(
      '<ol><li>Uno</li></ol>',
    );
  });

  it('keeps a page with an unfinished list whole', () => {
    expect(rulesExcerpt('<ol><li>Uno', 8)).toBe('<ol><li>Uno');
  });
});
