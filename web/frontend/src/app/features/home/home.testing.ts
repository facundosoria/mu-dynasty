/** Stand-ins for the root stores the home page reads, for its component tests. */
import { type EnvironmentProviders, type Provider, signal } from '@angular/core';
import { provideRouter } from '@angular/router';
import { APP_ENV, FileDownloadService } from '@core';
import { LaunchStore } from '@data-access/launch';
import type { Community, ServerStatus, SitePhase } from '@data-access/models';
import { ServerStatusStore } from '@data-access/server';
import { SiteStore } from '@data-access/site';
import { type ViewState, toCountdownParts } from '@shared/util';
import { vi } from 'vitest';
import { buildCommunity, buildServerStatus } from '../../../testing/factories';

/** 15 January, 21:00 in Argentina. */
export const OPENS_AT = '2027-01-16T00:00:00Z';
const THREE_DAYS_MS = 3 * 86_400_000;

export interface World {
  readonly phase?: SitePhase;
  readonly opensAt?: string | null;
  readonly confirmed?: boolean;
  readonly launchState?: ViewState<unknown>['status'];
  readonly community?: Community | null;
  readonly server?: ServerStatus | null;
  readonly serverState?: ViewState<unknown>['status'];
}

export function homeWorld(world: World = {}) {
  const server = world.server === undefined ? buildServerStatus() : world.server;
  const opensAt = world.opensAt === undefined ? OPENS_AT : world.opensAt;
  const launch = {
    phase: signal<SitePhase>(world.phase ?? 'pre-launch'),
    opensAt: signal(opensAt),
    timeZone: signal(opensAt === null ? null : 'America/Argentina/Buenos_Aires'),
    confirmed: signal(world.confirmed ?? true),
    remaining: signal(toCountdownParts(THREE_DAYS_MS)),
    viewState: signal({ status: world.launchState ?? 'ready' }),
  };
  const site = {
    tagline: signal('Sin resets.'),
    community: signal(world.community === undefined ? buildCommunity() : world.community),
  };
  const status = {
    status: signal(server),
    isOnline: signal(server?.state === 'online'),
    playersOnline: signal(server?.playersOnline ?? 0),
    viewState: signal({ status: world.serverState ?? 'ready' }),
    reload: vi.fn(),
  };
  const download = vi.fn();
  const providers: (Provider | EnvironmentProviders)[] = [
    provideRouter([]),
    { provide: LaunchStore, useValue: launch },
    { provide: SiteStore, useValue: site },
    { provide: ServerStatusStore, useValue: status },
    { provide: APP_ENV, useValue: { apiMode: 'mock', siteOrigin: 'https://mu.example' } },
    { provide: FileDownloadService, useValue: { download } },
  ];
  return { launch, site, status, download, providers };
}
