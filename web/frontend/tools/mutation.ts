/**
 * `npm run mutation [package…]`: the mutation run of each package, one after another. It fails
 * if any of them stays under the threshold, after having run them all.
 */
import { spawnSync } from 'node:child_process';

const ALL = ['util', 'core', 'domain'];
const asked = process.argv.slice(2);

const failed = (asked.length > 0 ? asked : ALL).filter((name) => {
  const run = spawnSync('npx stryker run', {
    stdio: 'inherit',
    shell: true,
    env: { ...process.env, MU_MUTATION_PACKAGE: name },
  });
  return run.status !== 0;
});

if (failed.length > 0) {
  console.error(`Mutation run failed for: ${failed.join(', ')}`);
  process.exitCode = 1;
}
