import type {
  FieldError,
  LoginNameTakenProblem,
  ProblemDetail,
  ValidationProblemDetail,
} from '../../app/data-access/models';
import { factory } from './factory';

export const buildProblemDetail = factory<ProblemDetail>(() => ({
  type: 'https://mudynasty.example/problems/unexpected',
  title: 'Algo salió mal',
  status: 500,
  code: 'unexpected',
  detail: null,
  instance: '/api/news',
  traceId: '4bf92f3577b34da6a3ce929d0e0e4736',
}));

export const buildFieldError = factory<FieldError>(() => ({
  field: 'loginName',
  code: 'pattern',
  message: 'Usá solo letras y números.',
}));

export const buildValidationProblemDetail = factory<ValidationProblemDetail>(() => ({
  ...buildProblemDetail({
    type: 'https://mudynasty.example/problems/validation',
    title: 'Hay datos para corregir',
    status: 400,
    code: 'validation',
  }),
  errors: [buildFieldError()],
}));

export const buildLoginNameTakenProblem = factory<LoginNameTakenProblem>(() => ({
  ...buildProblemDetail({
    type: 'https://mudynasty.example/problems/login-name-taken',
    title: 'Ese usuario ya existe',
    status: 409,
    code: 'login-name-taken',
  }),
  suggestions: ['aldara02', 'aldara77', 'aldaraxx'],
}));
