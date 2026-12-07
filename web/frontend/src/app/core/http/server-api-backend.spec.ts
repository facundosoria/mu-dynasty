import { HttpClient, provideHttpClient } from '@angular/common/http';
import { PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PlatformLocation } from '@angular/common';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../config/api-base-url';
import { provideServerApiBackend } from './server-api-backend';

describe('provideServerApiBackend', () => {
  const fetched: { url: string; headers: Headers }[] = [];

  beforeEach(() => {
    fetched.length = 0;
    vi.stubGlobal('fetch', (url: string, init: RequestInit) => {
      fetched.push({ url, headers: new Headers(init.headers) });
      return Promise.resolve(new Response('{}', { status: 200 }));
    });
    TestBed.configureTestingModule({
      providers: [
        { provide: PLATFORM_ID, useValue: 'server' },
        { provide: API_BASE_URL, useValue: 'http://api:8080' },
        {
          provide: PlatformLocation,
          useValue: { protocol: 'http:', hostname: 'site.example', port: '4000' },
        },
        provideHttpClient(),
        provideServerApiBackend((request, next) =>
          next(request.clone({ setHeaders: { 'x-extra': '1' } })),
        ),
      ],
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it.each([
    ['/api/launch', 'http://api:8080/api/launch'],
    ['http://site.example:4000/api/news?page=2', 'http://api:8080/api/news?page=2'],
    ['https://elsewhere.example/api/x', 'https://elsewhere.example/api/x'],
  ])('sends %s to %s, through the extra interceptors', async (url, target) => {
    await firstValueFrom(TestBed.inject(HttpClient).get(url));

    expect(fetched.map((request) => request.url)).toEqual([target]);
    expect(fetched[0]?.headers.get('x-extra')).toBe('1');
  });
});
