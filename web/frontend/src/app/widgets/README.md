# widgets

Presentación **con dominio** que usan dos o más features, o la cáscara.

| Carpeta                        | Qué hay                                                                               |
| ------------------------------ | ------------------------------------------------------------------------------------- |
| `launch/`                      | Fecha y cuenta regresiva de la apertura (`initial.ts`: lo que la cáscara necesita ya) |
| `server/`                      | Datos clave y estado del servidor                                                     |
| `news/`, `events/`, `content/` | Tarjetas de noticias, eventos y preguntas frecuentes                                  |
| `ranking/`, `wiki/`            | Clases, guilds, listas cortas e ícono y enlace de items                               |
| `community/`                   | Enlaces de comunidad                                                                  |

**Depende de:** `shared`, `core` y, de `data-access`, solo los tipos de `models`. No hace HTTP ni
inyecta el `Router`. Se entra por `@widgets/<carpeta>`.

**Se prueba** con `npm test` y a través de las páginas que los usan (`npm run e2e`).
