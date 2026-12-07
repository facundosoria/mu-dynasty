# Runbook

## Levantar el sitio simulado (Etapa A)

Necesitás Docker. Desde la raíz del repositorio:

```powershell
Copy-Item web/deploy/.env.example web/deploy/.env   # la primera vez
docker compose -f web/deploy/compose.mock.yaml up --build -d
web/deploy/smoke.ps1 -NoBuild                       # salud, encabezados y endurecimiento
docker compose -f web/deploy/compose.mock.yaml down
```

El sitio queda en <http://localhost:8080>. Las variables están explicadas en
`web/deploy/.env.example`.

- **Íconos de items:** nginx monta `OpenMU/src/Web/ItemEditor/wwwroot/img/items`. Si la carpeta
  no existe (un worktree parcial), el compose falla: apuntá `MU_ITEM_IMAGES_DIR` a la de un
  repositorio completo.
- **Cambiaste `nginx/`:** `docker compose -f web/deploy/compose.mock.yaml restart nginx`.
- **Cambiaste el front o los mocks:** repetí `up --build`.

## Ver los logs

```powershell
docker compose -f web/deploy/compose.mock.yaml logs -f            # todo
docker compose -f web/deploy/compose.mock.yaml logs -f frontend   # SSR y violaciones de CSP
docker compose -f web/deploy/compose.mock.yaml logs -f nginx      # accesos (IP truncada)
```

## Cambiar de escenario

El escenario del mock viaja en la cookie `mu_scenario`. En el sitio, usá el panel
**Escenarios** (abajo a la izquierda); recarga solo. Desde la consola:

```powershell
curl.exe --cookie "mu_scenario=live" http://localhost:8080/api/launch
```

La lista está en `web/frontend/mocks/scenario.ts`. Para revisar el sitio, los que más
muestran:

| Escenario | Qué se ve |
| --- | --- |
| `pre-launch` (por defecto) | Antes de abrir: cuenta regresiva con fecha a confirmar y pre-registro |
| `pre-launch-confirmed`, `launch-imminent` | La fecha confirmada, y la apertura que llega con la página abierta |
| `live`, `live-offline`, `maintenance` | El servidor abierto, caído y en mantenimiento |
| `empty`, `errors`, `network-down`, `slow` | Los estados vacío, de error, sin conexión y de carga |
| `registration-closed`, `turnstile-fails` | El registro apagado y la verificación que falla |
| `launcher` | Descargas con el launcher publicado |

El escenario `xss` manda textos y cuerpos que intentan inyectar código. En un contenedor, el mock no puede leer el marcador del nonce y
usa en su lugar el valor fijo del build.

## Abrir desde un celular de la red local

1. Buscá la IP de la máquina: `ipconfig` (la IPv4 del adaptador de la red, por ejemplo
   `192.168.1.50`).
2. En `web/deploy/.env`, agregala a los hosts:
   `MU_ALLOWED_HOSTS=localhost,127.0.0.1,192.168.1.50`. Sin esto el render responde
   `400 Bad Request`.
3. `docker compose -f web/deploy/compose.mock.yaml up -d` (recrea el front).
4. En el celular, en la misma red: `http://192.168.1.50:8080`.
5. Si no carga, permití el puerto en el Firewall de Windows para la red privada
   (PowerShell como administrador):
   `New-NetFirewallRule -DisplayName "MU web 8080" -Direction Inbound -Protocol TCP -LocalPort 8080 -Profile Private -Action Allow`
   y borrá la regla al terminar (`Remove-NetFirewallRule -DisplayName "MU web 8080"`).
   La regla vale para el perfil de red «Privada». Si `Get-NetConnectionProfile` muestra la red
   como «Public», marcala como privada en la configuración de Windows.

Por HTTP y fuera de `localhost`, la consola del navegador avisa que ignora
`Cross-Origin-Opener-Policy` (y Chromium, además, que no conoce `browsing-topics`). No son
violaciones de la CSP y desaparece lo primero con TLS.

## Hosts permitidos del render

El render responde solo a los nombres de `NG_ALLOWED_HOSTS` (separados por comas, admite
`*.dominio`). El compose lo toma de `MU_ALLOWED_HOSTS`. El build `production` no arranca si
está vacío o es `*`. El dominio real está a confirmar y no está escrito en el código.

## Ante una violación de CSP

1. **Leé el informe.** En los logs del front aparece como
   `{"event.category":"security","event":"csp.violation","directive":…,"blocked":…,"route":…}`.
   Se registra una muestra (`MU_CSP_REPORT_SAMPLE`, 0,1 por defecto; 1 en el compose). Que no
   haya informes no prueba que no haya violaciones: `report-to` pide HTTPS o `localhost` y no
   todos los navegadores lo implementan.
2. **Reproducila.** En la consola del navegador, o con una prueba que use
   `watchCspViolations(page)` y `expectNoCspViolations(page)` (`e2e/fixtures/csp.ts`).
3. **Distinguí el origen:**
   - Una extensión del navegador (`blocked` o la consola nombran `chrome-extension:`): nada que
     hacer.
   - Playwright al sacar una captura en WebKit inyecta un estilo y produce una violación de
     `style-src-elem`: es de la herramienta, no del sitio.
   - Código propio: corregí el código. **No se relaja la política** para que algo funcione.
4. **Causas habituales:**

   | Síntoma | Causa | Arreglo |
   | --- | --- | --- |
   | `style-src-attr` | `style="…"`, `[style.x]` o una librería que escribe atributos | Clase, `data-*` o `style.setProperty` desde código |
   | `script-src-elem` al cargar un tercero | Script agregado a mano | `ScriptLoaderService`, y el origen en `ALLOWED_SCRIPT_ORIGINS` y en `server/csp.ts` |
   | `require-trusted-types-for` | `innerHTML`, `script.src` o `eval` con texto | `mu-rich-text`, `ScriptLoaderService` |
   | `trusted-types` | Una política nueva | Revisarla; agregarla a `server/csp.ts` solo en la ruta que la necesite y anotarla acá |

5. Si es un cambio de la política, va a `src/server/csp.ts` (el único lugar donde está
   escrita), con su prueba y su motivo en [threat-model.md](security/threat-model.md).

## Turnstile

`/registro` agrega `https://challenges.cloudflare.com` a `script-src` y `frame-src`. El script
se carga con `ScriptLoaderService`, que usa la política de Trusted Types `mu-script-url`, ya
incluida. Con el widget real y la clave de prueba no hubo violaciones. Si Cloudflare creara
una política propia, la violación dirá su nombre: se agrega ese nombre solo para `/registro`
en `server/csp.ts`.

Las pruebas no salen a la red: un doble (`e2e/fixtures/register.ts`) reemplaza el script. Con
el widget real la red de la página no llega a quedar quieta, así que una prueba nueva que
visite `/registro` y espere `networkidle` tiene que instalar el doble antes.

Al llegar a `/registro` navegando desde otra página se carga el documento de nuevo (ADR 0035).

## Revisar secretos antes de un commit

```powershell
docker run --rm -v "${PWD}:/repo:ro" ghcr.io/gitleaks/gitleaks:v8.30.1 dir /repo/web --config /repo/web/.gitleaks.toml --redact
```

La CI lo repite sobre el historial. Un secreto que llegó al repositorio se rota.

## Si el render está caído

nginx responde 502 o 504 con `nginx/html/unavailable.html` (sin scripts). Mirá
`docker compose … ps` y los logs del front.
