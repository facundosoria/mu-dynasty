/** Renders one of the blocks of the home page and answers what it asks, for its tests. */
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import type { Provider, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { LoggerService, problemInterceptor } from '@core';
import { render } from '@testing-library/angular';
import { vi } from 'vitest';
import { buildProblemDetail } from '../../../../testing/factories';

export async function renderBlock<T>(component: Type<T>, providers: readonly Provider[] = []) {
  const warn = vi.fn();
  const view = await render(component, {
    providers: [
      provideRouter([]),
      provideHttpClient(withInterceptors([problemInterceptor])),
      provideHttpClientTesting(),
      { provide: LoggerService, useValue: { warn } },
      ...providers,
    ],
    detectChangesOnRender: false,
  });
  const http = TestBed.inject(HttpTestingController);
  const settle = async (): Promise<void> => {
    await new Promise((resolve) => setTimeout(resolve));
    view.fixture.detectChanges();
  };
  const pending = (url: string) => http.expectOne((request) => request.url === url);
  /** Answers the one request waiting at `url`, and returns the parameters it was sent with. */
  const answer = async (url: string, body: object): Promise<Record<string, string | null>> => {
    const waiting = pending(url);
    waiting.flush(body);
    await settle();
    const { params } = waiting.request;
    return Object.fromEntries(params.keys().map((key) => [key, params.get(key)]));
  };
  const fail = async (url: string): Promise<void> => {
    pending(url).flush(buildProblemDetail(), { status: 500, statusText: 'Error' });
    await settle();
  };
  view.fixture.detectChanges();
  await settle();
  return { ...view, http, answer, fail, settle, warn };
}
