import { PLATFORM_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LoggerService, ScriptLoaderService } from '@core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Turnstile } from './turnstile';
import { TURNSTILE_SCRIPT, type TurnstileApi, type TurnstileOptions } from './turnstile-loader';

function fakeApi() {
  const rendered: TurnstileOptions[] = [];
  const api = {
    render: vi.fn((_container: HTMLElement, options: TurnstileOptions): string | undefined => {
      rendered.push(options);
      return 'widget-1';
    }),
    reset: vi.fn(),
    remove: vi.fn(),
  } satisfies TurnstileApi;
  return { api, rendered };
}

function install(api: TurnstileApi | undefined): void {
  Object.assign(globalThis, { turnstile: api });
}

async function show(load: () => Promise<void> = () => Promise.resolve()) {
  const tokens: (string | null)[] = [];
  const loader = { load: vi.fn(load) };
  const logger = { warn: vi.fn() };
  const view = await render(Turnstile, {
    inputs: { siteKey: 'site-key' },
    on: { token: (token: string | null) => tokens.push(token) },
    providers: [
      { provide: ScriptLoaderService, useValue: loader },
      { provide: LoggerService, useValue: logger },
    ],
  });
  await view.fixture.whenStable();
  return { ...view, loader, logger, tokens };
}

describe('Turnstile', () => {
  afterEach(() => {
    install(undefined);
  });

  it('loads the script and renders the widget for the registration', async () => {
    const { api, rendered } = fakeApi();
    install(api);

    const { loader, tokens } = await show();
    rendered[0]?.callback('abc');
    rendered[0]?.['expired-callback']();
    const handled = rendered[0]?.['error-callback']();

    expect(loader.load).toHaveBeenCalledWith(TURNSTILE_SCRIPT);
    expect(rendered[0]).toMatchObject({
      sitekey: 'site-key',
      theme: 'dark',
      language: 'es',
      action: 'register',
    });
    expect(handled).toBe(true);
    expect(tokens).toEqual(['abc', null, null]);
  });

  it('starts the challenge over, and removes it with the component', async () => {
    const { api, rendered } = fakeApi();
    install(api);
    const { fixture, tokens } = await show();

    fixture.componentInstance.reset();
    fixture.destroy();
    rendered[0]?.callback('late');

    expect(api.reset).toHaveBeenCalledWith('widget-1');
    expect(api.remove).toHaveBeenCalledWith('widget-1');
    expect(tokens).toEqual([null]);
  });

  it('has nothing to reset or remove when the widget gives no id', async () => {
    const { api } = fakeApi();
    api.render.mockReturnValue(undefined);
    install(api);
    const { fixture } = await show();

    fixture.componentInstance.reset();
    fixture.destroy();

    expect(api.reset).not.toHaveBeenCalled();
    expect(api.remove).not.toHaveBeenCalled();
  });

  it('says when it could not start, and tries again', async () => {
    const { api } = fakeApi();
    let fails = true;
    const { loader, logger, fixture } = await show(() =>
      fails ? Promise.reject(new Error('blocked')) : Promise.resolve(),
    );
    expect(screen.getByRole('alert').textContent).toContain('No pudimos cargar');
    expect(logger.warn).toHaveBeenCalled();

    fails = false;
    install(api);
    fireEvent.click(screen.getByRole('button', { name: 'Reintentar' }));
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();

    expect(loader.load).toHaveBeenCalledTimes(2);
    expect(screen.queryByRole('alert')).toBeNull();
    expect(api.render).toHaveBeenCalled();
  });

  it('fails when the script does not leave its API', async () => {
    await show();

    expect(screen.getByRole('alert')).toBeTruthy();
  });

  it('renders nothing once it is gone', async () => {
    const { api } = fakeApi();
    install(api);
    let arrive: () => void = () => undefined;
    const { fixture } = await render(Turnstile, {
      inputs: { siteKey: 'site-key' },
      providers: [
        {
          provide: ScriptLoaderService,
          useValue: { load: () => new Promise<void>((resolve) => (arrive = resolve)) },
        },
      ],
    });

    fixture.destroy();
    arrive();
    await Promise.resolve();

    expect(api.render).not.toHaveBeenCalled();
  });

  it('does nothing on the server', async () => {
    const loader = { load: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        { provide: PLATFORM_ID, useValue: 'server' },
        { provide: ScriptLoaderService, useValue: loader },
      ],
    });
    const fixture = TestBed.createComponent(Turnstile);
    fixture.componentRef.setInput('siteKey', 'site-key');
    await fixture.whenStable();

    expect(loader.load).not.toHaveBeenCalled();
  });
});
