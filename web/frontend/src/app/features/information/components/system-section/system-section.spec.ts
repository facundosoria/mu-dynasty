import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { buildContentPage } from '../../../../../testing/factories';
import { SystemSection } from './system-section';

describe('SystemSection', () => {
  it('shows the page as it arrives', async () => {
    const value = buildContentPage({
      bodyHtml: '<h3 id="ancient">Ancient</h3><a href="/wiki">Wiki</a>',
    });
    await render(SystemSection, {
      inputs: { state: { status: 'ready', value, refreshing: false } },
      providers: [provideRouter([])],
    });

    expect(screen.getByRole('heading', { level: 3, name: 'Ancient' })).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Wiki' })).toBeTruthy();
  });

  it('keeps eight lines while it loads', async () => {
    const { container } = await render(SystemSection, {
      inputs: { state: { status: 'loading' } },
    });

    expect(container.querySelectorAll('mu-skeleton .piece')).toHaveLength(8);
  });
});
