import { PausableTimeout } from './pausable-timeout';

describe('PausableTimeout', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  function countdown(ms = 1000) {
    const done = vi.fn();
    const timeout = new PausableTimeout(done);
    timeout.reset(ms);
    return { timeout, done };
  }

  it('runs only once it is resumed, and ends once', () => {
    const { timeout, done } = countdown();
    vi.advanceTimersByTime(5000);
    expect(done).not.toHaveBeenCalled();

    timeout.resume();
    // Resuming twice does not start a second countdown.
    timeout.resume();
    vi.advanceTimersByTime(999);
    expect(done).not.toHaveBeenCalled();
    vi.advanceTimersByTime(5000);

    expect(done).toHaveBeenCalledTimes(1);
  });

  it('keeps the time left while it is paused', () => {
    const { timeout, done } = countdown();
    timeout.resume();
    vi.advanceTimersByTime(700);

    timeout.pause();
    timeout.pause();
    vi.advanceTimersByTime(5000);
    timeout.resume();
    vi.advanceTimersByTime(299);
    expect(done).not.toHaveBeenCalled();
    vi.advanceTimersByTime(1);

    expect(done).toHaveBeenCalledTimes(1);
  });

  it('never ends once it is cancelled', () => {
    const { timeout, done } = countdown();
    timeout.resume();

    timeout.cancel();
    vi.advanceTimersByTime(5000);

    expect(done).not.toHaveBeenCalled();
  });
});
