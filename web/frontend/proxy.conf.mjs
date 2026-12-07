const MOCK_SERVER = 'http://127.0.0.1:4010';

/** The proxy of `ng serve` to the mock server. */
export default {
  // The item icons of the wiki are not part of the build.
  '/img/items': { target: MOCK_SERVER, secure: false },
  '/api': {
    target: MOCK_SERVER,
    secure: false,
    configure: (proxy) => {
      // A connection that fails must look like one to the browser, not like a bad gateway.
      proxy.on('error', (_error, _request, response) => response.destroy());
    },
  },
};
