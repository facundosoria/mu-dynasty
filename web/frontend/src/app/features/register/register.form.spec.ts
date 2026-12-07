import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form } from '@angular/forms/signals';
import {
  EMPTY_REGISTER_FORM,
  FIELD_ORDER,
  LIMITS,
  type RegisterField,
  type RegisterFormModel,
  fieldMessage,
  registerSchema,
} from './register.form';

const VALID: RegisterFormModel = {
  loginName: 'korven01',
  email: 'korven@example.com',
  password: 'una-clave-larga-1',
  passwordRepeat: 'una-clave-larga-1',
  acceptedTerms: true,
};

const long = (length: number): string => 'a'.repeat(length);

function build(overrides: Partial<RegisterFormModel> = {}, sending = signal(false)) {
  const model = signal<RegisterFormModel>({ ...VALID, ...overrides });
  return TestBed.runInInjectionContext(() => form(model, registerSchema(sending)));
}

function messageOf(field: RegisterField, overrides: Partial<RegisterFormModel>): string | null {
  const state = build(overrides)[field]();
  const [error] = state.errors();
  return error ? fieldMessage(field, error, state.value()) : null;
}

describe('registration form', () => {
  it('accepts a complete form', () => {
    const fields = build();

    expect(fields().valid()).toBe(true);
    for (const field of FIELD_ORDER) expect(fields[field]().errors()).toEqual([]);
  });

  it.each<[RegisterField, Partial<RegisterFormModel>, string]>([
    ['loginName', { loginName: '' }, 'Elegí un nombre de usuario.'],
    ['loginName', { loginName: long(3) }, 'Tiene que tener entre 4 y 10 caracteres.'],
    ['loginName', { loginName: long(11) }, 'Tiene que tener entre 4 y 10 caracteres.'],
    ['loginName', { loginName: 'con espacio' }, 'Tiene que tener entre 4 y 10 caracteres.'],
    ['loginName', { loginName: 'a b_c' }, 'Usá solo letras y números, sin espacios.'],
    ['email', { email: '' }, 'Escribí tu email.'],
    ['email', { email: 'nombre@' }, 'Revisá el email: tiene que ser como nombre@ejemplo.com.'],
    ['password', { password: '' }, 'Elegí una contraseña.'],
    ['password', { password: long(3) }, 'Usá al menos 4 caracteres.'],
    ['password', { password: long(21) }, 'El juego admite hasta 20 caracteres.'],
    ['password', { password: 'contraseña' }, 'Usá letras sin tilde, números y símbolos comunes.'],
    ['passwordRepeat', { passwordRepeat: 'otra' }, 'Las contraseñas no coinciden.'],
    ['acceptedTerms', { acceptedTerms: false }, 'Tenés que aceptar los términos y las reglas.'],
  ])('rejects %s in %o', (field, overrides, message) => {
    expect(messageOf(field, overrides)).toBe(message);
  });

  it.each([
    { loginName: long(4) },
    { loginName: long(10) },
    { password: long(4), passwordRepeat: long(4) },
    { password: long(20), passwordRepeat: long(20) },
  ])('accepts the limits of the contract in %o', (overrides) => {
    expect(build(overrides)().valid()).toBe(true);
  });

  it('reads the limits from the generated schema', () => {
    expect(LIMITS.loginName).toEqual({ min: 4, max: 10 });
    expect(LIMITS.password).toEqual({ min: 4, max: 20 });
    expect(build().loginName().maxLength?.()).toBe(LIMITS.loginName.max);
  });

  it('shows the message of the server, or a general one without it', () => {
    expect(fieldMessage('email', { kind: 'server', message: 'No.' }, 'a')).toBe('No.');
    expect(fieldMessage('email', { kind: 'server' }, 'a')).toContain('nombre@ejemplo.com');
  });

  it('starts empty, and cannot be changed while it is sent', () => {
    const sending = signal(false);
    const fields = build(EMPTY_REGISTER_FORM, sending);
    expect(fields.loginName().readonly()).toBe(false);

    sending.set(true);

    for (const field of FIELD_ORDER) expect(fields[field]().readonly()).toBe(true);
  });
});
