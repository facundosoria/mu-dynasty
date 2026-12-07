import type { RequestHandler } from 'express';

/** One slash, and not followed by another: in an `http` address `\` counts as a slash too. */
const PATH = /^\/(?![/\\])/;

/**
 * A browser asks a server for a path. A request line with a whole address
 * (`GET http://other.host/api/x`) reaches the routes all the same, and whatever builds an
 * address from it would call that other host. A target starting with two slashes names a host
 * too, and the render fails on it with a trace in the log. Both are refused, silently, before
 * any route sees them.
 */
export const originFormOnly: RequestHandler = (request, response, next) => {
  if (PATH.test(request.originalUrl)) {
    next();
    return;
  }
  response.status(400).type('text').send('Bad request');
};
