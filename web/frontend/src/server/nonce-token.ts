/**
 * What Angular writes as the nonce while building and prerendering. `index.html` carries it in
 * `ngCspNonce`, and `scripts/gen-nonce-placeholder.ts` swaps it, in the output of each build,
 * for a random placeholder of the same length: the asset sizes of the manifest stay valid.
 */
export const NONCE_TOKEN = 'MU_NONCE_PLACEHOLDER_0000000000000000000000';

/** Name of the file, next to the server bundle, with the placeholder of that build. */
export const PLACEHOLDER_FILE = 'nonce-placeholder';
