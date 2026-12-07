// Lighthouse measures transferred bytes and the time they take, and the Node server leaves
// compression, TLS and HTTP/2 to nginx. This proxy plays that role so the budgets are checked
// against what a visitor downloads, the way it is served in production.
import { get } from 'node:http';
import { setTimeout as delay } from 'node:timers/promises';
import { getCertificate } from '@vitejs/plugin-basic-ssl';
import { createCompressionServer } from './compression-server';

const UPSTREAM_PORT = 4000;
const PROXY_PORT = 4001;
const RETRY_MS = 250;
/** A throwaway certificate, made on the first run: no key is kept in the repository. */
const CERTIFICATE_DIR = 'node_modules/.cache/compression-proxy';

function isUpstreamUp(): Promise<boolean> {
  return new Promise((resolve) => {
    get({ port: UPSTREAM_PORT, path: '/' }, (response) => {
      response.resume();
      resolve(true);
    }).on('error', () => {
      resolve(false);
    });
  });
}

const certificate = await getCertificate(CERTIFICATE_DIR, 'localhost', ['localhost']);
while (!(await isUpstreamUp())) await delay(RETRY_MS);

createCompressionServer(UPSTREAM_PORT, certificate).listen(PROXY_PORT, () => {
  console.log(`Compression proxy ready on https://localhost:${String(PROXY_PORT)}`);
});
