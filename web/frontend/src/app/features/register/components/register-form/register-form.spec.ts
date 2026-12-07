import { LiveAnnouncer } from '@angular/cdk/a11y';
import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { signal } from '@angular/core';
import { DeferBlockState } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ApiError, Clock, ScriptLoaderService, parseProblem } from '@core';
import { AccountsService } from '@data-access/accounts';
import type { ProblemDetail } from '@data-access/models';
import { fireEvent, render, screen } from '@testing-library/angular';
import { type Observable, of, Subject, throwError } from 'rxjs';
import {
  buildAccountCreated,
  buildFieldError,
  buildLoginNameTakenProblem,
  buildProblemDetail,
  buildValidationProblemDetail,
} from '../../../../../testing/factories';
import type { TurnstileOptions } from '../turnstile/turnstile-loader';
import { RegisterForm } from './register-form';

function rejection(body: ProblemDetail, retryAfter?: number): Observable<never> {
  const headers = new HttpHeaders(retryAfter ? { 'retry-after': String(retryAfter) } : {});
  const response = new HttpErrorResponse({ status: body.status, error: body, headers });
  return throwError(() => new ApiError(parseProblem(response)));
}

const offline = (): Observable<never> =>
  throwError(() => new ApiError(parseProblem(new HttpErrorResponse({ status: 0 }))));

const created = (): Observable<unknown> => of(buildAccountCreated({ loginName: 'korven01' }));

type Call = [body: Record<string, unknown>, options: { headers: Record<string, string> }];

async function show({ solves = true } = {}) {
  const create = vi.fn<(...call: Call) => Observable<unknown>>(created);
  const announce = vi.fn(() => Promise.resolve());
  const now = signal(Date.now());
  const refresh = (): number => {
    now.set(Date.now());
    return now();
  };
  const events: string[] = [];
  let challenges = 0;
  let widget: TurnstileOptions | undefined;
  const solve = (): void => widget?.callback(`token-${String(++challenges)}`);
  const reset = vi.fn(() => {
    if (solves) solve();
  });
  Object.assign(globalThis, {
    turnstile: {
      render: (_container: HTMLElement, options: TurnstileOptions) => {
        widget = options;
        if (solves) solve();
        return 'widget';
      },
      reset,
      remove: vi.fn(),
    },
  });
  const view = await render(RegisterForm, {
    inputs: { siteKey: 'key' },
    on: {
      created: (name: string) => events.push(`created ${name}`),
      closed: () => events.push('closed'),
    },
    deferBlockStates: DeferBlockState.Complete,
    providers: [
      provideRouter([]),
      { provide: AccountsService, useValue: { createAccount: create } },
      { provide: ScriptLoaderService, useValue: { load: () => Promise.resolve() } },
      { provide: LiveAnnouncer, useValue: { announce } },
      { provide: Clock, useValue: { now, refresh } },
    ],
  });
  const settle = async (): Promise<void> => {
    await view.fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));
    await view.fixture.whenStable();
  };
  await settle();

  const field = {
    loginName: () => screen.getByRole<HTMLInputElement>('textbox', { name: 'Usuario' }),
    email: () => screen.getByRole<HTMLInputElement>('textbox', { name: 'Email' }),
    password: () => screen.getByLabelText<HTMLInputElement>(/^Contraseña/),
    repeat: () => screen.getByLabelText<HTMLInputElement>(/^Repetir contraseña/),
    terms: () => screen.getByRole<HTMLInputElement>('checkbox'),
  };
  const type = async (input: HTMLInputElement, value: string): Promise<void> => {
    fireEvent.input(input, { target: { value } });
    await settle();
  };
  const leave = async (input: HTMLInputElement): Promise<void> => {
    fireEvent.blur(input);
    fireEvent.focusOut(input);
    await settle();
  };
  const fill = async (password = 'una-clave-larga-1'): Promise<void> => {
    await type(field.loginName(), 'korven01');
    await type(field.email(), 'korven@example.com');
    await type(field.password(), password);
    await type(field.repeat(), password);
    fireEvent.click(field.terms());
    await settle();
  };
  const button = (): HTMLElement => screen.getByRole('button', { name: 'Crear cuenta' });
  const send = async (): Promise<void> => {
    fireEvent.click(button());
    await settle();
  };
  const keyOf = (call: number): string | undefined =>
    create.mock.calls[call]?.[1].headers['Idempotency-Key'];
  const text = (): string => view.container.textContent.replace(/\s+/g, ' ');
  const focused = (): Element | null => view.container.ownerDocument.activeElement;

  return {
    ...view,
    create,
    announce,
    now,
    events,
    reset,
    field,
    type,
    leave,
    fill,
    button,
    send,
    keyOf,
    settle,
    text,
    focused,
  };
}

