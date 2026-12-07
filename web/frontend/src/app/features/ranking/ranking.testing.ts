import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { problemInterceptor } from '@core';
import type { CharacterRankEntry, Launch, ProblemDetail } from '@data-access/models';
import { fireEvent } from '@testing-library/angular';
import { vi } from 'vitest';
import {
  buildCharacterRankEntry,
  buildLaunch,
  buildProblemDetail,
} from '../../../testing/factories';
import { RankingPage } from './ranking.page';

/** The places from `from` on, as a page of the ranking brings them. */
export function places(from: number, count: number): CharacterRankEntry[] {
  return Array.from({ length: count }, (_, index) =>
    buildCharacterRankEntry({ rank: from + index, name: `Heroe${String(from + index)}` }),
  );
}

/**
 * How long to wait for what comes with a deferred tab, whose chunk is loaded for real. The
 * second `vi.waitFor` gives by itself is not enough on a busy machine.
 */
export const DEFERRED_TAB = { timeout: 4000 };

/** Lets navigations, deferred blocks and effects run; requests stay waiting. */
export async function settle(): Promise<void> {
  for (let turn = 0; turn < 5; turn++) {
    TestBed.tick();
    await new Promise((resolve) => setTimeout(resolve));
  }
}

/** `/ranking` with its router, answering its requests by hand. */
export async function showRanking(url = '/ranking', launch: Partial<Launch> = { phase: 'live' }) {
  TestBed.configureTestingModule({
    providers: [
      provideRouter([{ path: 'ranking', component: RankingPage }]),
      provideHttpClient(withInterceptors([problemInterceptor])),
      provideHttpClientTesting(),
    ],
  });
  const http = TestBed.inject(HttpTestingController);
  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(url);
  const host = harness.routeNativeElement;
  if (!host) throw new Error('The route of the ranking rendered nothing');

  const opening = buildLaunch({ serverTime: new Date().toISOString(), ...launch });
  /** The launch is asked for by whoever first needs it: it is answered whenever it comes. */
  const open = async (): Promise<void> => {
    await settle();
    const asked = http.match('/api/launch');
    if (asked.length === 0) return;
    for (const request of asked) request.flush(opening);
    await settle();
  };
  const requested = (path: string) =>
    vi.waitFor(async () => {
      await open();
      return http.expectOne((request) => request.url === path);
    }, DEFERRED_TAB);
  const answer = async (path: string, body: object) => {
    const request = await requested(path);
    request.flush(body);
    await open();
    return Object.fromEntries(
      request.request.params.keys().map((key) => [key, request.request.params.get(key)]),
    );
  };
  const fail = async (path: string, status: number, code: ProblemDetail['code'] = 'unexpected') => {
    const request = await requested(path);
    request.flush(buildProblemDetail({ status, code }), { status, statusText: 'Error' });
    await settle();
  };
  const press = async (element: HTMLElement) => {
    fireEvent.click(element);
    await settle();
  };

  await open();
  return { http, host, answer, fail, press, location: () => TestBed.inject(Router).url };
}
