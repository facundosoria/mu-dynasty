import { fileURLToPath } from 'node:url';
import { ESLint } from 'eslint';
import { describe, expect, it } from 'vitest';

const FRONTEND = fileURLToPath(new URL('..', import.meta.url));
const RULE = '@angular-eslint/template/i18n';

/** The static attributes of a template that the rule asks to translate. */
async function untranslated(template: string): Promise<string[]> {
  const eslint = new ESLint({ cwd: FRONTEND });
  const [result] = await eslint.lintText(template, {
    filePath: 'src/app/features/wiki/probe.html',
  });
  return (result?.messages ?? [])
    .filter((message) => message.ruleId === RULE)
    .map((message) => /Attribute "([^"]+)"/.exec(message.message)?.[1] ?? message.message);
}

describe('attributes the translation rule ignores', () => {
  it('are those that hold no text', async () => {
    const found = await untranslated(
      '<table density="compact" data-tone="accent" preserveAspectRatio="none">' +
        '<tr><th scope="col" decoding="async" skeleton="grid" animate.enter="a" ' +
        'ariaCurrentWhenActive="page"></th></tr></table>',
    );

    expect(found).toEqual([]);
  });

  it('never include a text somebody reads', async () => {
    const found = await untranslated(
      '<img alt="Texto" title="Texto" aria-label="Texto" /><input placeholder="Texto" />',
    );

    expect(found.sort()).toEqual(['alt', 'aria-label', 'placeholder', 'title']);
  });
});
