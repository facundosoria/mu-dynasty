import { PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { SEARCH_LAUNCHER } from '@core';
import { asksForSearch, provideSearchShortcut } from './search-shortcut';

const { document, KeyboardEvent } = globalThis;

function press(init: KeyboardEventInit, target: Element = document.body) {
  const event = new KeyboardEvent('keydown', { bubbles: true, cancelable: true, ...init });
  target.dispatchEvent(event);
  return event;
}

/** Whether the key, pressed there on that page, asks for the search. */
function asked(init: KeyboardEventInit, url = '/', target: Element = document.body): boolean {
  let answer = false;
  const listener = (event: Event): void => {
    answer = asksForSearch(event as InstanceType<typeof KeyboardEvent>, url);
  };
  document.addEventListener('keydown', listener);
  press(init, target);
  document.removeEventListener('keydown', listener);
  return answer;
}

function typingIn(markup: string): Element {
  document.body.insertAdjacentHTML('beforeend', markup);
  const added = document.body.lastElementChild;
  if (!added) throw new Error('nothing was added');
  return added.querySelector('span') ?? added;
}

describe('asksForSearch', () => {
  afterEach(() => {
    document.body.replaceChildren();
  });

  it.each([
    { key: 'k', ctrlKey: true },
    { key: 'k', metaKey: true },
    { key: 'K', ctrlKey: true },
    { key: '/' },
    { key: '/', shiftKey: true },
  ])('answers to %o', (init) => {
    expect(asked(init)).toBe(true);
  });

  it.each([
    { key: 'k' },
    { key: 'j', ctrlKey: true },
    { key: 'k', ctrlKey: true, shiftKey: true },
    { key: 'k', ctrlKey: true, altKey: true },
    { key: '/', ctrlKey: true },
    { key: '/', repeat: true },
    { key: '/', isComposing: true },
  ])('leaves %o alone', (init) => {
    expect(asked(init)).toBe(false);
  });

  it.each([
    '<input />',
    '<select></select>',
    '<textarea></textarea>',
    '<div contenteditable="true"><span></span></div>',
  ])('answers to Ctrl+K but not to / inside %s', (markup) => {
    const target = typingIn(markup);

    expect(asked({ key: '/' }, '/', target)).toBe(false);
    expect(asked({ key: 'k', ctrlKey: true }, '/', target)).toBe(true);
  });

  it.each(['/wiki', '/wiki/sets', '/wiki?tipo=Arco', '/wiki#x'])('leaves / to %s', (url) => {
    expect(asked({ key: '/' }, url)).toBe(false);
    expect(asked({ key: 'k', ctrlKey: true }, url)).toBe(true);
  });

  it('answers to / on a page that only starts like the wiki', () => {
    expect(asked({ key: '/' }, '/wikipedia')).toBe(true);
  });
});

describe('provideSearchShortcut', () => {
  function start(platform = 'browser') {
    const open = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        provideSearchShortcut(),
        { provide: PLATFORM_ID, useValue: platform },
        { provide: Router, useValue: { url: '/' } },
        { provide: SEARCH_LAUNCHER, useValue: { open } },
      ],
    });
    TestBed.inject(SEARCH_LAUNCHER);
    return open;
  }

  it('opens the search and keeps the browser from opening its own', () => {
    const open = start();

    const shortcut = press({ key: 'k', ctrlKey: true });
    const other = press({ key: 'a' });

    expect(open).toHaveBeenCalledExactlyOnceWith();
    expect(shortcut.defaultPrevented).toBe(true);
    expect(other.defaultPrevented).toBe(false);
  });

  it('stops listening with the application', () => {
    const open = start();

    TestBed.resetTestingModule();
    press({ key: '/' });

    expect(open).not.toHaveBeenCalled();
  });

  it('listens to nothing on the server', () => {
    const open = start('server');

    press({ key: '/' });

    expect(open).not.toHaveBeenCalled();
  });
});
