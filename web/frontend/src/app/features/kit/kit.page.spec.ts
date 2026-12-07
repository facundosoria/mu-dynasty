import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { StylesheetService } from '@core';
import { render, screen } from '@testing-library/angular';
import { KitPage } from './kit.page';
import { KIT_SECTIONS } from './kit.sections';

describe('KitPage', () => {
  it('shows each token with its name, value and sample', async () => {
    const customProperties = (prefix: string) => [{ name: `${prefix}one`, value: `${prefix}1` }];
    const { fixture } = await render(KitPage, {
      providers: [{ provide: StylesheetService, useValue: { customProperties } }],
      // Each section has its own specs: here only the tokens one is worth drawing.
      configureTestBed: (testBed) => {
        for (const { id, component } of KIT_SECTIONS) {
          if (id !== 'tokens') testBed.overrideComponent(component, { set: { template: '' } });
        }
      },
    });
    await fixture.whenStable();
    fixture.detectChanges();
    TestBed.tick();

    for (const { title } of KIT_SECTIONS) {
      expect(screen.getByRole('heading', { level: 2, name: title })).toBeTruthy();
    }
    for (const name of ['--mu-color-one', '--mu-font-size-one', '--mu-space-one']) {
      expect(screen.getByText(name)).toBeTruthy();
    }
    expect(screen.getByText('mu-cut-facet')).toBeTruthy();
    const page = TestBed.inject(DOCUMENT);
    const sample = page.querySelector<HTMLElement>('.token__swatch');
    expect(sample?.style.getPropertyValue('--sample')).toBe('var(--mu-color-one)');
  });
});
