import { CSP_NONCE, DOCUMENT, PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ScriptLoaderService } from './script-loader.service';

const URL_OK = 'https://challenges.cloudflare.com/turnstile/v0/api.js';

describe('ScriptLoaderService', () => {
  const scripts = (): HTMLScriptElement[] =>
    Array.from(TestBed.inject(DOCUMENT).head.querySelectorAll<HTMLScriptElement>('script[src]'));
  let restoreAppend: () => void;

  beforeEach(() => {
    // jsdom would try to download the script.
    const append = vi.spyOn(HTMLHeadElement.prototype, 'append').mockImplementation(function (
      this: HTMLHeadElement,
      ...nodes
    ) {
      for (const node of nodes) {
        if (typeof node !== 'string') this.appendChild(node);
      }
    });
    restoreAppend = () => {
      append.mockRestore();
    };
  });

  afterEach(() => {
    for (const script of scripts()) script.remove();
    restoreAppend();
    delete (globalThis as { trustedTypes?: unknown }).trustedTypes;
  });

  it.each([
    'https://evil.example/x.js',
    'http://challenges.cloudflare.com/x.js',
    'https://challenges.cloudflare.com.evil.example/x.js',
    '/relative.js',
    'javascript:alert(1)',
  ])('refuses %s', async (url) => {
    await expect(TestBed.inject(ScriptLoaderService).load(url)).rejects.toThrow('not allowed');
    expect(scripts()).toHaveLength(0);
  });

  it('adds each address once, with the nonce of the page', async () => {
    TestBed.configureTestingModule({ providers: [{ provide: CSP_NONCE, useValue: 'abc' }] });
    const loader = TestBed.inject(ScriptLoaderService);

    const first = loader.load(URL_OK);
    const second = loader.load(URL_OK);
    scripts()[0]?.dispatchEvent(new Event('load'));
    await Promise.all([first, second]);

    expect(scripts()).toHaveLength(1);
    expect(scripts()[0]?.nonce).toBe('abc');
    expect(scripts()[0]?.src).toBe(URL_OK);
  });

  it('can try again after a failed load', async () => {
    const loader = TestBed.inject(ScriptLoaderService);

    const failed = loader.load(URL_OK);
    scripts()[0]?.dispatchEvent(new Event('error'));
    await expect(failed).rejects.toThrow('failed to load');
    expect(scripts()).toHaveLength(0);

    void loader.load(URL_OK);
    expect(scripts()).toHaveLength(1);
  });

  it('passes the address through its Trusted Types policy, created once', () => {
    let rules: { createScriptURL: (url: string) => string } | undefined;
    const createPolicy = vi.fn((name: string, given: NonNullable<typeof rules>) => {
      // Angular creates its own policies through the same factory.
      if (name === 'mu-script-url') rules = given;
      return given;
    });
    Object.assign(globalThis, { trustedTypes: { createPolicy } });
    const loader = TestBed.inject(ScriptLoaderService);

    void loader.load(URL_OK);
    void loader.load(`${URL_OK}?second`);

    const own = createPolicy.mock.calls.filter(([name]) => name === 'mu-script-url');
    expect(own).toHaveLength(1);
    expect(() => rules?.createScriptURL('https://evil.example/x.js')).toThrow('not allowed');
  });

  it('loads nothing on the server', async () => {
    TestBed.configureTestingModule({ providers: [{ provide: PLATFORM_ID, useValue: 'server' }] });

    await TestBed.inject(ScriptLoaderService).load(URL_OK);

    expect(scripts()).toHaveLength(0);
  });
});
