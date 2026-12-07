// @vitest-environment node
import express from 'express';
import { request, type Server } from 'node:http';
import type { AddressInfo } from 'node:net';
import { originFormOnly } from './request-target';

describe('originFormOnly', () => {
  let server: Server;

  beforeAll(async () => {
    const app = express();
    app.use(originFormOnly);
    app.use('/api', (_request, response) => {
      response.send('passed');
    });
    await new Promise<void>((resolve) => {
      server = app.listen(0, '127.0.0.1', () => {
        resolve();
      });
    });
  });

  afterAll(() => {
    server.close();
  });

  function statusOf(path: string): Promise<number | undefined> {
    const { port } = server.address() as AddressInfo;
    return new Promise((resolve, reject) => {
      // `path` is written into the request line as it is.
      request({ host: '127.0.0.1', port, path }, (response) => {
        response.resume();
        resolve(response.statusCode);
      })
        .on('error', reject)
        .end();
    });
  }

  it.each(['/api/launch?x=1', '/api//double?next=//other.host'])(
    'lets the path %s through',
    async (path) => {
      expect(await statusOf(path)).toBe(200);
    },
  );

  it.each([
    'http://other.host/api/x',
    'https://other.host:81/api/x',
    '//other.host/api/x',
    '//other.host',
    '/\\other.host/api/x',
    '*',
  ])('refuses the target %s', async (target) => {
    expect(await statusOf(target)).toBe(400);
  });
});
