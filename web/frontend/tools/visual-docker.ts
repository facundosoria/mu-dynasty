// How the visual suite is run in the Playwright container of the CI from a developer machine.
import { createHash } from 'node:crypto';
import { basename, join } from 'node:path';
import { parse } from 'yaml';

/** Where the container sees things; `visual-in-docker.sh` uses the same paths. */
const SOURCE = '/src/web';
const WORK = '/work/web/frontend';

/** One cache for every worktree: npm reads and writes it safely from several processes. */
export const NPM_CACHE_VOLUME = 'mu-web-visual-npm-cache';

/** The image of the `visual` job, so there is a single place that names it. */
export function visualImage(workflow: string): string {
  const parsed = parse(workflow) as {
    jobs?: { visual?: { container?: { image?: string } } };
  };
  const image = parsed.jobs?.visual?.container?.image;
  if (!image) throw new Error('web-ci.yml does not name a container image for the visual job');
  return image;
}

/** The browsers of the image only match the test runner of the same version. */
export function assertSameVersion(image: string, lockfile: string): void {
  const lock = JSON.parse(lockfile) as { packages: Record<string, { version?: string }> };
  const version = lock.packages['node_modules/@playwright/test']?.version;
  if (!version) throw new Error('package-lock.json does not list @playwright/test');
  if (!image.split(':')[1]?.startsWith(`v${version}-`)) {
    throw new Error(`The image ${image} does not match @playwright/test ${version}`);
  }
}

/** A name per worktree: two of them never share the modules nor run under one name. */
export function worktreeId(repository: string): string {
  const name = basename(repository)
    .toLowerCase()
    .replaceAll(/[^a-z0-9]+/g, '-');
  const hash = createHash('sha1').update(repository.toLowerCase()).digest('hex').slice(0, 8);
  return `${name}-${hash}`;
}

export interface VisualRun {
  readonly repository: string;
  readonly image: string;
  /** Extra arguments of `playwright test`, for example `--update-snapshots`. */
  readonly testArguments: readonly string[];
}

/** What the run writes into the worktree; both folders have to exist before it starts. */
export function writableFolders(repository: string): { references: string; reports: string } {
  const frontend = join(repository, 'web', 'frontend');
  return {
    references: join(frontend, 'e2e', 'visual', '__screenshots__'),
    reports: join(frontend, 'test-results', 'visual-docker'),
  };
}

/**
 * Unless references are asked for, none is written: Playwright's own default writes the ones
 * that are missing, so the next run would pass against a picture nobody looked at.
 */
function referenceMode(testArguments: readonly string[]): string[] {
  const asked = testArguments.some((a) => /^(-u|--update-snapshots(=|$))/.test(a));
  return asked ? [] : ['--update-snapshots=none'];
}

/**
 * The arguments of `docker`. No port is published, so the servers of the container never meet
 * the ones of the host. The sources are read only: the run works on a copy.
 */
export function dockerArguments({ repository, image, testArguments }: VisualRun): string[] {
  const id = worktreeId(repository);
  const { references, reports } = writableFolders(repository);
  const bind = (source: string, target: string, readonly = false) => [
    '--mount',
    `type=bind,source=${source},target=${target}${readonly ? ',readonly' : ''}`,
  ];
  const volume = (source: string, target: string) => [
    '--mount',
    `type=volume,source=${source},target=${target}`,
  ];
  return [
    'run',
    '--rm',
    '--init',
    '--shm-size=1g',
    '--name',
    `mu-web-visual-${id}`,
    ...bind(join(repository, 'web'), SOURCE, true),
    ...bind(join(repository, 'docs', 'wiki', 'data'), '/work/docs/wiki/data', true),
    ...bind(references, `${WORK}/e2e/visual/__screenshots__`),
    ...bind(reports, '/out'),
    ...volume(`mu-web-visual-modules-${id}`, `${WORK}/node_modules`),
    ...volume(NPM_CACHE_VOLUME, '/root/.npm'),
    image,
    'bash',
    `${SOURCE}/frontend/tools/visual-in-docker.sh`,
    ...referenceMode(testArguments),
    ...testArguments,
  ];
}
