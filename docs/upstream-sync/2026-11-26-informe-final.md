# Informe final: OpenMU actualizado a upstream

Fecha: 2026-11-26. Rama `feature/upstream-sync`, en el worktree `<repo-sync>`.
Upstream traído: `MUnique/OpenMU` `e56714420` (snapshot `ccc8ff1d3`).
El merge está en el commit WIP `24fa981f8` y los arreglos en `5c648af6a`.

El análisis previo (qué cambió en upstream y si de verdad nos basábamos en él) está en
[2026-11-25-informe-upstream.md](2026-11-25-informe-upstream.md).

## 1. Estado en una línea

El servidor actualizado compila y pasa los tests. Abre la base de datos que ya teníamos
sin perder nada: se probó sobre una copia, con las 20 cuentas, los 76 personajes y los 4.611 items intactos.
MuControl, la wiki y nginx levantan. Se jugó con el cliente contra el servidor nuevo (abajo).
Funcionó todo lo que se probó; las skills quedan sin probar.

### Prueba jugando (2026-11-26)

Cuenta de prueba `qatest1` (creada con la API de MuControl, su contraseña está en
`OpenMU/deploy/all-in-one/.env.testaccount`, ignorado por git) y personaje Dark Knight `QaKnight`.

| Qué | Resultado |
|---|---|
| Lista de servidores y login | anda |
| Crear personaje y entrar a Lorencia | anda |
| HUD, inventario, mover y equipar items | anda; se ve nuestro "Weapon Dmg 8.0% rise" |
| Baúl (Baz) | abre |
| Combate | mató una araña invocada y ganó 18 de experiencia, guardada en la base |
| Comprar en Hanzo | compró una Short Sword a 230 zen (500.000 → 499.770) |
| API de MuControl | crear cuenta, teletransportar, invocar monstruos y dar zen andan |
| Skills y cooldowns | **sin probar** (un Dark Knight nivel 1 no tiene skills) |

Cosas que vi:
- Upstream agrega mercaderes ambulantes, y entre ellos aparece **Marlon** en Lorencia y Atlans, aunque sus quests
  están desactivadas en nuestro proyecto.
- El connect server tira una excepción cuando un cliente le manda un paquete demasiado grande: le falta un `return`
  después de desconectarlo. Ya pasaba antes del merge; solo ensucia el log.
- `give-money` de la API pide el monto como texto (`"500000"`), por el zen de 64 bits.
- Lorencia no tiene monstruos en esta base: los spots se sacaron a mano en julio.

## 2. Tests

| Proyecto | Resultado |
|---|---|
| MUnique.OpenMU.Tests | 3.734 / 3.741 (7 omitidos a propósito) |
| MUnique.OpenMU.Network.Packets.Tests | 711 / 711 |
| MUnique.OpenMU.Persistence.Initialization.Tests | 1.042 / 1.054 (12 omitidos a propósito) |
| MUnique.OpenMU.Web.Tests | 894 / 894 |

## 3. Qué ganamos con upstream

- Castle Siege completo, Doppelganger, Raklion, Imperial Guardian e Illusion Temple.
- Master trees terminados para Elfo, Summoner y Rage Fighter.
- Items nuevos: 56 definiciones más en la base; por ejemplo las alas chicas, Lucky Coin, talismanes y reset fruits.
- Cientos de fixes de items, trade (incluido un robo de items por trade), crafting, skills, movimiento y concurrencia.
- Requisitos de orbes y scrolls corregidos a los valores reales de S6. Por ejemplo, Orb of Healing pasa de 100 a 52 de energía.
- Admin panel con login propio (2FA y API keys), backups, visor de logs y servidor MCP.
- Localización al español.
- Postgres con mejor performance (modelos compilados de EF).

## 4. Qué arreglé encima del merge (nuestro balance contra el de upstream)

Estos los encontraron los tests o la prueba con la base vieja. Sin el arreglo, cada uno rompía algo nuestro.

**Balance y economía**
- **Escudos y libros con excellent.** La fórmula de upstream les daba defensa excellent proporcional a los escudos
  (y algo parecido a los libros). Nosotros no la dábamos. `ItemPowerUpFactory.AddParts` ahora tiene un parámetro
  `proportional`; los escudos y BookRise lo pasan en `false` y quedan como antes del merge.
