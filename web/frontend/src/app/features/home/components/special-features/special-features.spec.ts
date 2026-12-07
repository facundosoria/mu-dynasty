import { provideRouter } from '@angular/router';
import { render, screen } from '@testing-library/angular';
import { SpecialFeatures } from './special-features';

describe('SpecialFeatures', () => {
  it('presents three features, each with its page', async () => {
    await render(SpecialFeatures, { providers: [provideRouter([])] });

    expect(screen.getByRole('heading', { level: 2, name: 'Qué tiene de especial' })).toBeTruthy();
    for (const [name, href] of [
      ['Cada tier sube distinto', '/wiki/refinamiento'],
      ['38 sets ancestrales', '/wiki/ancient'],
      ['602 items con simulador', '/wiki'],
      ['Ver toda la info del servidor', '/informacion'],
    ] as const) {
      expect(screen.getByRole('link', { name }).getAttribute('href')).toBe(href);
    }
  });
});
