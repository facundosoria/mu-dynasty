# 0022 · Integración con el juego por la API Website de OpenMU con una clave de permisos mínimos

- **Estado:** Aceptada; pendiente de que el usuario cree la clave
- **Fecha:** 2026-11-30
- **Origen:** Arquitectura (resuelve el riesgo del plan §3.4)

## En dos frases

La web habla con el juego por `/api/website` de OpenMU, con una API key de rol WebManager
que solo tiene los permisos `website_status`, `website_register` y `website_events`. No usa
MuControl ni su token de operador, así que una web comprometida no puede administrar el
servidor.

## Contexto y problema

El plan integraba por MuControl y marcaba el riesgo: valida un único token con poder de
administrador. Al leer el código apareció algo más:

| | MuControl (`/api/v1`) | API Website de OpenMU (`/api/website`) |
| --- | --- | --- |
| Credencial | Un token de operador, sin alcances | API key con un permiso por función |
| Lecturas | `/servers`, `/players/online`, `/events` **sin autenticación**; exponen cuenta y dinero | Autenticadas; solo datos pensados para una web |
| Alta de cuentas | Con el token de administrador | Permiso `website_register`; 201 o 409 |
| Producción | No está en el compose de producción | Es parte de OpenMU |

## Opciones consideradas

1. MuControl con el token de operador.
2. Modificar MuControl para sumar un token acotado.
3. La API Website que OpenMU ya trae.

## Decisión

La opción 3. No hay que tocar código del servidor. La clave va como secreto de Docker y solo
la conoce el módulo `gameserver`.

## Consecuencias

- **Bueno:** mínimo privilegio real y auditable; el registro deja de estar bloqueado por un
  cambio en MuControl.
- **Malo:** la API Website no dice quién está conectado ni da horarios diarios, ni ranking
  paginado, de guilds o PK: el ranking va por vistas SQL (ADR 0019) y la columna «en línea»
  es opcional (`onlineKnown`). Sus validaciones son laxas, así que el back valida antes.

## Cómo se verifica

Pruebas con WireMock del adaptador. En el despliegue, una prueba de humo confirma que la
clave recibe 403 en una función no concedida. Gitleaks en cada PR.
