import { fileURLToPath } from 'node:url';
import { ESLint } from 'eslint';
import { describe, expect, it } from 'vitest';

const FRONTEND = fileURLToPath(new URL('..', import.meta.url));

/** The rules about imports that a file at `path` breaks with these lines. */
async function broken(path: string, code: string): Promise<string[]> {
  const eslint = new ESLint({ cwd: FRONTEND });
  const [result] = await eslint.lintText(code, { filePath: path });
  return (result?.messages ?? [])
    .map((message) => message.ruleId ?? message.message)
    .filter((rule) => rule === 'no-restricted-imports' || rule === 'boundaries/dependencies');
}

describe('imports of the initial bundle', () => {
  // Real files: the typed rules need them to be part of the project.
  const files = [
    'src/app/app.config.ts',
    'src/app/layout/header/header.ts',
    'src/app/widgets/launch/launch-date.ts',
  ];

  it.each(files)('refuse the barrel of shared/ui in %s', async (file) => {
    const rules = await broken(file, "export { Button } from '@shared/ui';\n");
    const imported = await broken(
      file,
      "import { Button } from '@shared/ui';\nexport { Button };\n",
    );

    expect([...rules, ...imported]).toContain('no-restricted-imports');
  });

  it.each(files)('allow a component of shared/ui by its own path in %s', async (file) => {
    const code = "import { Button } from '@shared/ui/button';\nexport { Button };\n";

    expect(await broken(file, code)).toEqual([]);
  });

  it('keep the home page, where visitors land, off the barrel', async () => {
    const page = 'src/app/features/home/home.page.ts';

    expect(await broken(page, "import { Card } from '@shared/ui';\nexport { Card };\n")).toContain(
      'no-restricted-imports',
    );
    expect(
      await broken(page, "import { Card } from '@shared/ui/card';\nexport { Card };\n"),
    ).toEqual([]);
  });

  it('keep the announcer of the CDK out of what comes down with the home page', async () => {
    const code = "import { LiveAnnouncer } from '@angular/cdk/a11y';\nexport { LiveAnnouncer };\n";

    expect(await broken('src/app/features/home/home.page.ts', code)).toContain(
      'no-restricted-imports',
    );
    expect(await broken('src/app/features/register/register.routes.ts', code)).toEqual([]);
  });

  it('leave the other lazy screens on the barrel, and only on it', async () => {
    const page = 'src/app/features/wiki/ancient/ancient-view.ts';

    expect(await broken(page, "import { Card } from '@shared/ui';\nexport { Card };\n")).toEqual(
      [],
    );
    expect(
      await broken(page, "import { Card } from '@shared/ui/card';\nexport { Card };\n"),
    ).toContain('boundaries/dependencies');
  });
});