- **Joyas core en el Jewel Merchant.** Se cobraba el stack entero que muestra la tienda en vez de una pieza.
  `BuyNpcItemAction` ahora calcula el precio sobre la pieza normalizada.
- **Reparar items sin valor.** Con el zen sin signo, un item de precio negativo (Devil's Invitation) costaba 1 de reparar.
  Volvió a ser gratis (`ItemPriceCalculator.CalculateRepairPrice`).

**Gens desactivado**
- Upstream agrega una corrección de spawns que vuelve a poner los NPC de Gens Duprian (Lorencia) y Vanert (Noria).
  La saqué de `NpcSpawnsUpdatePlugInSeason6`, con un comentario.

**Nuestros items y mapas con textos traducibles**
- Upstream ahora exige que todo nombre venga de un archivo de recursos. Agregué los recursos (inglés, alemán y chino) de:
  - los 11 orbes de skills de arma;
  - la Pump Shotgun y sus cartuchos;
  - los niveles de Weapon Rise y Magic Rise;
  - el mapa Test Grounds.
- Test Grounds (mapa 82) quedó registrado como mapa de Season 6.

**MuControl y la API de administración**
- Upstream exige login del admin en todos los controladores. Eso mandaba la API de MuControl a la pantalla de login.
  `ManagementController` quedó con `[AllowAnonymous]`; lo sigue protegiendo el token de MuControl.
  Verificado: sin token da 401 y con token da 200.

**Concurrencia**
- La limpieza de tickets de login vencidos no tomaba el lock. El test concurrente fallaba de vez en cuando.

**Docker**
- Upstream fija `postgres:18`. Nuestras bases se crearon con `postgres` (latest), que hoy es la **19**,
  y la 18 no puede abrir datos de la 19: el contenedor no arranca.
  Lo fijé en `postgres:19` en los cuatro `docker-compose`. Es la misma imagen que veníamos usando.

**Tests de upstream ajustados a nuestras decisiones**
- La copia congelada de las fórmulas viejas ahora tiene nuestro excellent proporcional.
- Los tests de la parte ancient del escudo ya no suman una parte excellent, porque los escudos no la tienen.
- Las comparaciones de precios toman los precios negativos viejos como 0 y saltean las joyas core.
- Los textos de las quests que desactivamos (Marlon, héroe) quedan exentos.
- La cantidad de perfiles de stats cuenta nuestros 13 items.
- El test de puertos crea 3 servidores.
- El snapshot del MCP ya no lista ChatServer.

## 5. Cliente (MuMain)

No se hizo merge del cliente (upstream cambió renderer y UI; ver el informe anterior). Solo se adaptó al protocolo nuevo:

- Se regeneraron los bindings de ClientLibrary desde el XML de paquetes nuevo.
- Se arreglaron los lugares que los llaman:
  - `SendPing` ahora manda también la velocidad de magia.
  - El impuesto del castillo usa el enum `CastleSiegeTaxType`: HuntingZoneEntranceFee, ChaosMachine y Store.
  - `SendDuelChannelQuitRequest` ahora recibe el canal.
  - Los comandos de guild en el asedio usan el enum nuevo.
  - `SendUnlockVault` manda la contraseña vacía; el servidor la ignora.
  - El objetivo de las skills de Illusion Temple pasó a 16 bits.
- Los paquetes servidor→cliente que cambió upstream se revisaron uno por uno. La mayoría solo alinea el XML de upstream con
  lo que nuestro cliente ya leía. Los bytes agregados al final no rompen: el cliente solo exige `size >= sizeof(T)`.
- El `BonusMoney` de los mini juegos había pasado a 64 bits y rompía la tabla del cliente. Volvió a 4 bytes.
- Build Release publicado: `20261126-073934-upstream-sync-24fa981f88`.

## 6. Prueba con nuestra base de datos real (copia)

Hice un backup de la base antes de empezar (`<carpeta-local>`).
Después copié el volumen `all-in-one_dbdata` a `upgradetest_dbdata` y levanté el servidor nuevo sobre la copia.

| | Antes | Después |
|---|---|---|
| Cuentas / personajes / items | 20 / 76 / 4.611 | 20 / 76 / 4.611 |
| Experiencia de los `ancient*` | 820.362.580 | igual |
| Definiciones de items | 689 | 745 (items nuevos de upstream) |
| Áreas de spawn | 6.311 | 6.597 |
| Última migración | `AddSkillCooldownSeconds` | `AddZenDropsAndRewardTiers` |

- Las migraciones y las actualizaciones obligatorias corrieron sin errores, y el servidor arrancó.
- Los spawns nuevos son **solo** de Crywolf (+76) e Illusion Temple (+27 por mapa).
  **Los mapas de campo donde ponés los spots a mano no cambiaron.**
- Siguen nuestros 11 orbes de skills y el mapa 82.
- Cambiaron requisitos de items viejos, todos correcciones de upstream:
  - 17 orbes y scrolls de S6;
  - el Transformation Ring ahora exige nivel 50.
- Avisos esperables en el log:
  - "Unknown plugin type" para 7 plugins que upstream borró o reemplazó: el de durabilidad de Plasma Storm,
    nuestro handler duplicado de inventario, nuestro fix de Vulcanus (upstream trae el suyo) y updates viejos
    que ahora usan GUID;
  - `libgssapi_krb5.so.2`, que Npgsql busca y no necesita.

## 7. Qué cambia o se rompe para nosotros

**Al levantar**
- **Puertos de los game servers: 55901-55903 → 45901-45903.** Upstream los sacó del rango dinámico de Windows
  y el compose nuevo solo publica los 4590x.
  - La actualización que mueve los puertos en la base **no es obligatoria**, así que una base vieja queda en 5590x
    y el cliente no puede entrar.
  - En la copia la apliqué yo (mismo cambio que hace el plugin, y quedó registrada como instalada).
  - **En la base real hay que aplicarla**: en el admin panel, Updates → "Move server ports out of the dynamic port range".
    También hay que abrir esos puertos si hay firewall o port forwarding.
- **Postgres 19 fijo** (ver la sección 4). Un compañero con una imagen `postgres` vieja (18) necesita `docker pull postgres:19`,
  o va a tener el problema al revés.
- **Admin panel con login propio** en vez de `.htpasswd`.
- La base migrada **ya no sirve para el servidor de `dev`**: las migraciones nuevas no se deshacen solas.
  Para volver atrás está el backup.

**Funciones nuestras que se pierden o cambian**
- Toggles del live map, búsqueda de jugadores y teleport desde el mapa.
- Búsqueda de online y DMs de Discord.
- Nuestro chequeo de tiempos al caminar, reemplazado por el `WalkSpeedCheck` de upstream.
- La configuración de la Jewel of Life, reemplazada por `ItemUpgradeConfiguration`.
- El chat server y los amigos: upstream los sacó, y el chart de k8s todavía referencia chat.
- Topes de precios de upstream, y versión de cliente estricta en el ticket de login.
- Los números de update pasan a ser GUIDs.
- Plasma Storm ya no baja la durabilidad de un item al azar: upstream sacó ese plugin.
- El crafting de upstream usaba TemporaryStorage; quedó nuestro `CraftingStorage` persistente.
- Los diálogos de Lucky comparten una sola grilla.
- Nuestro excellent proporcional pisa los términos excellent de upstream. Cuatro tests de upstream quedan ignorados por eso.

## 8. Cómo levantarlo

Ahora mismo, en Docker, está levantado el entorno de prueba (proyecto compose `upgradetest`, sobre la **copia** de la base):
- servidor: connect server 44405, game servers 45901-45903;
- admin: http://127.0.0.1:8081;
- MuControl: http://127.0.0.1:8082;
- wiki: http://127.0.0.1:8083.

Tu volumen real `all-in-one_dbdata` no se tocó. El intento con postgres 18 le dejó una carpeta vacía `18/` de 8 KB, que es inofensiva.

Cliente:

```powershell
cd <repo-sync>
.\Client\Run-Client.cmd 20261126-073934-upstream-sync-24fa981f88
```

Para pasar a tu base real cuando quieras:

```powershell
cd <repo-sync>\OpenMU\deploy\all-in-one
docker compose -p upgradetest down
docker compose up -d --build
```

Después aplicá el update de puertos en el admin panel (sección 7). Antes, conviene un backup nuevo.
El volumen de prueba se borra con `docker volume rm upgradetest_dbdata upgradetest_adminpanel-keys upgradetest_mucontrol-data`.

## 9. Pendiente

- Probar en el juego las skills y sus cooldowns, la compra en el Jewel Merchant, un escudo excellent y los orbes
  de skills de arma.
- Push de `feature/upstream-sync` y merge a nuestra rama de trabajo.
