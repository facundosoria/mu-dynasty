import { PLATFORM_ID, TransferState, makeStateKey } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from './api-base-url';
import { APP_ENV } from './app-env';

const ON_SERVER = { provide: PLATFORM_ID, useValue: 'server' };

describe('configuration', () => {
  afterEach(() => {
    vi.unstubAllEnvs();
  });

  it('calls the API on the same origin from the browser', () => {
    expect(TestBed.inject(API_BASE_URL)).toBe('');
  });

  it('calls the internal address of the API from the server', () => {
    vi.stubEnv('MU_API_ORIGIN', 'http://api:8080');
    TestBed.configureTestingModule({ providers: [ON_SERVER] });

    expect(TestBed.inject(API_BASE_URL)).toBe('http://api:8080');
  });

  it('falls back to the mock server', () => {
    TestBed.configureTestingModule({ providers: [ON_SERVER] });

    expect(TestBed.inject(API_BASE_URL)).toBe('http://127.0.0.1:4010');
  });

  it('hands the origin of the site from the server to the browser', () => {
    vi.stubEnv('MU_SITE_ORIGIN', 'https://mu.example');
    TestBed.configureTestingModule({ providers: [ON_SERVER] });

    expect(TestBed.inject(APP_ENV).siteOrigin).toBe('https://mu.example');
    expect(TestBed.inject(TransferState).get(makeStateKey<string>('mu-site-origin'), '')).toBe(
      'https://mu.example',
    );
  });

  it('talks to the mock server in this build', () => {
    expect(TestBed.inject(APP_ENV)).toEqual({
      apiMode: 'mock',
      siteOrigin: 'http://localhost:4000',
    });
  });
});
