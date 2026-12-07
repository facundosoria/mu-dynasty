# data-access

La única puerta a la API. `generated/` sale de [`openapi.yaml`](../../../../api/openapi.yaml)
con `npm run api:generate` y no se versiona; nadie fuera de esta capa lo importa.

| Qué                           | Cómo se usa                                                              |
| ----------------------------- | ------------------------------------------------------------------------ |
| `models.ts`                   | Los tipos de la API (`@data-access/models`). No se escriben a mano       |
| `<dominio>/index.ts`          | Recursos, servicios y esquemas Zod de ese dominio                        |
| `launch/`, `site/`, `server/` | Los stores de raíz: fase y reloj del servidor, ajustes del sitio, estado |
| `wiki/`                       | Carga y valida `wiki-data.json`                                          |

**Depende de:** `core` y `shared/util`. `package.json` declara la carpeta sin efectos
secundarios: sin él, Zod entra en el bundle inicial. Quien construya esquemas en el navegador
importa antes la configuración `jitless` (ver `features/register/zod-without-eval.ts`; lo exige
`tools/zod-setup.spec.ts`).

**Se prueba** con `npm test`; el contrato, con `mocks/contract.spec.ts`.
