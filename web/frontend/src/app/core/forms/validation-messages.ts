import type { ValidationCode } from './validation-code';

/** The limits a message names. They come from the generated schema, never from the caller's head. */
export interface ValidationParams {
  readonly min?: number;
  readonly max?: number;
}

type Messages = Partial<Record<ValidationCode, string>>;

function fieldMessages({ min, max }: ValidationParams): Partial<Record<string, Messages>> {
  const lengthOfName = $localize`Tiene que tener entre ${String(min)}:min: y ${String(max)}:max: caracteres.`;
  return {
    loginName: {
      required: $localize`Elegí un nombre de usuario.`,
      'min-length': lengthOfName,
      'max-length': lengthOfName,
      pattern: $localize`Usá solo letras y números, sin espacios.`,
    },
    email: {
      required: $localize`Escribí tu email.`,
      format: $localize`Revisá el email: tiene que ser como nombre@ejemplo.com.`,
    },
    password: {
      required: $localize`Elegí una contraseña.`,
      'min-length': $localize`Usá al menos ${String(min)}:min: caracteres.`,
      'max-length': $localize`El juego admite hasta ${String(max)}:max: caracteres.`,
      pattern: $localize`Usá letras sin tilde, números y símbolos comunes.`,
    },
    passwordRepeat: { 'password-mismatch': $localize`Las contraseñas no coinciden.` },
    acceptedTerms: { 'must-be-true': $localize`Tenés que aceptar los términos y las reglas.` },
  };
}

/** For a field or a rule without a text of its own. */
function genericMessages({ min, max }: ValidationParams): Record<ValidationCode, string> {
  return {
    required: $localize`Completá este campo.`,
    'min-length': $localize`Es demasiado corto: usá al menos ${String(min)}:min: caracteres.`,
    'max-length': $localize`Es demasiado largo: hasta ${String(max)}:max: caracteres.`,
    pattern: $localize`Tiene caracteres que no se admiten.`,
    format: $localize`Revisá el formato.`,
    range: $localize`El valor está fuera de lo permitido.`,
    'must-be-true': $localize`Tenés que marcar esta casilla.`,
    'password-mismatch': $localize`Las contraseñas no coinciden.`,
  };
}

/** The message in Spanish that says how to fix it. `field` makes the text more precise. */
export function validationMessage(
  code: ValidationCode,
  field: string,
  params: ValidationParams = {},
): string {
  return fieldMessages(params)[field]?.[code] ?? genericMessages(params)[code];
}
