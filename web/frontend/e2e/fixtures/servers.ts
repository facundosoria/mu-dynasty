/**
 * Where the servers of a run listen. The variables are the ones the servers read themselves,
 * so a run on other ports only needs the environment.
 */
const env = process.env;

export const APP_PORT = env['PORT'] ?? '4000';
export const MOCK_PORT = env['MU_MOCK_PORT'] ?? '4010';

/** The tests use `localhost` for both: cookies ignore the port, but not the host name. */
export const APP_URL = `http://localhost:${APP_PORT}`;
export const MOCK_URL = `http://localhost:${MOCK_PORT}`;

/** What the server render asks: IPv4, as its own default does. */
export const API_ORIGIN = env['MU_API_ORIGIN'] ?? `http://127.0.0.1:${MOCK_PORT}`;
