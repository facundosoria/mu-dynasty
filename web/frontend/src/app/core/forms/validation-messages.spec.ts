import { type SchemaIssue, type ValidationCode, validationCodeOf } from './validation-code';
import { validationMessage } from './validation-messages';

const NAME = { min: 4, max: 10 };
const PASSWORD = { min: 4, max: 20 };

describe('validationMessage', () => {
  it.each<[string, ValidationCode, string]>([
    ['loginName', 'required', 'Elegí un nombre de usuario.'],
    ['loginName', 'min-length', 'Tiene que tener entre 4 y 10 caracteres.'],
    ['loginName', 'max-length', 'Tiene que tener entre 4 y 10 caracteres.'],
    ['loginName', 'pattern', 'Usá solo letras y números, sin espacios.'],
    ['email', 'required', 'Escribí tu email.'],
    ['email', 'format', 'Revisá el email: tiene que ser como nombre@ejemplo.com.'],
    ['password', 'required', 'Elegí una contraseña.'],
    ['password', 'min-length', 'Usá al menos 4 caracteres.'],
    ['password', 'max-length', 'El juego admite hasta 20 caracteres.'],
    ['password', 'pattern', 'Usá letras sin tilde, números y símbolos comunes.'],
    ['passwordRepeat', 'password-mismatch', 'Las contraseñas no coinciden.'],
    ['acceptedTerms', 'must-be-true', 'Tenés que aceptar los términos y las reglas.'],
  ])('says how to fix %s with %s', (field, code, message) => {
    const params = field === 'loginName' ? NAME : PASSWORD;

    expect(validationMessage(code, field, params)).toBe(message);
  });

  it.each<[ValidationCode, string]>([
    ['required', 'Completá este campo.'],
    ['min-length', 'Es demasiado corto: usá al menos 2 caracteres.'],
    ['max-length', 'Es demasiado largo: hasta 9 caracteres.'],
    ['pattern', 'Tiene caracteres que no se admiten.'],
    ['format', 'Revisá el formato.'],
    ['range', 'El valor está fuera de lo permitido.'],
    ['must-be-true', 'Tenés que marcar esta casilla.'],
    ['password-mismatch', 'Las contraseñas no coinciden.'],
  ])('has a general text for %s', (code, message) => {
    expect(validationMessage(code, 'other', { min: 2, max: 9 })).toBe(message);
  });

  it('does without the limits where no message names them', () => {
    expect(validationMessage('format', 'email')).toContain('nombre@ejemplo.com');
  });
});

describe('validationCodeOf', () => {
  it.each<[SchemaIssue, unknown, ValidationCode]>([
    [{ code: 'too_small', origin: 'string' }, '', 'required'],
    [{ code: 'invalid_type' }, undefined, 'required'],
    [{ code: 'invalid_type' }, null, 'required'],
    [{ code: 'too_small', origin: 'string' }, 'ab', 'min-length'],
    [{ code: 'too_big', origin: 'string' }, 'abc', 'max-length'],
    [{ code: 'too_small', origin: 'number' }, 1, 'range'],
    [{ code: 'too_big', origin: 'number' }, 1, 'range'],
    [{ code: 'invalid_value' }, false, 'must-be-true'],
    [{ code: 'invalid_format', format: 'email' }, 'a', 'format'],
    [{ code: 'invalid_format', format: 'regex' }, 'a', 'pattern'],
    [{ code: 'invalid_format', format: 'password' }, 'ñ', 'pattern'],
    [{ code: 'unrecognized_keys' }, 1, 'format'],
    [{}, 1, 'format'],
  ])('reads %o on %o as %s', (issue, value, code) => {
    expect(validationCodeOf(issue, value)).toBe(code);
  });
});
