# core

Lo que existe una vez por aplicación. No dibuja nada ni sabe de páginas.

| Carpeta             | Qué hay                                                                                                          |
| ------------------- | ---------------------------------------------------------------------------------------------------------------- |
| `config/`           | Tokens de configuración (`API_BASE_URL`, `APP_ENV`)                                                              |
| `http/`             | Interceptores, `ApiError`, `toViewState` y las ayudas de los recursos                                            |
| `errors/`, `forms/` | Manejo global de errores y textos de errores y de validación                                                     |
| `platform/`         | Todo acceso al navegador detrás de un servicio: reloj, almacenamiento, portapapeles, `head`, scripts de terceros |
| `preferences/`      | `PreferencesStore` (aviso cerrado, reducir animaciones)                                                          |
| `routing/`, `seo/`  | Precarga por intención, estado en la URL, títulos, meta y datos estructurados                                    |

**Depende de:** `shared/util` y `shared/motion`. Nada de `data-access`, `widgets`, `layout` ni
`features`. Se entra solo por `@core`.

**Se prueba** con `npm test`; su mutación, con `npm run mutation core`.
