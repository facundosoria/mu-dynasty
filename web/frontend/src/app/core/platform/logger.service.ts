import { Injectable } from '@angular/core';

export type LogContext = Readonly<Record<string, unknown>>;

const SENSITIVE_KEY = /body|password|token|cookie|authorization/i;
const REDACTED = '[redacted]';

function redact(context: LogContext): LogContext {
  return Object.fromEntries(
    Object.entries(context).map(([key, value]) => [
      key,
      SENSITIVE_KEY.test(key) ? REDACTED : value,
    ]),
  );
}

/** The console, without request bodies or secrets. */
@Injectable({ providedIn: 'root' })
export class LoggerService {
  info(message: string, context?: LogContext): void {
    console.info(...this.entry(message, context));
  }

  warn(message: string, context?: LogContext): void {
    console.warn(...this.entry(message, context));
  }

  error(message: string, context?: LogContext): void {
    console.error(...this.entry(message, context));
  }

  private entry(message: string, context: LogContext | undefined): unknown[] {
    return context ? [message, redact(context)] : [message];
  }
}
