import { readFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { describe, expect, it } from 'vitest';
import {
  assertSameVersion,
  dockerArguments,
  NPM_CACHE_VOLUME,
  visualImage,
  worktreeId,
  writableFolders,
} from './visual-docker';

const frontend = resolve(import.meta.dirname, '..');
const repository = resolve(frontend, '../..');
const read = (path: string) => readFileSync(join(repository, path), 'utf8');

const lock = (version: string) =>
  JSON.stringify({ packages: { 'node_modules/@playwright/test': { version } } });

describe('the visual suite in docker', () => {
  it('takes the image from the visual job', () => {
    const workflow =
      'jobs:\n  visual:\n    container:\n      image: example/playwright:v1.0.0-os\n';

    expect(visualImage(workflow)).toBe('example/playwright:v1.0.0-os');
    expect(() => visualImage('jobs: {}')).toThrow(/does not name a container image/);
  });

  it('refuses an image of another version of the runner', () => {
    expect(() => {
      assertSameVersion('p/playwright:v1.2.3-noble', lock('1.2.3'));
    }).not.toThrow();
    expect(() => {
      assertSameVersion('p/playwright:v1.2.3-noble', lock('1.2.4'));
    }).toThrow(/does not match/);
    expect(() => {
      assertSameVersion('p/playwright', lock('1.2.3'));
    }).toThrow(/does not match/);
    expect(() => {
      assertSameVersion('p/playwright:v1.2.3-noble', '{"packages":{}}');
    }).toThrow(/does not list/);
  });

  it('keeps the image of the CI in step with the lockfile', () => {
    expect(() => {
      assertSameVersion(
        visualImage(read('.github/workflows/web-ci.yml')),
        read('web/frontend/package-lock.json'),
      );
    }).not.toThrow();
  });

  it('names each worktree apart', () => {
    const first = worktreeId(join('work', 'one', 'Web P1'));

    expect(first).toMatch(/^web-p1-[0-9a-f]{8}$/);
    expect(worktreeId(join('work', 'two', 'Web P1'))).not.toBe(first);
  });

  it('writes only the references and the reports, and publishes no port', () => {
    const args = dockerArguments({
      repository,
      image: 'image:tag',
      testArguments: ['--update-snapshots', '--grep', '@w2a'],
    });
    const writableBinds = args.filter((a) => a.startsWith('type=bind') && !a.endsWith('readonly'));
    const folders = writableFolders(repository);

    expect(writableBinds).toHaveLength(2);
    expect(writableBinds[0]).toContain(`source=${folders.references},`);
    expect(writableBinds[1]).toContain(`source=${folders.reports},`);
    expect(args.some((a) => a.includes(`modules-${worktreeId(repository)},`))).toBe(true);
    expect(args.some((a) => a.includes(`source=${NPM_CACHE_VOLUME},`))).toBe(true);
    expect(args).not.toContain('-p');
    expect(args.slice(args.indexOf('image:tag'))).toEqual([
      'image:tag',
      'bash',
      '/src/web/frontend/tools/visual-in-docker.sh',
      '--update-snapshots',
      '--grep',
      '@w2a',
    ]);
  });

  it('writes no reference unless the run asks for it', () => {
    const passed = (...testArguments: string[]) => {
      const args = dockerArguments({ repository, image: 'image:tag', testArguments });
      return args.slice(args.indexOf('image:tag') + 3);
    };

    expect(passed()).toEqual(['--update-snapshots=none']);
    expect(passed('--grep', '@w2a')).toEqual(['--update-snapshots=none', '--grep', '@w2a']);
    for (const asked of ['--update-snapshots', '--update-snapshots=all', '-u']) {
      expect(passed(asked)).toEqual([asked]);
    }
  });
});
