# syntax=docker/dockerfile:1
# The site: Angular with server side rendering. Build context: the root of the repository.
#   docker build -f web/deploy/docker/frontend.Dockerfile --build-arg CONFIGURATION=production \
#     --build-arg MU_SITE_ORIGIN=https://the.public.address .

FROM node:24-trixie-slim@sha256:4d00acb4bcc42c454c4eb801526f7ad7f772ea3bd4fd168c5cc2e384abcbb9d4 AS dependencies
WORKDIR /app/web/frontend
COPY web/frontend/package.json web/frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund

FROM dependencies AS build
# `mock` serves the mock server over plain HTTP; `production` is the real site.
ARG CONFIGURATION=production
# The public origin of the site. The prerendered pages of the wiki carry it in their
# canonical link, so a production build needs it: the environment of the running container
# comes too late for them.
ARG MU_SITE_ORIGIN=""
ENV MU_SITE_ORIGIN="$MU_SITE_ORIGIN"
COPY web/api/ /app/web/api/
# The search index is built from the notes and the questions of the repository.
COPY web/content/ /app/web/content/
COPY web/frontend/ ./
COPY docs/wiki/data/wiki-data.json /app/docs/wiki/data/wiki-data.json
RUN case "$CONFIGURATION" in \
      production) \
        case "$MU_SITE_ORIGIN" in \
          ""|*//localhost*|*//127.0.0.1*) \
            echo "A production build needs --build-arg MU_SITE_ORIGIN=<public origin>, not '$MU_SITE_ORIGIN'" >&2; \
            exit 1 ;; \
        esac; \
        npm run build ;; \
      mock) MU_SITE_ORIGIN="${MU_SITE_ORIGIN:-http://localhost:8080}" npm run build:mock ;; \
      *) echo "CONFIGURATION must be mock or production, not '$CONFIGURATION'" >&2; exit 1 ;; \
    esac

# No shell, no package manager. The server bundle carries its dependencies, so no
# node_modules is copied.
FROM gcr.io/distroless/nodejs24-debian13:nonroot@sha256:675c532423b908f9e56f9d60a4e62309b63cd2a3175acb90a46b96f7ee68e121 AS runtime
WORKDIR /app
COPY --from=build /app/web/frontend/dist/frontend/ ./
ENV NODE_ENV=production \
    PORT=4000
USER 10001:10001
EXPOSE 4000
HEALTHCHECK --interval=10s --timeout=3s --start-period=10s --retries=3 \
  CMD ["/nodejs/bin/node", "-e", "fetch(`http://127.0.0.1:${process.env.PORT}/healthz`).then((r) => process.exit(r.ok ? 0 : 1), () => process.exit(1))"]
CMD ["server/server.mjs"]
