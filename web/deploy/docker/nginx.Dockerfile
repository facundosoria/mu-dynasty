# syntax=docker/dockerfile:1
# The reverse proxy: the unprivileged nginx image with the fixes Alpine published after it
# was built. The configuration is mounted by the compose (../nginx).

FROM nginxinc/nginx-unprivileged:1.31-alpine-slim@sha256:a8cb0f33d51fa107c96fd2bd3a71aaf564ec131e9d2bdf8700944f0ed8b170d7
USER 0:0
RUN apk upgrade --no-cache
USER 101:101
