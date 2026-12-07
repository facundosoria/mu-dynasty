# layout

La cáscara del sitio: barra de aviso, encabezado, cajón, barra inferior, pie y `Shell`, que
mueve el foco al título de cada página al navegar. `navigation.ts` es la única lista de enlaces
del menú.

**Depende de:** `shared`, `core`, `data-access` y `widgets`. Llega entera al bundle inicial: de
`shared/ui` importa los componentes uno por uno.

**Se prueba** con `npm test` y `npm run e2e -- --grep @w2c`.
