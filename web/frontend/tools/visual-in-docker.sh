#!/usr/bin/env bash
# Runs inside the Playwright container; started by visual-in-docker.ts, which sets the mounts.
set -euo pipefail

# A copy, so the run never writes generated code or builds into the worktree.
tar -C /src/web \
  --exclude=node_modules \
  --exclude=__screenshots__ \
  --exclude=./frontend/dist \
  --exclude=./frontend/.angular \
  --exclude=./frontend/coverage \
  --exclude=./frontend/reports \
  --exclude=./frontend/test-results \
  --exclude=./frontend/playwright-report \
  -cf - . | tar -C /work/web -xf -
cd /work/web/frontend

npm ci --no-audit --no-fund
# Once before the two servers of the suite, which would otherwise generate at the same time.
npm run generate

status=0
npm run e2e:visual -- --workers=2 "$@" || status=$?

rm -rf /out/test-results /out/playwright-report
for folder in test-results playwright-report; do
  if [ -d "$folder" ]; then cp -r "$folder" "/out/$folder"; fi
done
exit "$status"
