import { DOCUMENT, RESPONSE_INIT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { genericProblem } from '../http/parse-problem';
import { LoggerService } from '../platform/logger.service';
import {
  ERROR_NOTIFIER,
  GlobalErrorHandler,
  LEAVING_GRACE_MS,
  NOTICE_INTERVAL_MS,
} from './global-error-handler';
import { problemMessage } from './problem-messages';

describe('problemMessage', () => {
  it.each([
    'validation',
    'not-found',
    'login-name-taken',
    'password-compromised',
    'turnstile-failed',
    'rate-limited',
    'registration-disabled',
    'game-server-unavailable',
    'unavailable',
    'unexpected',
    'network',
  ])('has a title and an action for the code %s', (code) => {
    const { title, action } = problemMessage({ ...genericProblem(500), code });

    expect(title).not.toBe('');
    expect(action).not.toBe('');
  });

  it.each([
    ['network', 'Sin conexión'],
    ['not-found', 'No encontramos lo que buscás'],
    ['conflict', 'Algo salió mal'],
    ['unavailable', 'El servicio no está disponible'],
  ] as const)('uses the kind %s for a code it does not know', (kind, title) => {
    expect(problemMessage({ ...genericProblem(500), kind, code: 'new-code' }).title).toBe(title);
  });
});

describe('GlobalErrorHandler', () => {
  const logger = { error: vi.fn() };
  const notify = vi.fn();

  function handler(response: ResponseInit | null = null): GlobalErrorHandler {
    logger.error.mockClear();
    notify.mockClear();
    TestBed.configureTestingModule({
      providers: [
        GlobalErrorHandler,
        { provide: LoggerService, useValue: logger },
        { provide: ERROR_NOTIFIER, useValue: notify },
        { provide: RESPONSE_INIT, useValue: response },
      ],
    });
    return TestBed.inject(GlobalErrorHandler);
  }

  afterEach(() => {
    vi.useRealTimers();
  });

  it('logs every error and tells the user at most once a minute', () => {
    vi.useFakeTimers({ now: 0 });
    const errors = handler();

    errors.handleError(new Error('first'));
    errors.handleError('second');
    expect(logger.error).toHaveBeenCalledTimes(2);
    expect(notify).toHaveBeenCalledTimes(1);

    vi.advanceTimersByTime(NOTICE_INTERVAL_MS);
    errors.handleError(new Error('third'));
    expect(notify).toHaveBeenCalledTimes(2);
  });

  const cancelled = (): Error => new Error('NG0750');

  it('reports a deferred block that failed only if the page is still there', () => {
    vi.useFakeTimers({ now: 0 });
    const errors = handler();

    errors.handleError(cancelled());
    vi.advanceTimersByTime(LEAVING_GRACE_MS - 1);
    expect(logger.error).not.toHaveBeenCalled();
    expect(notify).not.toHaveBeenCalled();

    vi.advanceTimersByTime(1);
    expect(logger.error).toHaveBeenCalledTimes(1);
    expect(notify).toHaveBeenCalledTimes(1);
  });

  it('says nothing of a deferred block cancelled by leaving the page', () => {
    vi.useFakeTimers({ now: 0 });
    const errors = handler();

    errors.handleError(cancelled());
    TestBed.inject(DOCUMENT).defaultView?.dispatchEvent(new Event('pagehide'));
    vi.advanceTimersByTime(LEAVING_GRACE_MS * 2);

    expect(logger.error).not.toHaveBeenCalled();
    expect(notify).not.toHaveBeenCalled();
  });

  it('reports it at once while rendering on the server', () => {
    const response: ResponseInit = { status: 200 };

    handler(response).handleError(cancelled());

    expect(logger.error).toHaveBeenCalledTimes(1);
    expect(response.status).toBe(500);
  });

  it('answers 500 when a render fails', () => {
    const response: ResponseInit = { status: 200 };

    handler(response).handleError(new Error('render'));

    expect(response.status).toBe(500);
  });

  it('has a notifier that does nothing until the shell provides one', () => {
    expect(() => {
      TestBed.inject(ERROR_NOTIFIER)({ title: 'a', action: 'b' });
    }).not.toThrow();
  });
});
