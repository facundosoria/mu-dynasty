import type {
  ClassLine,
  Fact,
  PlayerCommand,
  Rate,
  ServerFacts,
  ServerInfo,
  ServerStatus,
} from '../../app/data-access/models';
import { factory } from './factory';

export const buildServerStatus = factory<ServerStatus>(() => ({
  state: 'online',
  playersOnline: 184,
  capacity: 1000,
  updatedAt: '2027-01-20T02:14:05Z',
}));

export const buildFact = factory<Fact>(() => ({
  key: 'version',
  label: 'Versión',
  value: 'Season 6 Ep. 3',
}));

export const buildServerFacts = factory<ServerFacts>(() => ({
  facts: [
    buildFact(),
    buildFact({ key: 'experience', label: 'Experiencia', value: '500%' }),
    buildFact({ key: 'master-experience', label: 'Exp. master', value: '20%' }),
    buildFact({ key: 'drop', label: 'Drop', value: '70%' }),
    buildFact({ key: 'max-level', label: 'Nivel máximo', value: '400' }),
  ],
}));

export const buildRate = factory<Rate>(() => ({
  key: 'experience',
  label: 'Experiencia',
  value: '500%',
  note: null,
}));

export const buildClassLine = factory<ClassLine>(() => ({
  family: 'dk',
  name: 'Dark Knight',
  evolutions: ['Blade Knight', 'Blade Master'],
}));

export const buildPlayerCommand = factory<PlayerCommand>(() => ({
  command: '/post',
  usage: '/post <mensaje>',
  description: 'Manda un mensaje a todo el servidor.',
  cost: null,
}));

export const buildServerInfo = factory<ServerInfo>(() => ({
  version: { season: 6, episode: 3, label: 'Season 6 Ep. 3' },
  rates: [buildRate()],
  classes: [buildClassLine()],
  maps: ['Lorencia', 'Noria', 'Devias'],
  commands: [buildPlayerCommand()],
}));
