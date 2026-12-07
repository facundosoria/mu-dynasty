import type {
  ClientManifest,
  DownloadFile,
  Downloads,
  ManifestFile,
  SystemSpec,
} from '../../app/data-access/models';
import { factory } from './factory';
import { seededFaker } from './random';

const sha256 = (): string =>
  seededFaker().string.hexadecimal({ length: 64, casing: 'lower', prefix: '' });

export const buildDownloadFile = factory<DownloadFile>(() => ({
  kind: 'full-client',
  name: 'Cliente completo',
  version: '1.0.0',
  releasedAt: '2027-01-10T00:00:00Z',
  sizeBytes: 1_932_735_283,
  url: 'https://mega.nz/file/ejemplo',
  host: 'MEGA',
  sha256: sha256(),
}));

export const buildSystemSpec = factory<SystemSpec>(() => ({
  os: 'Windows 10 de 64 bits',
  cpu: 'Dual core de 2 GHz',
  ram: '4 GB',
  gpu: 'Compatible con OpenGL 3.3',
  storage: '4 GB',
}));

export const buildDownloads = factory<Downloads>(() => ({
  client: buildDownloadFile(),
  patch: null,
  launcher: null,
  requirements: {
    minimum: buildSystemSpec(),
    recommended: buildSystemSpec({
      os: 'Windows 11',
      cpu: 'Quad core de 3 GHz',
      ram: '8 GB',
      gpu: 'GeForce GTX 1050 o similar',
      storage: '6 GB en SSD',
    }),
  },
}));

export const buildManifestFile = factory<ManifestFile>(() => ({
  path: 'Main.exe',
  sizeBytes: 8_421_376,
  sha256: sha256(),
  url: 'https://descargas.ejemplo/1.0.1/Main.exe',
}));

export const buildClientManifest = factory<ClientManifest>(() => ({
  version: '1.0.1',
  releasedAt: '2027-01-18T00:00:00Z',
  files: [buildManifestFile()],
}));
