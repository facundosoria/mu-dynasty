// What `index.html` does before the application exists: the outlines of the logo and the
// script that hides a closed notice before the first paint.
import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import { runInNewContext } from 'node:vm';
import { describe, expect, it } from 'vitest';

const source = (path: string): string =>
  readFileSync(join(import.meta.dirname, '../src', path), 'utf8');
const index = source('index.html');

const matches = (text: string, pattern: RegExp): string[] =>
  Array.from(text.matchAll(pattern), (match) => match[1] ?? '');

describe('the outlines of the logo', () => {
  const used = matches(source('app/shared/ui/logo/logo.html'), /<use href="#([\w-]+)"/g);

  it('wait in a drawing that takes no room, whatever the styles say of its display', () => {
    expect(index).toMatch(/<svg [^>]*width="0" height="0" aria-hidden="true">\s*<defs>/);
  });

  it('are all in the page, each once', () => {
    const drawn = matches(index, /<path id="(mu-art-[\w-]+)"/g);

    expect(used.length).toBeGreaterThan(0);
    expect(drawn.sort()).toEqual([...used].sort());
    expect(new Set(drawn).size).toBe(drawn.length);
  });
});

describe('the script of the closed notice', () => {
  const script = /<script nonce="MU_NONCE_PLACEHOLDER_0+">([\s\S]*?)<\/script>/.exec(index)?.[1];

  interface Style {
    nonce: string;
    textContent: string;
  }

  /** The styles the script adds to a page whose storage holds `stored`. */
  function run(stored: () => string | null): Style[] {
    if (script === undefined) throw new Error('index.html has no script with the nonce');
    const added: Style[] = [];
    runInNewContext(script, {
      localStorage: { getItem: (key: string) => (key === 'mu:preferences' ? stored() : null) },
      CSS: { escape: (text: string) => text.replaceAll('"', '\\"') },
      document: {
        createElement: (): Style => ({ nonce: '', textContent: '' }),
        currentScript: { nonce: 'of-this-response' },
        head: { append: (style: Style) => added.push(style) },
      },
    });
    return added;
  }

  it('hides the notice that was closed, with the nonce of the response', () => {
    const [style, ...others] = run(() => '{"dismissedAnnouncementId":"launch-2027-01"}');

    expect(others).toEqual([]);
    expect(style?.nonce).toBe('of-this-response');
    expect(style?.textContent).toBe(
      'mu-announcement-bar [data-notice="launch-2027-01"] { display: none; }',
    );
  });

  it('cannot be led out of its selector by what was stored', () => {
    const [style] = run(() => JSON.stringify({ dismissedAnnouncementId: 'a"] body, [b="' }));

    expect(style?.textContent).toContain('a\\"] body, [b=\\"');
  });

  it.each([
    ['nothing was stored', () => null],
    ['no notice was closed', () => '{"reducedMotion":true}'],
    ['what was stored is damaged', () => '{'],
    [
      'the browser blocks the storage',
      () => {
        throw new Error('SecurityError');
      },
    ],
  ])('adds nothing, and fails nothing, when %s', (_case, stored) => {
    expect(run(stored)).toEqual([]);
  });

  it('reads the key and the field that the preferences are saved with', () => {
    expect(source('app/core/platform/storage.service.ts')).toContain("const PREFIX = 'mu:';");
    expect(source('app/core/preferences/preferences.store.ts')).toContain(
      "const KEY = 'preferences';",
    );
    expect(source('app/core/preferences/preferences.store.ts')).toContain(
      'dismissedAnnouncementId',
    );
  });
});
