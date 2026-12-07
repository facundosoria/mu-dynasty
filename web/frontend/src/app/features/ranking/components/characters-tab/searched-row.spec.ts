import { Component, signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Clock } from '@core';
import { HIGHLIGHT_MS, searchedRow } from './searched-row';

const STARTED = Date.parse('2027-01-20T02:10:00Z');

@Component({
  selector: 'mu-rows',
  template: `@if (listed()) {
    @for (name of names; track name) {
      <p [attr.data-found]="row.name() === name ? '' : null">{{ name }}</p>
    }
  }`,
})
class Rows {
  readonly names = ['Aldara', 'Korven'];
  readonly listed = signal(true);
  readonly row = searchedRow(this.listed);
}

describe('searchedRow', () => {
  const now = signal(STARTED);
  const scroll = vi.fn();

  beforeEach(() => {
    now.set(STARTED);
    Element.prototype.scrollIntoView = scroll;
    const clock = { now, refresh: () => now() };
    TestBed.configureTestingModule({ providers: [{ provide: Clock, useValue: clock }] });
  });

  afterEach(() => {
    scroll.mockClear();
    Reflect.deleteProperty(Element.prototype, 'scrollIntoView');
  });

  function show() {
    const fixture = TestBed.createComponent(Rows);
    const rows = fixture.componentInstance;
    const draw = (): void => {
      TestBed.tick();
    };
    draw();
    const found = () =>
      [...(fixture.nativeElement as HTMLElement).querySelectorAll('[data-found]')].map(
        (element) => element.textContent,
      );
    return { rows, draw, found };
  }

  it('points at nobody until it is asked to', () => {
    const { rows, found } = show();

    expect(rows.row.name()).toBeNull();
    expect(found()).toEqual([]);
    expect(scroll).not.toHaveBeenCalled();
  });

  it('scrolls to the row once, and lets it go when the clock passes its time', () => {
    const { rows, draw, found } = show();

    rows.row.point('Korven');
    draw();
    draw();
    expect(found()).toEqual(['Korven']);
    expect(scroll).toHaveBeenCalledExactlyOnceWith({ block: 'center' });

    now.set(STARTED + HIGHLIGHT_MS - 1);
    draw();
    expect(found()).toEqual(['Korven']);

    now.set(STARTED + HIGHLIGHT_MS);
    draw();
    expect(found()).toEqual([]);
    expect(rows.row.name()).toBeNull();
  });

  it('counts from when the row gets to the screen, not from the search', () => {
    const { rows, draw, found } = show();
    rows.listed.set(false);
    rows.row.point('Aldara');
    draw();

    // The page of the character takes longer than the highlight lasts.
    now.set(STARTED + 2 * HIGHLIGHT_MS);
    draw();
    expect(rows.row.name()).toBe('Aldara');
    expect(scroll).not.toHaveBeenCalled();

    rows.listed.set(true);
    draw();
    draw();

    expect(found()).toEqual(['Aldara']);
    expect(scroll).toHaveBeenCalledTimes(1);
  });

  it('waits for a row that the list does not have', () => {
    const { rows, draw } = show();

    rows.row.point('Nadie');
    draw();

    expect(rows.row.name()).toBe('Nadie');
    expect(scroll).not.toHaveBeenCalled();
  });

  it('points again at a new search', () => {
    const { rows, draw, found } = show();
    rows.row.point('Korven');
    draw();
    now.set(STARTED + HIGHLIGHT_MS);
    draw();

    rows.row.point('Korven');
    draw();

    expect(found()).toEqual(['Korven']);
    expect(scroll).toHaveBeenCalledTimes(2);
  });
});