describe('RegisterForm', () => {
  afterEach(() => {
    Object.assign(globalThis, { turnstile: undefined });
  });

  it('shows no error while a field is typed for the first time, and follows once shown', async () => {
    const { field, type, leave, text } = await show();

    await type(field.loginName(), 'ab');
    expect(field.loginName().hasAttribute('aria-invalid')).toBe(false);
    await leave(field.loginName());

    expect(field.loginName().getAttribute('aria-invalid')).toBe('true');
    const error = screen.getByText('Tiene que tener entre 4 y 10 caracteres.');
    expect(field.loginName().getAttribute('aria-describedby')).toContain(error.closest('p')?.id);

    await type(field.loginName(), 'abcd');
    expect(field.loginName().hasAttribute('aria-invalid')).toBe(false);
    expect(text()).not.toContain('Tiene que tener');
  });

  it('describes its fields with the limits of the contract', async () => {
    const { field, text } = await show();

    expect(text()).toContain('De 4 a 10 letras o números.');
    expect(text()).toContain('De 4 a 20 caracteres.');
    expect(field.loginName().getAttribute('maxlength')).toBe('10');
    expect(field.loginName().getAttribute('autocomplete')).toBe('username');
    expect(field.email().getAttribute('autocomplete')).toBe('email');
    expect(field.password().getAttribute('autocomplete')).toBe('new-password');
    expect(field.repeat().getAttribute('autocomplete')).toBe('new-password');
  });

  it('measures the password only once there is one', async () => {
    const { field, type, text } = await show();
    expect(text()).not.toContain('Muy débil');

    await type(field.password(), 'korven');

    expect(text()).toContain('Débil');
    await type(field.loginName(), 'korven');
    expect(text()).toContain('Muy débil');
  });

  it('sends nothing with errors: it focuses the first one and counts them', async () => {
    const { send, create, announce, field, focused } = await show();

    await send();

    expect(create).not.toHaveBeenCalled();
    expect(announce).toHaveBeenCalledWith('Hay 4 campos para corregir');
    expect(focused()).toBe(field.loginName());
    expect(screen.getByText('Escribí tu email.')).toBeTruthy();
    expect(screen.getByText('Tenés que aceptar los términos y las reglas.')).toBeTruthy();
  });

  it('counts a single field in singular', async () => {
    const { fill, send, announce, field, type, focused } = await show();
    await fill();
    await type(field.repeat(), 'otra');

    await send();

    expect(announce).toHaveBeenCalledWith('Hay 1 campo para corregir');
    expect(focused()).toBe(field.repeat());
  });

  it('creates the account and keeps nothing of what was typed', async () => {
    const { fill, send, create, events, field, keyOf } = await show();
    await fill();

    await send();

    expect(create.mock.calls[0]?.[0]).toStrictEqual({
      loginName: 'korven01',
      email: 'korven@example.com',
      password: 'una-clave-larga-1',
      acceptedTerms: true,
      turnstileToken: 'token-1',
    });
    expect(keyOf(0)).toMatch(/^[\da-f-]{36}$/);
    expect(events).toEqual(['created korven01']);
    expect(field.password().value).toBe('');
  });

  it('sends one request for a double click, with the fields read only meanwhile', async () => {
    const { fill, create, button, field, settle } = await show();
    const answer = new Subject<unknown>();
    create.mockReturnValue(answer);
    await fill();

    fireEvent.click(button());
    fireEvent.click(button());
    await settle();

    expect(create).toHaveBeenCalledTimes(1);
    expect(button().getAttribute('aria-busy')).toBe('true');
    expect(field.loginName().readOnly).toBe(true);
    expect(field.password().readOnly).toBe(true);

    answer.next(buildAccountCreated());
    answer.complete();
    await settle();
  });

  it('waits for the verification before sending', async () => {
    const { fill, send, create, button, text } = await show({ solves: false });
    await fill();

    await send();

    expect(create).not.toHaveBeenCalled();
    expect(text()).toContain('Esperando la verificación…');
    expect(button().getAttribute('aria-describedby')).toBeTruthy();
  });

  it('shows a taken name with suggestions that fill the field', async () => {
    const { fill, send, create, field, events, reset, text, settle, focused } = await show();
    create.mockReturnValueOnce(rejection(buildLoginNameTakenProblem()));
    await fill();

    await send();

    expect(text()).toContain('Ese usuario ya existe. Probá con uno de estos:');
    expect(focused()).toBe(field.loginName());
    expect(reset).toHaveBeenCalled();

    fireEvent.click(screen.getByRole('button', { name: 'aldara77' }));
    await settle();
    expect(field.loginName().value).toBe('aldara77');
    expect(focused()).toBe(field.loginName());
    expect(screen.queryByRole('button', { name: 'aldara02' })).toBeNull();

    await send();
    expect(create.mock.calls[1]?.[0]).toMatchObject({
      loginName: 'aldara77',
      turnstileToken: 'token-2',
    });
    expect(events).toEqual(['created korven01']);
  });

  it('keeps every value after a leaked password, and focuses it', async () => {
    const { fill, send, create, field, announce, focused } = await show();
    create.mockReturnValue(
      rejection(buildProblemDetail({ code: 'password-compromised', status: 422 })),
    );
    await fill('password1');

    await send();

    expect(focused()).toBe(field.password());
    expect(field.password().getAttribute('aria-invalid')).toBe('true');
    expect(field.loginName().value).toBe('korven01');
    expect(field.email().value).toBe('korven@example.com');
    expect(field.password().value).toBe('password1');
    expect(field.repeat().value).toBe('password1');
    expect(field.terms().checked).toBe(true);

    // Unchanged, it is not sent again.
    await send();
    expect(create).toHaveBeenCalledTimes(1);
    expect(announce).toHaveBeenCalledWith('Hay 1 campo para corregir');
  });

  it('puts the errors of the server by their fields, and the rest in the notice', async () => {
    const { fill, send, create, field, focused } = await show();
    create.mockReturnValue(
      rejection(
        buildValidationProblemDetail({
          errors: [
            buildFieldError({ field: 'email', message: 'Ese email no sirve.' }),
            buildFieldError({ field: 'other', message: 'Algo más.' }),
          ],
        }),
      ),
    );
    await fill();

    await send();

    expect(screen.getByText('Ese email no sirve.')).toBeTruthy();
    expect(screen.getByText('Algo más.')).toBeTruthy();
    expect(focused()).toBe(field.email());
  });

  it('moves the focus to a general notice, and keeps the values', async () => {
    const { fill, send, create, field, button, text, focused } = await show();
    create.mockReturnValue(
      rejection(buildProblemDetail({ code: 'game-server-unavailable', status: 503 })),
    );
    await fill();

    await send();

    expect(text()).toContain('nada de lo que escribiste se perdió');
    expect(text()).toContain('Código de soporte: 4bf92f3577b34da6a3ce929d0e0e4736');
    expect(focused()?.tagName).toBe('MU-ALERT');
    expect(field.password().value).toBe('una-clave-larga-1');
    expect(button().getAttribute('aria-disabled')).toBeNull();
  });

  it('repeats the key only for a request that got no answer and was not changed', async () => {
    const { fill, send, create, field, type, keyOf, text } = await show();
    create.mockImplementation(offline);
    await fill();

    await send();
    expect(text()).not.toContain('Código de soporte');
    await send();
    await type(field.email(), 'otro@example.com');
    await send();

    expect(keyOf(1)).toBe(keyOf(0));
    expect(keyOf(2)).not.toBe(keyOf(0));
  });

  it('says when Turnstile did not pass', async () => {
    const { fill, send, create, text, reset } = await show();
    create.mockReturnValue(
      rejection(buildProblemDetail({ code: 'turnstile-failed', status: 422 })),
    );
    await fill();

    await send();

    expect(text()).toContain('No pudimos verificar que no sos un robot. Probá de nuevo.');
    expect(reset).toHaveBeenCalled();
  });

  it('counts down a limit, with the button off until it ends', async () => {
    const { fill, send, create, button, now, text, settle } = await show();
    create.mockReturnValue(
      rejection(buildProblemDetail({ code: 'rate-limited', status: 429 }), 30),
    );
    await fill();

    await send();
    expect(text()).toContain('Podés volver a probar en 30 segundos.');
    expect(button().getAttribute('aria-disabled')).toBe('true');
    await send();
    expect(create).toHaveBeenCalledTimes(1);

    now.set(Date.now() + 20_000);
    await settle();
    expect(text()).toMatch(/probar en (9|10) segundos/);

    now.set(Date.now() + 31_000);
    await settle();
    expect(text()).not.toContain('Demasiados intentos');
    expect(button().getAttribute('aria-disabled')).toBeNull();
  });

  it('tells that registration was turned off', async () => {
    const { fill, send, create, events } = await show();
    create.mockReturnValue(
      rejection(buildProblemDetail({ code: 'registration-disabled', status: 503 })),
    );
    await fill();

    await send();

    expect(events).toEqual(['closed']);
  });
});
