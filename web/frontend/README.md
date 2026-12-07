# Frontend

Angular 22 (standalone, sin zone.js, SSR), el servidor de mocks y todas las pruebas.

## De qué depende

Node 24, el contrato de [`../api/`](../api/README.md), el contenido de
[`../content/`](../content/README.md) y los datos de la wiki en `docs/wiki/data/`, en la raíz
del repositorio. El cliente de la API se genera antes de `start`, `build` y `test`.

## Comandos

| Comando                           | Hace                                                                                    |
| --------------------------------- | --------------------------------------------------------------------------------------- |
| `npm start`                       | Mocks (`:4010`) y `ng serve` (`:4200`)                                                  |
| `npm run verify`                  | Contrato, lint, formato, tipos, pruebas con cobertura, build, presupuestos y duplicados |
| `npm run e2e`                     | Playwright en Chromium; `e2e:all` en todos los navegadores                              |
| `npm run e2e:a11y` / `e2e:visual` | Accesibilidad y capturas                                                                |
| `npm run e2e:visual:docker`       | Capturas contra sus referencias, en el contenedor de la CI                              |
| `npm run lhci`                    | Lighthouse sobre un build `mock`, con compresión como la de nginx                       |
| `npm run test:domain`             | Solo el dominio de la wiki, con cobertura y sin build de Angular                        |
| `npm run budgets`                 | Tamaño de los chunks lazy del último build                                              |
| `npm run mutation [paquete]`      | Stryker sobre `util`, `core` y `domain`, uno tras otro                                  |

El escenario de los mocks se elige con la cookie `mu_scenario`
(ver [02-frontend.md §3.4](../docs/architecture/02-frontend.md)). Dónde va cada archivo:
[01-estructura.md](../docs/architecture/01-estructura.md).

## Puertos de las pruebas e2e

Playwright levanta sus propios servidores, en `:4000` (la app) y `:4010` (los mocks), y no
reutiliza uno que ya esté corriendo. Para correr en otros puertos, por ejemplo junto a otro
worktree, alcanzan las variables de entorno:

| Variable         | Qué fija                                      | Por defecto                |
| ---------------- | --------------------------------------------- | -------------------------- |
| `PORT`           | Puerto del servidor SSR                       | `4000`                     |
| `MU_MOCK_PORT`   | Puerto del servidor de mocks                  | `4010`                     |
| `MU_API_ORIGIN`  | A quién le pide la API el servidor SSR        | `http://127.0.0.1:<mocks>` |
| `MU_SITE_ORIGIN` | Origen público para las direcciones canónicas | `http://localhost:<app>`   |

```powershell
$env:PORT = '4600'; $env:MU_MOCK_PORT = '4610'; npm run e2e:all
```

Las pruebas abren la app y los mocks como `localhost` porque la cookie del escenario vale
para un nombre de host, no para un puerto; el SSR usa `127.0.0.1` para no depender de si
`localhost` resuelve antes a `::1`. Los mocks escuchan en las dos familias. `npm start` y
`npm run lhci` siguen usando los puertos fijos.

## Capturas de referencia

Las referencias de `e2e/visual/__screenshots__/` **solo valen dentro de la imagen de
Playwright** del job `visual` de la CI: fuera de ella cambian las fuentes y el antialiasing.
En Windows (o en cualquier máquina sin la imagen) `npm run e2e:visual` corre las demás
comprobaciones, deja la comparación sin hacer y lo anota en el informe de Playwright; que
pase ahí no dice nada sobre el aspecto. Para comparar desde una máquina de desarrollo, con
Docker andando:

```powershell
npm run e2e:visual:docker                                  # comparar
npm run e2e:visual:docker -- --grep '@w2a'                 # solo una unidad
npm run e2e:visual:docker -- --update-snapshots            # reescribir las que cambiaron
npm run e2e:visual:docker -- --update-snapshots --grep '@w2a'
```

Se regeneran **solo cuando el cambio visual es intencional** (07 §5.5): se miran los PNG uno
por uno, se versionan junto con el cambio y el informe de la unidad dice cuáles cambiaron y
por qué. Una prueba nueva usa `expectReference` (`e2e/visual/reference.ts`), que espera
fuentes e imágenes y saca lo que flota sobre la página; dentro de la imagen, una referencia
que falta hace fallar la prueba. Sin `--update-snapshots` (o `-u`), el comando corre con
`--update-snapshots=none`: no escribe ningún PNG en el worktree, tampoco el de una referencia
que falta.

El comando toma la imagen de `.github/workflows/web-ci.yml` y se niega a seguir si su versión
no es la de `@playwright/test`. Trabaja sobre una copia: del worktree solo escribe las
referencias y, en `test-results/visual-docker/`, el informe y las diferencias de la última
corrida. No publica puertos, así que no choca con otros servidores. La primera corrida baja
la imagen (3,7 GB en disco). Las dependencias de Linux quedan en un volumen por worktree
(`mu-web-visual-modules-<worktree>-<hash>`, que se borra con `docker volume rm` al borrar el
worktree) y la caché de npm en `mu-web-visual-npm-cache`, compartida. La imagen trae una
versión de Node más nueva que la que instala la CI; los píxeles los pone el navegador, que
es el mismo.

## Presupuesto por chunk

Ningún chunk lazy (los que no se descargan al entrar) puede pasar de 60 KB comprimidos con
gzip. `tools/check-chunk-budgets.ts` lo controla con `dist/frontend/browser-stats.json` y
hace fallar `verify`. El JavaScript inicial lo mide Lighthouse.

## Esquemas de Zod

Cada `data-access/<dominio>/index.ts` reexporta los esquemas generados de su dominio. El
`package.json` de `data-access/` declara la carpeta sin efectos secundarios: sin él, Zod
entra en el bundle inicial apenas algo importa un `index.ts`. No se borra.
