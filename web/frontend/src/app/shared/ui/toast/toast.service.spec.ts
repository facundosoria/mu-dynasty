import { LiveAnnouncer } from '@angular/cdk/a11y';
import { PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ModalState } from '../dialog/modal-state';
import { TOAST_DURATION_MS, ToastService } from './toast.service';

function setup(providers: unknown[] = []) {
  const announce = vi.fn(() => Promise.resolve());
  TestBed.configureTestingModule({
    providers: [{ provide: LiveAnnouncer, useValue: { announce } }, ...providers] as never[],
  });
  const toasts = TestBed.inject(ToastService);
  const message = () => toasts.current()?.message ?? null;
  return { toasts, message, announce };
}

describe('ToastService', () => {
  beforeEach(() => vi.useFakeTimers());
  afterEach(() => vi.useRealTimers());

  it('shows one toast at a time, in order, each for four seconds', () => {
    const { toasts, message } = setup();

    toasts.show('Uno');
    toasts.show('Dos', 'success');
    expect(toasts.current()?.tone).toBe('info');
    vi.advanceTimersByTime(TOAST_DURATION_MS - 1);
    expect(message()).toBe('Uno');

    vi.advanceTimersByTime(1);
    expect(message()).toBe('Dos');
    expect(toasts.current()?.tone).toBe('success');

    vi.advanceTimersByTime(TOAST_DURATION_MS);
    expect(message()).toBeNull();
  });

  it('keeps the time left while it is held', () => {
    const { toasts, message } = setup();
    toasts.show('Uno');
    vi.advanceTimersByTime(3000);

    toasts.hold('pointer');
    toasts.hold('focus');
    vi.advanceTimersByTime(60_000);
    toasts.release('pointer');
    vi.advanceTimersByTime(60_000);
    expect(message()).toBe('Uno');

    toasts.release('focus');
    toasts.release('focus');
    vi.advanceTimersByTime(999);
    expect(message()).toBe('Uno');
    vi.advanceTimersByTime(1);
    expect(message()).toBeNull();
  });

  it('does not start the next toast while the pointer stays on it', () => {
    const { toasts, message } = setup();
    toasts.show('Uno');
    toasts.show('Dos');
    toasts.hold('pointer');
    toasts.hold('focus');

    toasts.dismiss();
    vi.advanceTimersByTime(60_000);
    expect(message()).toBe('Dos');

    toasts.release('pointer');
    vi.advanceTimersByTime(TOAST_DURATION_MS);
    expect(message()).toBeNull();
  });

  it('forgets the holds when the queue empties', () => {
    const { toasts, message } = setup();
    toasts.show('Uno');
    toasts.hold('pointer');
    toasts.dismiss();
    toasts.hold('pointer');
    toasts.release('pointer');

    toasts.show('Dos');
    vi.advanceTimersByTime(TOAST_DURATION_MS);

    expect(message()).toBeNull();
  });

  it('announces by itself only while a modal hides the page', async () => {
    const { toasts, announce } = setup();
    toasts.show('Uno');
    expect(announce).not.toHaveBeenCalled();

    TestBed.inject(ModalState).enter();
    toasts.show('Dos');

    await vi.waitFor(() => {
      expect(announce).toHaveBeenCalledExactlyOnceWith('Dos');
    });
  });

  it('does nothing on the server', () => {
    const { toasts, message } = setup([{ provide: PLATFORM_ID, useValue: 'server' }]);

    toasts.show('Uno');

    expect(message()).toBeNull();
    expect(vi.getTimerCount()).toBe(0);
  });
});
