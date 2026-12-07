/**
 * One countdown that can be stopped and taken up again, for what leaves the screen by itself.
 * It lives with the other timers of the engine, and only runs in the browser.
 */
export class PausableTimeout {
  private timer: ReturnType<typeof setTimeout> | undefined;
  private startedAt = 0;
  private remaining = 0;

  constructor(private readonly done: () => void) {}

  /** Stops, and leaves `ms` to run from the next `resume()`. */
  reset(ms: number): void {
    this.cancel();
    this.remaining = ms;
  }

  resume(): void {
    if (this.timer !== undefined) return;
    this.startedAt = Date.now();
    this.timer = setTimeout(
      () => {
        this.timer = undefined;
        this.done();
      },
      Math.max(0, this.remaining),
    );
  }

  pause(): void {
    if (this.timer === undefined) return;
    this.cancel();
    this.remaining -= Date.now() - this.startedAt;
  }

  cancel(): void {
    clearTimeout(this.timer);
    this.timer = undefined;
  }
}
