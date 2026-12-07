import type { Problem, ProblemKind } from '@shared/util';

export interface ProblemMessage {
  readonly title: string;
  /** What the user can do about it. */
  readonly action: string;
}

function message(title: string, action: string): ProblemMessage {
  return { title, action };
}

/** One entry per `code` of the contract (04-contrato.md §4), plus the lack of a response. */
function messages(): Partial<Record<string, ProblemMessage>> {
  return {
    validation: message($localize`Revisá los datos`, $localize`Corregí los campos marcados.`),
    'not-found': message(
      $localize`No encontramos lo que buscás`,
      $localize`Revisá la dirección o volvé al inicio.`,
    ),
    'login-name-taken': message(
      $localize`Ese usuario ya existe`,
      $localize`Elegí otro nombre de usuario.`,
    ),
    'password-compromised': message(
      $localize`Esa contraseña no es segura`,
      $localize`Apareció en filtraciones: elegí otra.`,
    ),
    'turnstile-failed': message(
      $localize`No pudimos verificar que sos una persona`,
      $localize`Completá la verificación de nuevo.`,
    ),
    'rate-limited': message(
      $localize`Hiciste demasiados pedidos`,
      $localize`Esperá un momento y probá de nuevo.`,
    ),
    'registration-disabled': message(
      $localize`El registro abre muy pronto`,
      $localize`Volvé en unos días.`,
    ),
    'game-server-unavailable': message(
      $localize`El servidor de juego no respondió`,
      $localize`Probá en unos minutos; no se perdió nada.`,
    ),
    unavailable: message(
      $localize`El servicio no está disponible`,
      $localize`Probá de nuevo en un momento.`,
    ),
    unexpected: message($localize`Algo salió mal`, $localize`Probá de nuevo.`),
    network: message($localize`Sin conexión`, $localize`Revisá tu conexión y reintentá.`),
  };
}

/** The message for an unknown code, according to the kind of problem. */
const CODE_OF_KIND: Record<ProblemKind, string> = {
  network: 'network',
  'not-found': 'not-found',
  validation: 'validation',
  conflict: 'unexpected',
  'rate-limited': 'rate-limited',
  unavailable: 'unavailable',
  unexpected: 'unexpected',
};

/** The texts the user reads for a problem. */
export function problemMessage(problem: Problem): ProblemMessage {
  const table = messages();
  return (
    table[problem.code] ??
    table[CODE_OF_KIND[problem.kind]] ??
    message($localize`Algo salió mal`, $localize`Probá de nuevo.`)
  );
}
