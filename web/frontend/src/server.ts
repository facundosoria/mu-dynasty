import {
  AngularNodeAppEngine,
  createNodeRequestHandler,
  isMainModule,
  writeResponseToNodeResponse,
} from '@angular/ssr/node';
import express, { type ErrorRequestHandler, type Express, type RequestHandler } from 'express';
import { request as httpRequest } from 'node:http';
import { join } from 'node:path';
import { pipeline } from 'node:stream';
import { requireAllowedHosts } from './server/allowed-hosts';
import { cspReport, sampleRateFrom } from './server/csp-report';
import { htmlPolicy } from './server/html-response';
import { readPlaceholder } from './server/nonce-placeholder';
import { NONCE_TOKEN } from './server/nonce-token';
import { originFormOnly } from './server/request-target';

const DEFAULT_PORT = '4000';
const DEFAULT_API_ORIGIN = 'http://127.0.0.1:4010';
/**
 * The build writes a hash into the name of what it emits, and `search:index` into the name of
 * the index of the search: those files can be cached for ever.
 */
const HASHED_FILE =
  /[\\/](?:(?:main|chunk|polyfills|styles)-[\w-]{8}\.(?:js|css)|media[\\/][^\\/]+-[\w-]{8}\.\w+|search[\\/]search-index\.[0-9a-f]{10}\.json)$/;
const ERROR_PAGE =
  '<!doctype html><html lang="es-AR"><meta charset="utf-8"><title>Error · MU Dynasty</title>' +
  '<h1>Algo salió mal</h1><p>Probá de nuevo en un momento.</p></html>';

const browserDistFolder = join(import.meta.dirname, '../browser');

/**
 * The single place for headers and policies of every response (06-seguridad.md, section 6).
 * The headers that do not depend on the render belong to nginx (deploy/nginx).
 */
function applyResponsePolicies(app: Express): Express {
  // The dev server and the build import this module; only the built server runs it.
  const standalone = isMainModule(import.meta.url);
  if (standalone && MU_API_MODE !== 'mock') requireAllowedHosts(process.env['NG_ALLOWED_HOSTS']);
  app.disable('x-powered-by');
  app.use(originFormOnly);
  app.use(
    htmlPolicy({
      placeholder: standalone ? readPlaceholder(import.meta.dirname) : NONCE_TOKEN,
      development: !standalone,
      plainHttp: MU_API_MODE === 'mock',
    }),
  );
  app.use(cspReport({ sampleRate: sampleRateFrom(process.env['MU_CSP_REPORT_SAMPLE']) }));
  // The static files of the build ignore folders that start with a dot; this one is public.
  app.use('/.well-known', express.static(join(import.meta.dirname, '../browser/.well-known')));
  return app;
}

/** Stands in for the reverse proxy while the API is the mock server. */
function forwardToApi(origin: URL): RequestHandler {
  return (request, response) => {
    // Only a path gets here (originFormOnly), never a host.
    const target = new URL(request.originalUrl, origin);
    // Nor may its dots lead out of the prefix that is forwarded.
    if (!`${target.pathname}/`.startsWith(`${request.baseUrl}/`)) {
      response.status(404).type('text').send('Not found');
      return;
    }
    const upstream = httpRequest(
      // nosemgrep: mu-no-user-url -- the origin is the one of the environment
      target,
      { method: request.method, headers: { ...request.headers, host: origin.host } },
      (answer) => {
        // The browser may have left while the API was still answering.
        if (response.destroyed) {
          answer.destroy();
          return;
        }
        response.writeHead(answer.statusCode ?? 502, answer.headers);
        pipeline(answer, response, (error) => {
          if (error) response.destroy();
        });
      },
    );
    // A connection that fails must look like one to the browser, not like a bad gateway.
    upstream.on('error', () => response.destroy());
    response.on('close', () => upstream.destroy());
    request.pipe(upstream);
  };
}

/** Answers a failed render without any internal detail. */
const renderError: ErrorRequestHandler = (error: unknown, _request, response, next) => {
  console.error(error instanceof Error ? error.message : 'Render failed');
  if (response.headersSent) {
    next(error);
    return;
  }
  response.status(500).type('html').send(ERROR_PAGE);
};

const app = express();
const angularApp = new AngularNodeAppEngine();

applyResponsePolicies(app);

app.get('/healthz', (_request, response) => {
  response.type('text').send('ok');
});

if (MU_API_MODE === 'mock') {
  const forward = forwardToApi(new URL(process.env['MU_API_ORIGIN'] ?? DEFAULT_API_ORIGIN));
  // The item icons stay out of the build; without nginx in front, the mock serves them too.
  app.use(['/api', '/img/items'], forward);
}

app.use(
  express.static(browserDistFolder, {
    index: false,
    redirect: false,
    cacheControl: false,
    setHeaders: (response, path) => {
      response.setHeader(
        'Cache-Control',
        HASHED_FILE.test(path) ? 'public, max-age=31536000, immutable' : 'no-cache',
      );
    },
  }),
);

app.use((req, res, next) => {
  angularApp
    .handle(req)
    .then((response) => {
      if (!response) {
        next();
        return;
      }
      return writeResponseToNodeResponse(response, res);
    })
    .catch(next);
});

app.use(renderError);

if (isMainModule(import.meta.url)) {
  const port = process.env['PORT'] ?? DEFAULT_PORT;
  app.listen(port, (error) => {
    if (error) {
      throw error;
    }
    console.log(`Node Express server listening on http://localhost:${port}`);
  });
}

/** Request handler used by the Angular CLI during the dev server and the build. */
export const reqHandler = createNodeRequestHandler(app);
