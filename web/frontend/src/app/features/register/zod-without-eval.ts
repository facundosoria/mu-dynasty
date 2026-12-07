import { config } from 'zod';

/**
 * Zod compiles its object parsers with `new Function` when it can, and finds out by trying: the
 * policy of the site blocks the attempt and reports it. This has to run before any schema is
 * built, so it is the first import of the routes of the registration.
 */
config({ jitless: true });
