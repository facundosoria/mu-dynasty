# Puesta en marcha del launcher de MU Dynasty

Guía para el dueño del proyecto: cuentas, claves, primera publicación y prueba en Windows limpio.
Todo es gratis. Los comandos son de PowerShell y se corren desde la raíz del repositorio
(`<repo>`). Esta guía acompaña a [runbook-publicar.md](runbook-publicar.md) y
[runbook-incidentes.md](runbook-incidentes.md) (en inglés), que explican cada opción.

> **Cómo se repartieron las claves.** El pedido original era «la clave de publicación en la PC y la
> `exec` en un pendrive». Se resolvió así, respetando el esquema de dos niveles (ADR-L013):
>
> - `pub-stable` y `pub-test` quedan en la **PC** (`D:\keys\`).
> - `exec` (programas y launcher) queda en un **pendrive de publicación**, que se conecta solo para
>   publicar.
> - `root-1` y `root-2` (las raíces, que firman `keys.json`) quedan en pendrive(s) o carpetas sin
>   conexión **distintos del de publicación**. `keys.json` lo firma **una raíz**, no `exec`.
> - Mínimo: **dos pendrives** (publicación y raíz; la segunda raíz con una copia en otro lugar, por
>   ejemplo en papel). Recomendado: **tres** (publicación, raíz 1, raíz 2).
> - La raíz **nunca se enchufa para publicar**: si la PC está comprometida un día de publicación,
>   quien la tenga no puede cambiar qué claves valen, y con la raíz a salvo todo se recupera sin que
>   ningún jugador reinstale.

**Ningún agente tiene que ver una contraseña ni un archivo `.p8`.** Solo los `.pub` son públicos.

## 0. Antes de empezar

- .NET 10 SDK, Git y Node.js LTS (`node -v`).
- Dos o tres pendrives, y cifrarlos (BitLocker To Go si la edición de Windows lo permite).
- Una contraseña distinta, de 12 caracteres o más, para cada clave, guardada aparte de las claves
  (un gestor de contraseñas o papel).

## 1. Cloudflare Pages

1. Crear la cuenta en <https://dash.cloudflare.com/sign-up> (no pide tarjeta) y confirmar el correo.
2. Activar la verificación en dos pasos en <https://dash.cloudflare.com/profile/authentication> y
   guardar los códigos de recuperación fuera de la PC.
3. Instalar wrangler, iniciar sesión y crear el proyecto:

   ```powershell
   npm install -g wrangler
   ```
   ```powershell
   wrangler login
   ```
   ```powershell
   wrangler pages project create mu-dynasty --production-branch main
   ```

4. Si `mu-dynasty` está tomado, elegir otro nombre y anotarlo: va en el paso 4 y reemplaza a
   `mu-dynasty` en todos los comandos de esta guía. Anotar la dirección exacta que muestra
   Cloudflare (`https://<proyecto>.pages.dev`).

## 2. Repositorio de versiones del launcher

1. Verificación en dos pasos: <https://github.com/settings/security>.
2. <https://github.com/new>: nombre `mu-dynasty-launcher-releases`, **Public**, con README, sin
   `.gitignore` ni licencia. Solo va a tener *releases*; ningún archivo del juego.
3. Anotar la dirección: `https://github.com/<cuenta>/mu-dynasty-launcher-releases`.

## 3. Las cinco claves

| Clave | Para qué | Dónde |
| --- | --- | --- |
| `root-1` | Firma `keys.json` y revoca | Pendrive A, lejos de la PC |
| `root-2` | Respaldo de la raíz | Pendrive B o papel, en otro lugar |
| `pub-stable-2026` | Archivos del juego, canal `stable` | `D:\keys\` (nunca dentro del repositorio) |
| `pub-test-2026` | Archivos del juego, canal `test` | `D:\keys\` |
| `exec-2026` | `Main.exe`, DLL y launcher | Pendrive C, conectado solo al publicar |

Conviene desconectar la red mientras se crean. En los ejemplos A = `E:`, B = `F:` y C = `G:`;
ajustar las letras.

**Opción A (un solo comando).** Pide dos veces cada contraseña, crea las cinco claves, se niega a
ponerlas dentro de un repositorio o a juntar en una unidad lo que tiene que estar separado, y al
final copia las públicas donde van:

```powershell
.\Launcher\packaging\New-ProductionKeys.ps1 -PublishingFolder D:\keys -ExecFolder G:\ -Root1Folder E:\ -Root2Folder F:\ -Year 2026
```

Si se corta a la mitad, repetir el mismo comando con `-Resume`. Nunca reemplaza una clave que ya
existe. Si PowerShell no deja correr scripts:
`powershell -ExecutionPolicy Bypass -File .\Launcher\packaging\New-ProductionKeys.ps1 …`.

**Opción B (a mano).** Cinco veces `keygen`, y después el paso 4:

```powershell
dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release -- keygen --out E:\root-1.p8 --key-id root-1
```

Repetir con `F:\root-2.p8` / `root-2`, `D:\keys\pub-stable-2026.p8`, `D:\keys\pub-test-2026.p8` y
`G:\exec-2026.p8`, cada una con su `--key-id` igual al nombre del archivo.

Después, en las dos opciones: copiar cada `.p8` a un segundo lugar (no a la nube ni a un chat).

Hecho eso (con la opción B, después del paso 4, que lee los `.pub`), **desenchufar los pendrives B
(`root-2`) y C (`exec`) y guardarlos**. El A queda solo para el paso 5. Ninguna unidad sin conexión
se deja enchufada: la de `exec` vuelve a la PC únicamente mientras se publica.

## 4. Completar los datos (un solo cambio)

Hay tres datos que solo existen después de los pasos 1 a 3. Todos los lugares tienen la marca
`MU_SETUP` (`git grep MU_SETUP -- Launcher`):

| Dato | Archivo (bajo `Launcher/`) | Clave | Formato |
| --- | --- | --- | --- |
| Proyecto de Pages | `src/MuDynasty.Launcher.App/Composition/LauncherDefaults.cs` | `PagesProject` (viene `mu-dynasty`) | minúsculas, números y `-` |
| Cuenta de GitHub | el mismo | `ReleasesOwner` | nombre de cuenta, sin dirección |
| Repositorio | el mismo | `ReleasesRepository` (viene `mu-dynasty-launcher-releases`) | nombre del repositorio |
| `root-1.pub`, `root-2.pub` | `src/MuDynasty.Launcher.Core/Security/ProductionKeys.cs` | `Root1`, `Root2` | base64 de 44 caracteres |
| `root-1.pub`, `root-2.pub` | `publish/roots.json` | `root-1`, `root-2` | ídem |
| `pub-stable`, `pub-test`, `exec` | `publish/keys-input.json` | `publicKey` de cada `keyId` | ídem |

Un comando escribe los seis renglones (si se usó la opción A, las claves ya están y alcanza con las
dos primeras opciones):

```powershell
.\Launcher\packaging\Set-ProductionValues.ps1 -PagesProject mu-dynasty -ReleasesRepository https://github.com/<cuenta>/mu-dynasty-launcher-releases -PublicKeys E:\root-1.pub, F:\root-2.pub, D:\keys\pub-stable-2026.pub, D:\keys\pub-test-2026.pub, G:\exec-2026.pub
```

Solo lee archivos `.pub`, no escribe nada si algo está mal y no reemplaza un dato ya cargado sin
`-Replace`. Al final dice qué falta. Mientras quede una marca: `Pack-Launcher.ps1` se niega a
empaquetar en `Release`, un launcher `Release` no arranca (sale con código 2) y `mud-publish` no
firma ni publica.

Después revisar las fechas de `publish/keys-input.json` (`expiresAt` y `notAfter`: hay que firmar un
documento nuevo antes de que venzan) y comprobar:

```powershell
git diff --stat
```
```powershell
dotnet build Launcher/MuDynasty.Launcher.sln -c Release
```
```powershell
dotnet test Launcher/MuDynasty.Launcher.sln -c Release --no-build
```

y confirmar el cambio con un commit (son datos públicos).

## 5. Firmar `keys.json` con una raíz

1. Enchufar el pendrive A.
2. Firmar:

   ```powershell
   dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release -- keys --root-key E:\root-1.p8 --root-key-id root-1 --store Launcher/dist
   ```

3. **Desenchufar el pendrive A y guardarlo.** No se vuelve a usar hasta que haya que cambiar o
   revocar una clave, o antes de que venza el documento.
4. Comprobar que no quede enchufada **ninguna** unidad sin conexión: ni A (`root-1`), ni B
   (`root-2`), ni C (`exec`, hasta que se publique).

## 6. Compilar el cliente que se publica

El árbol tiene que estar limpio (todo confirmado), el *preset* tiene que ser el de jugadores
(`windows-x64`, sin editor ni socket de control) y el commit tiene que llevar la etiqueta de la
versión:

```powershell
git tag -a client-v1.0.0 -m "client 1.0.0"
```
```powershell
.\scripts\client\Build-Client.ps1 -Preset windows-x64 -Configuration Release -Workspace publicar -NoActivate
```

La carpeta queda en `Client\versions\<BuildId>`.

Alcanza con una etiqueta anotada (`-a`). Firmarla es opcional: solo quien ya tenga una clave GPG
configurada en Git puede usar `-s` en lugar de `-a` (sin esa clave, `git tag -s` falla).

## 7. Primera publicación, canal `test`

`<servidor>` es la dirección con la que los jugadores llegan al servidor de juego (no `127.0.0.1`).

1. Enchufar el pendrive C (`exec`).
2. Publicar (pide las dos contraseñas, lista los programas que cambian y hay que escribir la versión):

   ```powershell
   dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release -- publish --source Client\versions\<BuildId> --store Launcher/dist --channel test --version 1.0.0 --key D:\keys\pub-test-2026.p8 --key-id pub-test-2026 --exec-key G:\exec-2026.p8 --exec-key-id exec-2026 --server-host <servidor> --server-port 44405 --base-url https://<proyecto-cdn>.pages.dev/packs/
   ```

3. **Desenchufar el pendrive C.**
4. Subir y comprobar:

   ```powershell
   dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release -- deploy --store Launcher/dist --project mu-dynasty
   ```
   ```powershell
   dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release -- audit --site https://<proyecto-cdn>.pages.dev/
   ```

   Es la primera vez que `deploy` corre contra Cloudflare de verdad: si `wrangler.cmd` no arranca,
   anotar el mensaje completo (se puede indicar la ruta con `--wrangler`).
5. Confirmar con un commit `Launcher/publish/releases/*.log`.
6. Guardar una copia de `Launcher/dist` (git la ignora).

## 8. Empaquetar el launcher y subirlo a GitHub

1. Empaquetar (la carpeta de salida, fuera del repositorio):

   ```powershell
   .\Launcher\packaging\Pack-Launcher.ps1 -Version 1.0.0 -OutputDirectory D:\Releases\launcher
   ```

   Anotar el **SHA-256 del paquete** y el **del instalador** que imprime.
2. En GitHub, en el repositorio de versiones: *Releases → Draft a new release*, etiqueta `v1.0.0`,
   adjuntar **todos** los archivos de `D:\Releases\launcher` (`releases.win.json`, el `.nupkg`,
   `MuDynastyLauncher-win-Setup.exe`, `RELEASES`, `assets.win.json`), **sin** marcar *pre-release*,
   y publicar.
3. Publicar de nuevo el cliente nombrando ese launcher (sin esto ningún launcher se actualiza solo),
   con el pendrive C enchufado solo mientras corre y desenchufado apenas termina: el comando del
   paso 7 más

   ```text
   --launcher-version 1.0.0 --launcher-feed https://github.com/<cuenta>/mu-dynasty-launcher-releases/ --launcher-package-sha256 <hash del paquete>
   ```

   y volver a hacer `deploy`, `audit` y el commit del registro.

Para el canal `stable`, repetir los pasos 7 y 8.3 con `--channel stable` y `pub-stable-2026`, recién
cuando la prueba en limpio salga bien.

## 9. Prueba en Windows limpio (manual)

En la PC de desarrollo no hay máquinas virtuales, así que esta parte queda a mano: una PC o máquina
virtual con **Windows 10** y otra con **Windows 11**, recién instaladas, sin .NET, con un usuario
**sin permisos de administrador**. Todo contra el sitio real y el canal `test`.

**Dónde anotar.** Copiar la planilla del final a
`<carpeta-local>` (una columna por
Windows) y dejar las capturas en `…\informes\capturas-w10\`, nombradas con el número del paso
(`P01-win11-smartscreen.png`).

**Canal `test`.** Antes de abrir el launcher por primera vez, crear en esa máquina
`%LOCALAPPDATA%\MU Dynasty\launcher.json` con estos dos comandos de PowerShell:

```powershell
New-Item -ItemType Directory -Force "$env:LOCALAPPDATA\MU Dynasty" | Out-Null
```
```powershell
[IO.File]::WriteAllText("$env:LOCALAPPDATA\MU Dynasty\launcher.json", '{ "channel": "test" }')
```

El archivo queda en UTF-8. Si se edita con el Bloc de notas, guardarlo como UTF-8; las barras de una
carpeta van dobles (`\\`). Después de abrir el launcher, comprobar en el registro la línea
`Channel Test, installation in …`. Si además aparece `launcher.json could not be read`, el archivo
está mal: corregirlo antes de seguir.

**Registro del launcher:** `%LOCALAPPDATA%\MU Dynasty\logs\`. Adjuntar el archivo del día ante
cualquier problema.

### P01. Descarga, SmartScreen y Defender

1. Descargar `MuDynastyLauncher-win-Setup.exe` desde el *release*, con el navegador.
2. `Get-FileHash "$env:USERPROFILE\Downloads\MuDynastyLauncher-win-Setup.exe" -Algorithm SHA256` y
   comparar con el hash anotado.
3. Abrirlo. Capturar cada aviso: el del navegador, «Windows protegió su PC» antes y después de tocar
   «Más información», y cualquier aviso de Defender.
4. `Get-MpThreatDetection | Select-Object -First 5`: tiene que salir vacío.

### P02. Process Monitor sobre el instalador, con un `version.dll` falso

Hacerlo en una máquina todavía sin el launcher (antes de P01 o desinstalando primero). Process
Monitor (Sysinternals) pide administrador; el instalador se abre con el usuario normal.

1. En `Descargas`, crear archivos falsos junto al instalador:

   ```powershell
   'version.dll','dwmapi.dll','winmm.dll','dxgi.dll','d3d9.dll','uxtheme.dll' | ForEach-Object { Set-Content "$env:USERPROFILE\Downloads\$_" 'not a library' }
   ```

2. En Process Monitor, filtro: *Path contains* `\Downloads\` y *Path ends with* `.dll`. Empezar la
   captura y abrir el instalador.
3. Resultado esperado: ninguna operación `Load Image` ni apertura exitosa de esos archivos, y ningún
   error de «imagen no válida». Capturar la lista filtrada y guardar el `.PML`.
4. Borrar los archivos falsos. **Si el instalador intentó cargar alguno**, anotarlo: hay que
   repartirlo dentro de un ZIP con carpeta propia (`seguridad.md` §4.5).

### P03. Instalación sin administrador y firmas

1. La instalación no tiene que pedir elevación (UAC). Queda en `%LOCALAPPDATA%\MuDynastyLauncher`,
   con accesos en el escritorio y el menú Inicio.
2. Firmas (guardar la salida):

   ```powershell
   Get-ChildItem "$env:LOCALAPPDATA\MuDynastyLauncher","$env:USERPROFILE\Downloads\MuDynastyLauncher-win-Setup.exe" -Recurse -Include *.exe,*.dll | Get-AuthenticodeSignature | Group-Object Status, { $_.SignerCertificate.Subject } | Format-Table Count, Name -Wrap
   ```

   Esperado: lo nuestro y `Setup.exe` figuran `NotSigned` (no hay certificado); las bibliotecas de
   .NET que van incluidas, firmadas por Microsoft. Repetir sobre
   `%LOCALAPPDATA%\MU Dynasty\game` después de P04.

### P04. Primera descarga completa

1. Apretar **Instalar** y tomar el tiempo con cronómetro en tres momentos: al apretar, cuando aparece
   «Instalando los archivos» y cuando aparece **Jugar**. Anotar la velocidad que muestra la barra y la
   conexión de esa máquina (con un test de velocidad).
2. Rango y caché del sitio, con el nombre de un paquete (`Get-ChildItem Launcher\dist\packs` en la PC
   de publicación):

   ```powershell
   curl.exe -s -D - -o NUL -r 0-1023 https://<proyecto-cdn>.pages.dev/packs/<paquete>
   ```

   Esperado: `206`, `Content-Range` y `Cache-Control: public, max-age=31536000, immutable`. Anotar
   `cf-cache-status` de dos pedidos seguidos. Si responde `200` (ignora el rango), el launcher igual
   funciona porque baja paquetes enteros: anotarlo. El launcher no registra los pedidos que salen
   bien, así que la proporción que sale de caché solo se puede muestrear así.

### P05. Actualización con 5 archivos cambiados

En la PC de publicación: copiar la carpeta de la versión publicada, cambiar 5 archivos (por ejemplo
2 texturas, 1 sonido, 1 tabla de `Data\Local` y `Main.exe` recompilado), compilar o etiquetar como
corresponda (`git tag -a client-v1.0.1 -m "client 1.0.1"`), publicar `1.0.1` y subir. Reabrir el launcher: anotar cuánto dice que va a bajar, el
tiempo hasta **Jugar** y capturar la barra.

### P06. Reparación

Con el launcher cerrado, en `%LOCALAPPDATA%\MU Dynasty\game`: borrar un archivo de un mapa
(`Data\World1\…`) y modificar una tabla de `Data\Local` (agregarle un byte). Abrir el launcher: anotar
qué muestra solo; apretar **Reparar**; anotar tiempo y comprobar con `Get-FileHash` que volvieron.

### P07. Corte de red

Durante una instalación desde cero (borrar antes `game`, `state` y `cache`), desconectar la red unos
10 segundos y volver a conectar. Anotar el mensaje, cuántos clics hizo falta para seguir y desde qué
porcentaje siguió.

### P08. Apagado en medio de la aplicación

Durante «Instalando los archivos», apagar la máquina sin cerrar nada (en una virtual, *Apagar
alimentación*; en una PC, el botón sostenido). Encender, abrir el launcher: esperado, que se recupere
solo (a lo sumo con un **Reintentar**), sin volver a bajar lo que ya estaba, y termine en **Jugar**.
Capturar la primera pantalla.

### P09. Disco casi lleno

En una máquina virtual (o con administrador), crear un disco chico y elegirlo como carpeta del juego:

```text
diskpart
create vdisk file=C:\chico.vhdx maximum=600 type=expandable
attach vdisk
create partition primary
format fs=ntfs quick
assign letter=V
exit
```

Con el launcher cerrado, cambiar `launcher.json`:

```powershell
[IO.File]::WriteAllText("$env:LOCALAPPDATA\MU Dynasty\launcher.json", '{ "channel": "test", "installFolder": "V:\\MU Dynasty" }')
```

Abrirlo y apretar **Instalar**: esperado, un mensaje claro de espacio insuficiente, sin colgarse.
Capturar. El registro de esa prueba queda en `V:\MU Dynasty\logs\` y tiene que decir
`installation in V:\MU Dynasty`. Al terminar, volver a escribir el `launcher.json` del principio.

### P10. Disco mecánico (si hay)

Con el juego instalado en un disco mecánico, apretar **Reparar** sin cambios y tomar el tiempo de la
verificación completa.

### P11. Comprobación A21: de dónde carga las bibliotecas

Con el launcher abierto:

```powershell
(Get-Process MuDynasty.Launcher.App).Modules | Where-Object ModuleName -in 'version.dll','dwmapi.dll','d3d9.dll','winmm.dll','dxgi.dll','dwrite.dll','uxtheme.dll','wtsapi32.dll','WindowsCodecs.dll' | Sort-Object ModuleName | Format-Table ModuleName, FileName
```

Esperado: `version`, `dwmapi`, `d3d9`, `winmm` y `dxgi` desde `C:\Windows\System32`. Después cerrar,
copiar esas nueve desde `System32` a `%LOCALAPPDATA%\MuDynastyLauncher\current\`, abrir y repetir:
las cinco primeras tienen que seguir saliendo de `System32`; `dwrite`, `uxtheme`, `wtsapi32` y
`WindowsCodecs` pueden salir de `current\` (riesgo aceptado, ADR-L016). **Borrar las copias** al
terminar. Guardar las dos salidas.

### P12. Entrar al servidor

Apretar **Jugar**, iniciar sesión en el servidor de prueba y caminar por un mapa. Anotar si Windows o
Defender dijo algo al abrir `Main.exe` y capturar el `ServerIP`/`ServerPort` que quedó en
`%APPDATA%\MuMain\MU Dynasty\config.ini`.

### P13. Auto-actualización del launcher

Empaquetar `1.0.1` (paso 8 con la versión nueva), subir su *release* y publicar el cliente nombrándolo.
Abrir el launcher instalado y no tocar nada: esperado, baja, se reinicia solo y el pie dice
«Launcher 1.0.1». Anotar el tiempo.

### P14. Ensayo de revocación de la clave `pub-test`

Se revoca de verdad la clave de prueba, en el canal `test`; `stable` no se toca.

1. Crear la clave de reemplazo en `D:\keys`:

   ```powershell
   dotnet run --project Launcher/src/MuDynasty.Launcher.Publisher -c Release -- keygen --out D:\keys\pub-test-2026-b.p8 --key-id pub-test-2026-b
   ```

2. Editar `Launcher/publish/keys-input.json`: subir `version` en 1; reemplazar la entrada
   `pub-test-2026` por una con `keyId` `pub-test-2026-b` y la pública nueva (mismos `channels`,
   `roles` y `notAfter`); `"revoked": [ "pub-test-2026" ]`; y en `minimumManifestSequence.test`, el
   número más alto de `Launcher/publish/releases/test.log` más 1.
3. Firmar con una raíz (paso 5) y desenchufarla.
4. Publicar la versión vigente con la clave nueva, agregando `--discard-previous`; `deploy` y `audit`.
5. Abrir el launcher instalado: esperado, llega solo a **Jugar** (o **Actualizar**) sin reinstalar.
   En el registro no tiene que quedar un error. Anotar y capturar.
6. A partir de ahí `test` se firma con `pub-test-2026-b`. Confirmar `keys-input.json` y el registro.

### P15. Desinstalar

Desde «Aplicaciones instaladas». Responder **No** a la pregunta sobre los datos y comprobar que
`%LOCALAPPDATA%\MU Dynasty` sigue; reinstalar, desinstalar respondiendo **Sí** y comprobar que se fue.
`%APPDATA%\MuMain` no se tiene que tocar nunca.

## Planilla de resultados

```markdown
# W10 · Resultados manuales

Fecha: · Versión del cliente: · Versión del launcher: · SHA-256 del instalador:

| Paso | Qué anotar | Windows 10 | Windows 11 |
| --- | --- | --- | --- |
| Equipo | versión de Windows (winver), disco, conexión (Mbps) | | |
| P01 | avisos vistos; hash igual; Defender | | |
| P02 | ¿cargó alguna DLL falsa? | | |
| P03 | ¿pidió UAC?; firmas por estado | | |
| P04 | tiempo de descarga; tiempo de instalación; MB/s; código de rango; cf-cache-status | | |
| P05 | MB bajados; tiempo | | |
| P06 | ¿detectó?; tiempo de reparar; hashes iguales | | |
| P07 | mensaje; clics; porcentaje al seguir | | |
| P08 | primera pantalla; ¿terminó bien?; ¿volvió a bajar? | | |
| P09 | mensaje | | |
| P10 | segundos de la verificación completa | | |
| P11 | módulos fuera de System32, sin y con copias | | |
| P12 | ¿entró?; avisos | | |
| P13 | ¿se actualizó solo?; segundos | | |
| P14 | ¿se curó solo? | | |
| P15 | datos conservados / borrados | | |

## Problemas

(Número de paso, qué pasó, captura y archivo de registro.)
```
