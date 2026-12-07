import type { ClientManifest, Downloads } from '../../src/app/data-access/models';
import {
  buildClientManifest,
  buildDownloadFile,
  buildDownloads,
} from '../../src/testing/factories';
import type { ScenarioName } from '../scenario';

/** Example sums: no file stands behind them. Fixed, so that what is copied can be compared. */
export const CLIENT_SUM = '2155543194a07922605d5396881518ffe9bc6a2dfdc434e250ea1363324f297f';
const PATCH_SUM = '8244d67b9498b811b48787398aadf441c774062150a3add3fd3f176c48c73fec';
const LAUNCHER_SUM = 'e7d5e3a5ad520c8b2847177aa2d84c1a83424659563f494e66e843514929f235';

const PATCH = buildDownloadFile({
  kind: 'patch',
  name: 'Parche',
  version: '1.0.1',
  releasedAt: '2027-01-18T00:00:00Z',
  sizeBytes: 52_428_800,
  url: 'https://mega.nz/file/ejemplo-parche',
  sha256: PATCH_SUM,
});

const LAUNCHER = buildDownloadFile({
  kind: 'launcher',
  name: 'Launcher',
  releasedAt: '2027-01-18T00:00:00Z',
  sizeBytes: 8_421_376,
  url: 'https://mega.nz/file/ejemplo-launcher',
  sha256: LAUNCHER_SUM,
});

/** Only the `launcher` scenario has a launcher and a patch newer than the full client. */
export function downloadsFor(scenario: ScenarioName): Downloads {
  const withLauncher = scenario === 'launcher';
  return buildDownloads({
    client: buildDownloadFile({ sha256: CLIENT_SUM }),
    patch: withLauncher ? PATCH : null,
    launcher: withLauncher ? LAUNCHER : null,
  });
}

export function clientManifest(): ClientManifest {
  return buildClientManifest();
}
