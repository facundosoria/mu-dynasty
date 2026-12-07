import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { keepFocus } from './keep-focus';

describe('keepFocus', () => {
  let page: Document;
  let host: HTMLElement;

  const links = (...names: string[]): HTMLAnchorElement[] =>
    names.map((name) => {
      const link = page.createElement('a');
      link.href = `/${name}`;
      link.textContent = name;
      return link;
    });

  beforeEach(() => {
    page = TestBed.inject(DOCUMENT);
    host = page.createElement('div');
    host.append(...links('uno', 'dos'));
    page.body.append(host);
  });

  afterEach(() => {
    page.body.replaceChildren();
  });

  const link = (index: number) => host.querySelectorAll('a')[index];

  it('gives the focus back to the element in the same place', () => {
    link(1)?.focus();

    const restore = keepFocus(host);
    host.replaceChildren(...links('uno', 'dos'));
    expect(page.activeElement).toBe(page.body);
    restore();

    expect(page.activeElement).toBe(link(1));
  });

  it('takes the focus from nobody when it was outside', () => {
    const outside = page.createElement('button');
    page.body.append(outside);
    outside.focus();

    keepFocus(host)();

    expect(page.activeElement).toBe(outside);
  });

  it('does nothing when the new content has no element there', () => {
    link(1)?.focus();

    const restore = keepFocus(host);
    host.replaceChildren();
    restore();

    expect(page.activeElement).toBe(page.body);
  });
});
