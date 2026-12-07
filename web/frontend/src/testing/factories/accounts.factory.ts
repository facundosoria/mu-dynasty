import type { AccountCreated, CreateAccountRequest } from '../../app/data-access/models';
import { factory } from './factory';

export const buildCreateAccountRequest = factory<CreateAccountRequest>(() => ({
  loginName: 'aldara01',
  email: 'aldara@example.com',
  password: 'una-clave-larga-1',
  acceptedTerms: true,
  turnstileToken: 'XXXX.DUMMY.TOKEN.XXXX',
}));

export const buildAccountCreated = factory<AccountCreated>(() => ({
  loginName: 'aldara01',
  createdAt: '2026-12-02T18:30:00Z',
}));
