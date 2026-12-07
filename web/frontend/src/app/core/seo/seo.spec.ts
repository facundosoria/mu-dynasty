import { Component, DOCUMENT, RESPONSE_INIT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Meta, Title } from '@angular/platform-browser';
import { TitleStrategy, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { SeoService } from './seo.service';
import { MuTitleStrategy, SITE_TITLE } from './title.strategy';

@Component({ template: '' })
class Page {}

const response: ResponseInit = {};

function setup(): void {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([
        { path: '', component: Page, title: SITE_TITLE, data: { description: 'Home' } },
        { path: 'ranking', component: Page, title: 'Ranking', data: { description: 'Top' } },
        {
          path: 'shared',
          component: Page,
          data: { description: 'Shared', image: '/img/a.avif' },
        },
        { path: 'bare', component: Page },
      ]),
      { provide: TitleStrategy, useExisting: MuTitleStrategy },
      { provide: RESPONSE_INIT, useValue: response },
    ],
  });
}

const content = (selector: string): string | undefined =>
  TestBed.inject(Meta).getTag(selector)?.content;

describe('MuTitleStrategy', () => {
  beforeEach(setup);

  it.each([
    ['/', SITE_TITLE, 'Home'],
    ['/ranking', 'Ranking · MU Dynasty', 'Top'],
  ])('writes the title and description of %s', async (url, title, description) => {
    await RouterTestingHarness.create(url);

    expect(TestBed.inject(Title).getTitle()).toBe(title);
    expect(content('name="description"')).toBe(description);
  });

  it('uses the name of the site for a route without a title', async () => {
    await RouterTestingHarness.create('/bare');

    expect(TestBed.inject(Title).getTitle()).toBe(SITE_TITLE);
  });
});

describe('SeoService', () => {
  beforeEach(setup);

  const canonical = (): string | null | undefined =>
    TestBed.inject(DOCUMENT).head.querySelector('link[rel="canonical"]')?.getAttribute('href');

  it('describes the page with absolute addresses', () => {
    TestBed.inject(SeoService).set({
      description: 'A page',
      image: '/img/a.avif',
      canonical: '/noticias/a',
      jsonLd: { '@type': 'Article' },
    });

    expect(content('property="og:description"')).toBe('A page');
    expect(content('property="og:image"')).toBe('http://localhost:4000/img/a.avif');
    expect(canonical()).toBe('http://localhost:4000/noticias/a');
  });

  it('writes the picture a route declares', async () => {
    await RouterTestingHarness.create('/shared');

    expect(content('property="og:image"')).toBe('http://localhost:4000/img/a.avif');
  });

  it('removes what the previous page set', () => {
    const seo = TestBed.inject(SeoService);
    seo.set({ description: 'A', image: '/a.avif', canonical: '/a' });

    seo.set({ description: 'B' });

    expect(content('property="og:image"')).toBeUndefined();
    expect(canonical()).toBeUndefined();
  });

  it('answers 404 for a missing page and asks not to index it, until the next one', async () => {
    const harness = await RouterTestingHarness.create('/ranking');

    TestBed.inject(SeoService).setNotFound();
    expect(response.status).toBe(404);
    expect(content('name="robots"')).toBe('noindex');

    await harness.navigateByUrl('/');
    expect(content('name="robots"')).toBeUndefined();
  });
});
