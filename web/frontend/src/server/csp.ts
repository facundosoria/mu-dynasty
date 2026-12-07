import { randomBytes } from 'node:crypto';

/** The only place where the Content Security Policy is written (06-seguridad.md, section 4). */

const NONCE_BYTES = 16;

export const CSP_REPORT_PATH = '/csp-report';
export const REPORTING_ENDPOINTS = `csp="${CSP_REPORT_PATH}"`;

const TURNSTILE = 'https://challenges.cloudflare.com';
const TURNSTILE_ROUTE = /^\/registro(?:\/|$)/;

/**
 * `angular` and `angular#bundler` belong to the framework; `mu-script-url` is the one of
 * `ScriptLoaderService` (core/platform). `angular#unsafe-bypass` is deliberately absent.
 */
export const TRUSTED_TYPES_POLICIES = ['angular', 'angular#bundler', 'mu-script-url'] as const;

export interface CspOptions {
  /** The dev server reloads through a web socket. */
  readonly development?: boolean;
  /**
   * The mock build is served over plain HTTP, on a phone of the local network too, where the
   * upgrade would send every script, style and font to a TLS port nobody listens on. Only
   * that build leaves `upgrade-insecure-requests` out, as it leaves HSTS to the real site.
   */
  readonly plainHttp?: boolean;
}

/** A new value for each response. */
export function createNonce(): string {
  return randomBytes(NONCE_BYTES).toString('base64');
}

/** Puts the nonce of a response where Angular left the placeholder of the build. */
export function applyNonce(html: string, placeholder: string, nonce: string): string {
  // A function as replacement: the `$` sequences of a replacement text are never interpreted.
  return html.replaceAll(placeholder, () => nonce);
}

/**
 * The preload links that `@angular/ssr` appends to a page carry no nonce, and
 * `'strict-dynamic'` blocks them. Only that exact markup, for a file of the build, gets one.
 */
const APPENDED_PRELOAD = /<link rel="modulepreload" href="((?:chunk|main)-[\w-]+\.js)">/g;

export function stampModulePreloads(html: string, nonce: string): string {
  return html.replace(
    APPENDED_PRELOAD,
    (_link, href: string) => `<link rel="modulepreload" href="${href}" nonce="${nonce}">`,
  );
}

/** The dev server adds its reload client to the page without a nonce. */
const DEV_CLIENT = '<script type="module" src="/@vite/client">';

export function stampDevClient(html: string, nonce: string): string {
  return html.replace(DEV_CLIENT, () => DEV_CLIENT.replace('>', ` nonce="${nonce}">`));
}

export function buildCsp(nonce: string, route: string, options: CspOptions = {}): string {
  const turnstile = TURNSTILE_ROUTE.test(route);
  const scripts = [`'nonce-${nonce}'`, "'strict-dynamic'", ...(turnstile ? [TURNSTILE] : [])];
  const connections = ["'self'", ...(options.development ? ['ws:'] : [])];
  const directives: readonly (readonly [string, ...string[]])[] = [
    ['default-src', "'none'"],
    ['script-src', ...scripts],
    ['style-src-elem', "'self'", `'nonce-${nonce}'`],
    ['style-src-attr', "'none'"],
    ['img-src', "'self'", 'data:'],
    ['font-src', "'self'"],
    ['connect-src', ...connections],
    ['manifest-src', "'self'"],
    ['worker-src', "'none'"],
    ['frame-src', turnstile ? TURNSTILE : "'none'"],
    ['object-src', "'none'"],
    // `index.html` has `<base href="/">`; a base pointing anywhere else stays blocked.
    ['base-uri', "'self'"],
    ['form-action', "'self'"],
    ['frame-ancestors', "'none'"],
    ...(options.plainHttp ? [] : [['upgrade-insecure-requests'] as const]),
    ['require-trusted-types-for', "'script'"],
    ['trusted-types', ...TRUSTED_TYPES_POLICIES],
    ['report-to', 'csp'],
  ];
  return directives.map((directive) => directive.join(' ')).join('; ');
}
