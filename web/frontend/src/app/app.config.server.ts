import { CSP_NONCE, type ApplicationConfig, mergeApplicationConfig } from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { provideServerApiBackend } from '@core';
import { WIKI_DATA_LOADER, createFileWikiDataLoader } from '@data-access/wiki';
import { readFile } from 'node:fs/promises';
import { resolve } from 'node:path';
import { NONCE_TOKEN } from '../server/nonce-token';
import { appConfig } from './app.config';
import { SERVER_ROUTES } from './app.routes.server';
import { DEV_SERVER_INTERCEPTORS } from './dev';

const serverConfig: ApplicationConfig = {
  providers: [
    provideServerRendering(withRoutes(SERVER_ROUTES)),
    // Never a real nonce: the server gives each response its own (src/server/csp.ts).
    { provide: CSP_NONCE, useValue: NONCE_TOKEN },
    provideServerApiBackend(...DEV_SERVER_INTERCEPTORS),
    {
      provide: WIKI_DATA_LOADER,
      // The file of the build next to the server bundle, or the one among the sources.
      useFactory: () =>
        createFileWikiDataLoader(
          (path: string | URL) => readFile(path, 'utf8'),
          [
            new URL('../browser/wiki/wiki-data.json', import.meta.url),
            resolve('public/wiki/wiki-data.json'),
          ],
        ),
    },
  ],
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
