// What nginx does in front of the site in production, as far as a measure cares: HTTP/2 over TLS
// and compressed text.
import { request, type IncomingMessage, type OutgoingHttpHeaders } from 'node:http';
import {
  createSecureServer,
  type Http2SecureServer,
  type Http2ServerRequest,
  type Http2ServerResponse,
} from 'node:http2';
import { createGzip } from 'node:zlib';

const COMPRESSIBLE = /^(text\/|application\/(javascript|json|xml|manifest\+json)|image\/svg)/;
/** About one connection of HTTP/1.1, which HTTP/2 refuses to carry. */
const CONNECTION_HEADERS = ['connection', 'keep-alive', 'proxy-connection', 'transfer-encoding'];

/** The headers of a request as the HTTP/1.1 server behind understands them. */
function forwarded({ headers }: Http2ServerRequest): OutgoingHttpHeaders {
  const plain = Object.fromEntries(
    Object.entries(headers).filter(([name]) => !name.startsWith(':')),
  );
  const authority = headers[':authority'];
  return authority === undefined ? plain : { ...plain, host: authority };
}

function respond(
  incoming: Http2ServerRequest,
  source: IncomingMessage,
  target: Http2ServerResponse,
): void {
  const headers = Object.fromEntries(
    Object.entries(source.headers).filter(([name]) => !CONNECTION_HEADERS.includes(name)),
  );
  const accepted = incoming.headers['accept-encoding'] ?? '';
  const compress =
    accepted.includes('gzip') &&
    headers['content-encoding'] === undefined &&
    COMPRESSIBLE.test(source.headers['content-type'] ?? '');
  source.on('error', () => {
    target.stream.destroy();
  });

  if (!compress) {
    target.writeHead(source.statusCode ?? 502, headers);
    source.pipe(target);
    return;
  }
  delete headers['content-length'];
  target.writeHead(source.statusCode ?? 502, {
    ...headers,
    'content-encoding': 'gzip',
    vary: 'accept-encoding',
  });
  source.pipe(createGzip()).pipe(target);
}

/**
 * A server that answers over HTTP/2 with what the one on `upstreamPort` says, compressed.
 * `pem` holds both the key and the certificate.
 */
export function createCompressionServer(upstreamPort: number, pem: string): Http2SecureServer {
  return createSecureServer({ key: pem, cert: pem }, (incoming, outgoing) => {
    const options = {
      port: upstreamPort,
      method: incoming.method,
      path: incoming.url,
      headers: forwarded(incoming),
    };
    const upstream = request(options, (response) => {
      // A visitor that left meanwhile takes nothing.
      if (outgoing.stream.destroyed) response.resume();
      else respond(incoming, response, outgoing);
    });
    upstream.on('error', () => {
      if (outgoing.headersSent) outgoing.stream.destroy();
      else outgoing.writeHead(502).end();
    });
    incoming.pipe(upstream);
  });
}
