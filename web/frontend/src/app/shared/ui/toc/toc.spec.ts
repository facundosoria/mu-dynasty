import { Location } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { fireEvent, render, screen } from '@testing-library/angular';
import { focusWithoutScroll, scrollBehavior } from './scroll-behavior';
import { Toc } from './toc';

const { document, window } = globalThis;

type Changes = (changes: { target: Element; isIntersecting: boolean }[]) => void;

class FakeObserver {
  static last: FakeObserver | null = null;
  readonly observed: Element[] = [];
  disconnected = false;

  constructor(readonly notify: Changes) {
    FakeObserver.last = this;
  }

  observe(element: Element): void {
    this.observed.push(element);
  }

  disconnect(): void {
    this.disconnected = true;
  }
}

const ENTRIES = [
  { id: 'reglas', label: 'Reglas' },
  { id: 'premios', label: 'Premios' },
  { id: 'ausente', label: 'Ausente' },
];

async function setup() {
  const scrolled = vi.fn();
  const sections = ['reglas', 'premios'].map((id) => {
    const section = document.body.appendChild(document.createElement('section'));
    section.id = id;
    section.scrollIntoView = function (this: Element, options) {
      scrolled(this.id, options);
    };
    return section;
  });
  const view = await render(Toc, { inputs: { entries: ENTRIES, label: 'Contenido' } });
  await view.fixture.whenStable();
  const current = () =>
    screen
      .getAllByRole('link')
      .filter((link) => link.getAttribute('aria-current') === 'location')
      .map((link) => link.textContent);
  return { ...view, sections, current, scrolled };
}

describe('Toc', () => {
  beforeEach(() => vi.stubGlobal('IntersectionObserver', FakeObserver));
  afterEach(() => {
    vi.unstubAllGlobals();
    for (const section of document.querySelectorAll('section')) section.remove();
    FakeObserver.last = null;
  });

  it('is a named index whose links keep the current path', async () => {
    await setup();

    expect(screen.getByRole('navigation', { name: 'Contenido' })).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Reglas' }).getAttribute('href')).toBe('/#reglas');
  });

  it('marks the first section on screen and keeps it when none is', async () => {
    const { sections, current, fixture } = await setup();
    const [rules, prizes] = sections;
    const observer = FakeObserver.last;
    if (!observer || !rules || !prizes) throw new Error('missing');
    expect(observer.observed).toEqual(sections);

    observer.notify([
      { target: prizes, isIntersecting: true },
      { target: rules, isIntersecting: true },
    ]);
    await fixture.whenStable();
    expect(current()).toEqual(['Reglas']);

    observer.notify([{ target: rules, isIntersecting: false }]);
    await fixture.whenStable();
    expect(current()).toEqual(['Premios']);

    observer.notify([{ target: prizes, isIntersecting: false }]);
    await fixture.whenStable();
    expect(current()).toEqual(['Premios']);

    fixture.destroy();
    expect(observer.disconnected).toBe(true);
  });

  it('scrolls to the section, moves the focus and writes the fragment', async () => {
    const { sections, current, scrolled, fixture } = await setup();

    fireEvent.click(screen.getByRole('link', { name: 'Premios' }));
    await fixture.whenStable();

    expect(scrolled).toHaveBeenCalledWith('premios', { behavior: 'smooth', block: 'start' });
    expect(document.activeElement).toBe(sections[1]);
    expect(TestBed.inject(Location).path(true)).toContain('#premios');
    expect(current()).toEqual(['Premios']);
  });

  it('leaves new tab clicks and missing sections to the browser', async () => {
    const { scrolled } = await setup();

    fireEvent.click(screen.getByRole('link', { name: 'Premios' }), { ctrlKey: true });
    fireEvent.click(screen.getByRole('link', { name: 'Ausente' }));

    expect(scrolled).not.toHaveBeenCalled();
  });

  it('works without IntersectionObserver', async () => {
    vi.unstubAllGlobals();
    delete (window as { IntersectionObserver?: unknown }).IntersectionObserver;

    const { current } = await setup();

    expect(current()).toEqual([]);
  });
});

describe('scroll behavior', () => {
  afterEach(() => {
    delete document.documentElement.dataset['motion'];
    vi.unstubAllGlobals();
  });

  it.each([
    [undefined, true, 'auto'],
    [undefined, false, 'smooth'],
    ['reduced', false, 'auto'],
    ['full', true, 'smooth'],
  ])('with the site preference %s and a system asking %s is %s', (motion, system, expected) => {
    if (motion) document.documentElement.dataset['motion'] = motion;
    vi.stubGlobal('matchMedia', () => ({ matches: system }));

    expect(scrollBehavior(document)).toBe(expected);
  });

  it('keeps the tab order of an element that already has one', () => {
    const button = document.body.appendChild(document.createElement('div'));
    button.setAttribute('tabindex', '0');

    focusWithoutScroll(button);

    expect(button.getAttribute('tabindex')).toBe('0');
    expect(document.activeElement).toBe(button);
    button.remove();
  });
});
