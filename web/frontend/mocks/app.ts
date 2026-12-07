import { createMiddleware } from '@mswjs/http-middleware';
import express, { type Express, type Request, type Response } from 'express';
import { resolve } from 'node:path';
import { cacheControlFor } from './cache-policy';
import { handlersFor } from './handlers';
import { SCENARIO_NAMES, scenarioFromCookie } from './scenario';

/**
 * The item icons of the game, served from the checkout of OpenMU as nginx does in the
 * compose (deploy/nginx). A checkout without them names another folder.
 */
function itemImagesFolder(): string {
  return resolve(
    process.env['MU_ITEM_IMAGES_DIR'] ??
      resolve(import.meta.dirname, '../../../OpenMU/src/Web/ItemEditor/wwwroot/img/items'),
  );
}

/** Sets the cache policy once the status is known, just before the headers leave. */
function applyCachePolicy(request: Request, response: Response): void {
  const writeHead = response.writeHead.bind(response);
  Object.assign(response, {
    writeHead: (status: number, ...rest: unknown[]): unknown => {
      response.setHeader('Cache-Control', cacheControlFor(request.path, status));
      // The scenario travels in a cookie: what one stored must not answer another.
      response.setHeader('Vary', 'Cookie');
      return Reflect.apply(writeHead, response, [status, ...rest]);
    },
  });
}

/** The mock back end: the MSW handlers under /api, with the scenario chosen per request. */
export function createMockApp(): Express {
  const app = express();
  const byScenario = new Map(
    SCENARIO_NAMES.map((name) => [name, createMiddleware(...handlersFor(name))]),
  );

  app.get('/healthz', (_request, response) => {
    response.type('text').send('ok');
  });

  // An icon the folder does not have is a plain 404: some variants were never drawn.
  app.use('/img/items', express.static(itemImagesFolder()), (_request, response) => {
    response.sendStatus(404);
  });

  app.use((request, response, next) => {
    if (!request.path.startsWith('/api/')) {
      next();
      return;
    }
    const scenario = scenarioFromCookie(request.headers.cookie ?? null);
    if (scenario === 'network-down') {
      request.socket.destroy();
      return;
    }
    applyCachePolicy(request, response);
    void byScenario.get(scenario)?.(request, response, next);
  });

  return app;
}
