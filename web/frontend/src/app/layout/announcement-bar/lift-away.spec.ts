import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LIFTING, LIFT_DISTANCE, liftAway } from './lift-away';

const element = (tag: string): HTMLElement => TestBed.inject(DOCUMENT).createElement(tag);

/** A notice inside its host inside the frame, with the box the browser would give it. */
function show(box: { height: number; bottom: number }) {
  const frame = element('div');
  const host = frame.appendChild(element('div'));
  const bar = host.appendChild(element('aside'));
  bar.getBoundingClientRect = () => box as DOMRect;
  const done = vi.fn();
  liftAway(bar, done);
  return { frame, host, bar, done };
}

const ends = (target: Element, type = 'animationend'): void => {
  target.dispatchEvent(new Event(type, { bubbles: true }));
};

describe('liftAway', () => {
  it('carries the frame up over the notice and only then lets it go', () => {
    const { frame, host, bar, done } = show({ height: 59.4, bottom: 59.4 });

    expect(frame.hasAttribute(LIFTING)).toBe(true);
    expect(frame.style.getPropertyValue(LIFT_DISTANCE)).toBe('59.4px');
    expect(bar.classList.contains('mu-leave-fade')).toBe(true);
    expect(done).not.toHaveBeenCalled();

    ends(host);

    expect(done).toHaveBeenCalledTimes(1);
    expect(frame.hasAttribute(LIFTING)).toBe(false);
    expect(frame.style.getPropertyValue(LIFT_DISTANCE)).toBe('');
  });

  it('does not take the end of the fade of the notice for its own', () => {
    const { frame, bar, done } = show({ height: 40, bottom: 40 });

    ends(bar);

    expect(done).not.toHaveBeenCalled();
    expect(frame.hasAttribute(LIFTING)).toBe(true);
  });

  it('lets the notice go once if its animation is cut short', () => {
    const { host, done } = show({ height: 40, bottom: 40 });

    ends(host, 'animationcancel');
    ends(host);

    expect(done).toHaveBeenCalledTimes(1);
  });

  it('carries only what of the notice is still on screen', () => {
    const { frame } = show({ height: 40, bottom: 15 });

    expect(frame.style.getPropertyValue(LIFT_DISTANCE)).toBe('15px');
  });

  it.each([
    ['scrolled past', { height: 40, bottom: -200 }],
    ['hidden', { height: 0, bottom: 0 }],
  ])('lets a notice that is %s go at once', (_case, box) => {
    const { frame, done } = show(box);

    expect(done).toHaveBeenCalledTimes(1);
    expect(frame.hasAttribute(LIFTING)).toBe(false);
  });

  it('lets a notice with nothing around it go at once', () => {
    const bar = element('aside');
    bar.getBoundingClientRect = () => ({ height: 40, bottom: 40 }) as DOMRect;
    const done = vi.fn();

    liftAway(bar, done);

    expect(done).toHaveBeenCalledTimes(1);
  });
});
