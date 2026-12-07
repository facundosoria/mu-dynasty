# syntax=docker/dockerfile:1
# The mock server of Stage A, as a single bundle. Build context: the root of the repository.

FROM node:24-trixie-slim@sha256:4d00acb4bcc42c454c4eb801526f7ad7f772ea3bd4fd168c5cc2e384abcbb9d4 AS dependencies
WORKDIR /app/web/frontend
COPY web/frontend/package.json web/frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund

FROM dependencies AS build
COPY web/api/ /app/web/api/
COPY web/frontend/ ./
COPY docs/wiki/data/wiki-data.json /app/docs/wiki/data/wiki-data.json
# The bundle keeps the place of `mocks/server.ts`: the content is read relative to it.
RUN npm run api:generate \
 && npx esbuild mocks/server.ts --bundle --platform=node --format=esm --target=node24 \
      --outfile=/out/server.mjs \
      --banner:js="import { createRequire } from 'node:module'; const require = createRequire(import.meta.url);"

FROM gcr.io/distroless/nodejs24-debian13:nonroot@sha256:675c532423b908f9e56f9d60a4e62309b63cd2a3175acb90a46b96f7ee68e121 AS runtime
WORKDIR /app/web/frontend/mocks
COPY --from=build /out/server.mjs ./
COPY web/content/ /app/web/content/
COPY docs/wiki/data/wiki-data.json /app/docs/wiki/data/wiki-data.json
ENV NODE_ENV=production \
    MU_MOCK_PORT=4010
USER 10001:10001
EXPOSE 4010
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=3 \
  CMD ["/nodejs/bin/node", "-e", "fetch(`http://127.0.0.1:${process.env.MU_MOCK_PORT}/healthz`).then((r) => process.exit(r.ok ? 0 : 1), () => process.exit(1))"]
CMD ["server.mjs"]
