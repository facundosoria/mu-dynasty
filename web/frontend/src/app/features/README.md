# features

Una carpeta por ruta, con su `*.routes.ts` (`export default`), su página y lo que solo ella usa.
Una feature nunca importa otra: lo compartido sube a `widgets/` o a `shared/ui/`, y lo que la
cáscara dispara pasa por un token de `core` (la búsqueda).

| Carpeta                                     | Ruta                                                           |
| ------------------------------------------- | -------------------------------------------------------------- |
| `home`, `information`, `news`, `ranking`    | `/`, `/informacion`, `/noticias`, `/ranking`                   |
| `downloads`, `register`, `sign-in`, `legal` | `/descargas`, `/registro`, `/acceder`, `/legal/…`              |
| `wiki`                                      | `/wiki/…`; `wiki/domain/` son las fórmulas, en TypeScript puro |
| `search`                                    | La paleta `Ctrl+K`, diferida                                   |
| `not-found`, `kit`                          | La 404 y `/_kit` (solo en desarrollo)                          |

Toda vista con datos usa `toViewState` y `mu-async-view`; el estado de interfaz vive en la URL.

**Se prueba** con `npm test`, `npm run e2e`, `e2e:a11y` y `e2e:visual:docker`; el dominio de la
wiki, además, con `npm run test:domain` y `npm run mutation domain`.
