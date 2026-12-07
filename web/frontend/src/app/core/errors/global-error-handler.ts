import {
  DOCUMENT,
  type ErrorHandler,
  Injectable,
  InjectionToken,
  RESPONSE_INIT,
  inject,
} from '@angular/core';
import { PausableTimeout } from '@shared/motion';
import { genericProblem } from '../http/parse-problem';
import { LoggerService } from '../platform/logger.service';
import { type ProblemMessage, problemMessage } from './problem-messages';

/** Tells the user about an unexpected error. The shell provides it once it has toasts. */
export const ERROR_NOTIFIER = new InjectionToken<(message: ProblemMessage) => void>(
  'ERROR_NOTIFIER',
  { providedIn: 'root', factory: () => () => undefined },
);

export const NOTICE_INTERVAL_MS = 60_000;

/** Angular's code for a deferred block whose script did not arrive. */
const DEFERRED_BLOCK_FAILED = 'NG0750';
/** How long a document has to stay for such a failure to be one. */
export const LEAVING_GRACE_MS = 3000;

function describe(error: unknown): Record<string, unknown> {
  if (!(error instanceof Error)) return { error: String(error) };
  return { name: error.name, message: error.message, stack: error.stack };
}

@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  private readonly logger = inject(LoggerService);
  private readonly notify = inject(ERROR_NOTIFIER);
  private readonly view = inject(DOCUMENT).defaultView;
  /** Only there while rendering on the server. */
  private readonly response = inject(RESPONSE_INIT, { optional: true });
  private lastNotice = Number.NEGATIVE_INFINITY;

  handleError(error: unknown): void {
    const deferred = error instanceof Error && error.message.includes(DEFERRED_BLOCK_FAILED);
    if (deferred && !this.response) this.reportIfStillHere(error);
    else this.report(error);
  }

  /**
   * A document that is being left cancels what it was fetching, and WebKit rejects it while
   * the page still runs: a block that was hydrating or being fetched ahead then fails with
   * nothing wrong. So it is only reported if the document is still here a moment later.
   */
  private reportIfStillHere(error: unknown): void {
    const wait = new PausableTimeout(() => {
      this.view?.removeEventListener('pagehide', leave);
      this.report(error);
    });
    // Kept to come back to, the page would take the countdown up where it left it.
    const leave = (): void => {
      wait.cancel();
    };
    this.view?.addEventListener('pagehide', leave, { once: true });
    wait.reset(LEAVING_GRACE_MS);
    wait.resume();
  }

  private report(error: unknown): void {
    this.logger.error('Unhandled error', describe(error));
    // A render that failed must not answer as a good page.
    if (this.response) this.response.status = 500;
    const now = Date.now();
    if (now - this.lastNotice < NOTICE_INTERVAL_MS) return;
    this.lastNotice = now;
    this.notify(problemMessage(genericProblem(500)));
  }
}
