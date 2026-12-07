import type { RequestHandler, Response } from 'express';
import {
  applyNonce,
  buildCsp,
  type CspOptions,
  createNonce,
  REPORTING_ENDPOINTS,
  stampDevClient,
  stampModulePreloads,
} from './csp';

export interface HtmlPolicyOptions extends CspOptions {
  readonly placeholder: string;
  readonly log?: (message: string) => void;
}

/** A page with a nonce is never reused: not by a shared cache, not without asking again. */
const HTML_CACHE_CONTROL = 'private, no-cache';
const FAILURE_PAGE =
  '<!doctype html><html lang="es-AR"><meta charset="utf-8"><title>Error · MU Dynasty</title>' +
  '<h1>Algo salió mal</h1><p>Probá de nuevo en un momento.</p></html>';

/** Files that are never HTML keep their conditional and range requests. */
const ASSET_PATH = /\.(?:js|css|map|json|woff2|png|jpe?g|webp|avif|svg|ico|txt|webmanifest)$/i;
const VALIDATOR_HEADERS = ['if-none-match', 'if-modified-since', 'if-range', 'range'] as const;
const BODY_HEADERS = ['content-length', 'etag', 'last-modified', 'accept-ranges'] as const;

type Callback = (error?: Error | null) => void;

function toBuffer(chunk: unknown, encoding: unknown): Buffer | null {
  if (typeof chunk === 'string') {
    return Buffer.from(chunk, typeof encoding === 'string' ? (encoding as BufferEncoding) : 'utf8');
  }
  return chunk instanceof Uint8Array ? Buffer.from(chunk) : null;
}

function callbackOf(args: readonly unknown[]): Callback | undefined {
  return args.find((arg): arg is Callback => typeof arg === 'function');
}

/** Moves the headers given to `writeHead` into the response, where they can be read. */
function adoptHeaders(response: Response, headers: unknown): void {
  if (Array.isArray(headers)) {
    for (let index = 0; index + 1 < headers.length; index += 2) {
      response.setHeader(String(headers[index]), headers[index + 1] as string);
    }
  } else if (typeof headers === 'object' && headers !== null) {
    for (const [name, value] of Object.entries(headers)) {
      if (value !== undefined) response.setHeader(name, value as string);
    }
  }
}

/**
 * Holds every `text/html` answer until it is complete, then gives it a nonce of its own and
 * the policy that names it. Everything else goes through untouched.
 */
function guard(response: Response, route: string, options: HtmlPolicyOptions): void {
  const original = {
    writeHead: response.writeHead.bind(response) as (...args: unknown[]) => Response,
    write: response.write.bind(response) as (...args: unknown[]) => boolean,
    end: response.end.bind(response) as (...args: unknown[]) => Response,
    flushHeaders: response.flushHeaders.bind(response),
  };
  const chunks: Buffer[] = [];
  let released = false;

  const isHeld = (): boolean => {
    const type = String(response.getHeader('content-type') ?? '');
    return !released && type.toLowerCase().startsWith('text/html');
  };

  const keep = (chunk: unknown, encoding: unknown): void => {
    const buffer = toBuffer(chunk, encoding);
    if (buffer) chunks.push(buffer);
  };

  const release = (callback: Callback | undefined): void => {
    const nonce = createNonce();
    let html = applyNonce(Buffer.concat(chunks).toString('utf8'), options.placeholder, nonce);
    if (html.toLowerCase().includes(options.placeholder.toLowerCase())) {
      (options.log ?? console.error)(`The nonce placeholder survived in the answer to ${route}`);
      response.statusCode = 500;
      html = FAILURE_PAGE;
    }
    html = stampModulePreloads(html, nonce);
    if (options.development) html = stampDevClient(html, nonce);
    const body = Buffer.from(html, 'utf8');
    released = true;
    for (const name of BODY_HEADERS) response.removeHeader(name);
    response.setHeader('Content-Security-Policy', buildCsp(nonce, route, options));
    response.setHeader('Reporting-Endpoints', REPORTING_ENDPOINTS);
    response.setHeader('Cache-Control', HTML_CACHE_CONTROL);
    // The body of a HEAD request is never written, so its length is unknown.
    if (response.req.method !== 'HEAD') response.setHeader('Content-Length', body.length);
    original.end(body, callback);
  };

  Object.assign(response, {
    writeHead: (status: number, ...rest: unknown[]): Response => {
      if (!released) {
        adoptHeaders(response, typeof rest[0] === 'string' ? rest[1] : rest[0]);
        response.statusCode = status;
        if (isHeld()) return response;
      }
      return original.writeHead(status, ...rest);
    },
    flushHeaders: (): void => {
      if (!isHeld()) original.flushHeaders();
    },
    write: (...args: unknown[]): boolean => {
      if (!isHeld()) return original.write(...args);
      keep(args[0], args[1]);
      const callback = callbackOf(args);
      if (callback) process.nextTick(callback);
      return true;
    },
    end: (...args: unknown[]): Response => {
      if (!isHeld()) return original.end(...args);
      keep(args[0], args[1]);
      release(callbackOf(args));
      return response;
    },
  });
}

/** The single exit of the HTML of the server, rendered or read from disk (ADR 0021). */
export function htmlPolicy(options: HtmlPolicyOptions): RequestHandler {
  return (request, response, next) => {
    // A "not modified" answer would pair a stored page with the policy of another nonce.
    if (!ASSET_PATH.test(request.path)) {
      for (const name of VALIDATOR_HEADERS) Reflect.deleteProperty(request.headers, name);
    }
    guard(response, request.path, options);
    next();
  };
}
