import express, { type ErrorRequestHandler, type RequestHandler, type Router } from 'express';
import { CSP_REPORT_PATH } from './csp';

export interface CspViolation {
  readonly directive: string;
  /** A keyword such as `inline`, or an address without credentials, query or fragment. */
  readonly blocked: string;
  /** The path of the page, without query or fragment. */
  readonly route: string;
}

export interface CspReportOptions {
  /** Share of the violations that is logged, from 0 to 1. */
  readonly sampleRate?: number;
  readonly random?: () => number;
  readonly log?: (line: string) => void;
}

export const DEFAULT_SAMPLE_RATE = 0.1;
const REPORT_TYPES = ['application/reports+json', 'application/csp-report', 'application/json'];
const MAX_REPORT_BYTES = '16kb';
const MAX_VIOLATIONS_PER_REQUEST = 10;
const MAX_TEXT = 200;
const DIRECTIVE = /^[a-z-]{1,40}$/;
const KEYWORD = /^[a-z-]{1,30}$/;

function record(value: unknown): Record<string, unknown> | null {
  return typeof value === 'object' && value !== null ? (value as Record<string, unknown>) : null;
}

function addressOf(value: unknown, part: 'path' | 'resource'): string {
  if (typeof value !== 'string') return 'unknown';
  if (KEYWORD.test(value)) return value;
  if (!URL.canParse(value)) return 'unknown';
  const url = new URL(value);
  // `data:` and `blob:` addresses carry content, so only their scheme is kept.
  if (!url.protocol.startsWith('http') && !url.protocol.startsWith('ws')) return url.protocol;
  const text = part === 'path' ? url.pathname : `${url.origin}${url.pathname}`;
  return text.slice(0, MAX_TEXT);
}

function violation(directive: unknown, blocked: unknown, document: unknown): CspViolation | null {
  const name = typeof directive === 'string' ? (directive.split(' ')[0] ?? '') : '';
  if (!DIRECTIVE.test(name)) return null;
  return {
    directive: name,
    blocked: addressOf(blocked, 'resource'),
    route: addressOf(document, 'path'),
  };
}

function violationOf(entry: unknown): CspViolation | null {
  const report = record(entry);
  const legacy = record(report?.['csp-report']);
  if (legacy) {
    return violation(
      legacy['effective-directive'] ?? legacy['violated-directive'],
      legacy['blocked-uri'],
      legacy['document-uri'],
    );
  }
  const body = report?.['type'] === 'csp-violation' ? record(report['body']) : null;
  if (!body) return null;
  return violation(
    body['effectiveDirective'],
    body['blockedURL'],
    body['documentURL'] ?? report?.['url'],
  );
}

/** Reads both shapes browsers send: the Reporting API and the older `csp-report` document. */
export function parseViolations(body: unknown): CspViolation[] {
  const reports: unknown[] = Array.isArray(body) ? body : [body];
  return reports
    .slice(0, MAX_VIOLATIONS_PER_REQUEST)
    .map(violationOf)
    .filter((found) => found !== null);
}

/**
 * `POST /csp-report`: logs a sample of the violations and always answers 204. The log never
 * holds the IP address, the user agent, the referrer or a sample of the blocked content.
 */
export function cspReport(options: CspReportOptions = {}): Router {
  const { sampleRate = DEFAULT_SAMPLE_RATE, random = Math.random, log = console.warn } = options;
  const accept: RequestHandler = (request, response) => {
    for (const found of parseViolations(request.body)) {
      if (random() >= sampleRate) continue;
      log(JSON.stringify({ 'event.category': 'security', event: 'csp.violation', ...found }));
    }
    response.status(204).end();
  };
  // A report that cannot be read is dropped; the browser can do nothing with an error.
  const drop: ErrorRequestHandler = (error, _request, response, next) => {
    if (response.headersSent) {
      next(error);
      return;
    }
    response.status(204).end();
  };
  const router = express.Router();
  router.post(
    CSP_REPORT_PATH,
    express.json({ type: REPORT_TYPES, limit: MAX_REPORT_BYTES }),
    accept,
    drop,
  );
  return router;
}

/** The rate of `MU_CSP_REPORT_SAMPLE`, or the default when it is missing or not a share. */
export function sampleRateFrom(value: string | undefined): number {
  const rate = value?.trim() ? Number(value) : Number.NaN;
  return rate >= 0 && rate <= 1 ? rate : DEFAULT_SAMPLE_RATE;
}
