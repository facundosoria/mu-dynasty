# mocks

El servidor de la Etapa A: Express con handlers de MSW bajo `/api`
([ADR 0011](../../docs/adr/0011-servidor-de-mocks-en-node.md)). No va al bundle.

| Qué                                                           | Dónde                                                          |
| ------------------------------------------------------------- | -------------------------------------------------------------- |
| Handlers escritos a mano (estado, paginación, registro)       | `handlers/`                                                    |
| Datos de ejemplo, con las fábricas de `src/testing/factories` | `fixtures/`                                                    |
| Una situación por archivo                                     | `scenarios/`; la cookie `mu_scenario` la elige                 |
| Noticias, páginas y preguntas                                 | `content.ts`, que lee [`web/content`](../../content/README.md) |
| Salida de Orval                                               | `generated/` (no se versiona)                                  |

**Depende de:** el contrato y `web/content`. `npm run mock` lo levanta en `:4010`
(`MU_MOCK_PORT`). **Se prueba** con `npm run test:ci`: `contract.spec.ts` valida cada operación
en cada escenario contra los esquemas generados.
