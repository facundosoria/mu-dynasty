# shared/ui

El sistema de diseño Umbra: un componente por carpeta, sin dominio. Reciben datos por
`input()` y avisan por `output()`. El inventario y sus variantes están en
[05-sistema-de-diseno.md](../../../../../docs/architecture/05-sistema-de-diseno.md); todos se
ven en `/_kit` (solo en desarrollo).

**Depende de:** `shared/util` y `shared/motion`. No hace HTTP, no inyecta stores y no conoce los
modelos de la API.

**Cómo se importa:** `@shared/ui` en las pantallas perezosas; `@shared/ui/<componente>` en lo
que llega al bundle inicial y en las pantallas de entrada
([ADR 0032](../../../../../docs/adr/0032-bundle-inicial-sin-barril.md)).

**Se prueba** con `npm test` (por rol y nombre accesible), `npm run e2e -- --grep @w2a` y las
capturas de `/_kit` (`npm run e2e:visual:docker`). `tokens.generated.ts` sale de
`npm run tokens:build`.
