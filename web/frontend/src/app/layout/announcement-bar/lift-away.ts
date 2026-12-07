/** What `shell.css` reads to carry the frame up while the notice leaves. */
export const LIFTING = 'data-lifting';
export const LIFT_DISTANCE = '--shell-lift';

/**
 * Takes the notice off the top of the page without a jump: the frame is first carried up by
 * transform over the room the notice takes, and only then is that room given back, with the
 * transform dropped in the same frame. A transform is no layout shift; taking the room at once
 * is one. `done` removes the notice.
 */
export function liftAway(bar: HTMLElement, done: () => void): void {
  const host = bar.parentElement;
  const frame = host?.parentElement;
  const { height, bottom } = bar.getBoundingClientRect();
  // Scrolled past, the browser keeps what is on screen where it is: there is nothing to carry.
  const distance = Math.min(height, Math.max(0, bottom));
  if (!host || !frame || distance === 0) {
    done();
    return;
  }
  const finish = (event: Event): void => {
    // The fade of the notice ends too, and its event passes through the host.
    if (event.target !== host) return;
    host.removeEventListener('animationend', finish);
    host.removeEventListener('animationcancel', finish);
    done();
    frame.removeAttribute(LIFTING);
    frame.style.removeProperty(LIFT_DISTANCE);
  };
  host.addEventListener('animationend', finish);
  host.addEventListener('animationcancel', finish);
  frame.style.setProperty(LIFT_DISTANCE, `${String(distance)}px`);
  frame.setAttribute(LIFTING, '');
  bar.classList.add('mu-leave-fade');
}
