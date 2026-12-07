# MuControl

MuControl is the local operations console for this OpenMU project. It replaces
the legacy panel for routine work while leaving the existing configuration
editors available for advanced, persistent configuration changes.

## Architecture

```text
Browser or Invoke-MuControl.ps1
              |
              | http://127.0.0.1:8082
              v
       MuControl service
       - modern static UI
       - public JSON API
       - operator authentication
       - validation and idempotency
       - durable audit journal
              |
              | authenticated internal route
              | X-OpenMU-Management-Token
              v
       OpenMU runtime bridge
       - authoritative live state
       - account operations
       - player/world actions
       - server lifecycle
       - safe log access
```

MuControl does not mount the Docker socket, execute GM chat commands, or edit
online player state directly in PostgreSQL. Live operations execute inside the
OpenMU process through a narrow authenticated bridge.

## Local endpoints

- MuControl UI/API: `http://127.0.0.1:8082/`
- Legacy OpenMU panel: `http://127.0.0.1:8081/`
- nginx development front door: `http://127.0.0.1/`
- PostgreSQL development port: `127.0.0.1:5433`

MuControl reaches the runtime bridge inside Compose at
`http://openmu-startup:8080/internal/management/v1`. Because the legacy
OpenMU web app is also published on host loopback, the same token-protected
route is reachable at `http://127.0.0.1:8081/internal/management/v1`. It has no
separate public or LAN-bound port.

Game ports remain published for the client. Management and database ports bind
to loopback in the local Compose override.

## Start the control plane

From `<repo>`:

```powershell
.\scripts\management\Initialize-MuControl.ps1
.\scripts\management\Start-MuControl.ps1
```

The initializer creates three independent 256-bit secrets in the ignored
`OpenMU\deploy\all-in-one\.env.mucontrol` file:

- `OPENMU_MANAGEMENT_TOKEN` authenticates MuControl to the internal bridge.
- `MUCONTROL_OPERATOR_TOKEN` authenticates an operator to protected API calls.
- `MUCONTROL_IDEMPOTENCY_HMAC_KEY` protects durable request fingerprints from
  offline password and security-code guessing.

When `MUCONTROL_LOCAL_UI_SESSION_ENABLED` is enabled, the browser UI
automatically establishes an HTTP-only local session for a loopback,
same-origin request. This lets the local UI use protected screens without
placing the operator token in the browser. The session endpoint rejects
non-loopback, cross-origin, or non-same-origin requests.

This is a local-development convenience and is disabled by default. Enable it
only when the Docker host and every container in the project network are
trusted; keep it disabled for remote, shared, or untrusted deployments.

Bearer authentication remains supported. It is required for the PowerShell
client, other non-browser clients, and any nonlocal browser/API use. For those
uses, open the ignored file locally and copy the operator token into MuControl
Settings. The initializer does not print secrets to terminal output. A browser
token is kept in `sessionStorage`; closing the tab session clears it. The
optional API-base setting accepts loopback URLs only, so a configured operator
token cannot be sent to a remote host.

`Start-MuControl.ps1` builds and starts PostgreSQL, OpenMU, MuControl, and nginx,
then waits until MuControl can reach the runtime bridge.

## Web console

The responsive console provides:

- Dashboard health and online-player summaries.
- Exact online-player inspection.
- Account search, creation, password reset, and state changes.
- Item and monster catalog search.
- Item drops, Zen changes, monster summons, teleport, broadcast, and disconnect.
- Game-server start, stop, and restart controls.
- Filterable redacted runtime logs.
- Durable mutation audit history.
- Session-only operator-token settings.

Every UI mutation sends an authoritative dry-run request first. Live execution
uses a separate idempotency key and requires a reason. Server lifecycle actions
also require typed confirmation.

## Public API

All routes are under `/api/v1`.

Public reads:

- `GET /health`
- `GET /meta/capabilities`
- `GET /servers`
- `GET /players/online`
- `GET /catalog/items?query={text}&limit={n}` (maximum 50)
- `GET /catalog/monsters?query={text}&limit={n}` (maximum 1000; returns only
  summonable definitions whose kind is `Monster`, each with its `naturalSpawns`,
  i.e. the configured spawn areas which tell where the monster normally appears)
- `GET /maps`
- `GET /maps/{serverId}/{mapNumber}/terrain?discriminator={n}`
- `GET /maps/{serverId}/{mapNumber}/objects?discriminator={n}`
- `GET /maps/{mapNumber}/spawn-areas?discriminator={n}`

Protected reads:

- `GET /accounts?query={text}&offset={n}&limit={n}` (maximum 100)
- `GET /logs?limit={n}&level={level}&query={text}`
- `GET /audit?limit={n}&idempotencyKey={uuid}`

Account mutations:

- `POST /accounts`
- `POST /accounts/{loginName}/state`
- `POST /accounts/{loginName}/password`

Runtime mutations:

- `POST /actions/drop-item-near-player`
- `POST /actions/give-money`
- `POST /actions/summon-monster`
- `POST /actions/teleport`
- `POST /actions/broadcast`
- `POST /actions/disconnect`

## Test Grounds

Test Grounds is the private, empty combat sandbox at map `82`. It has no public
move command, gate, NPCs, shops, or monster spawns. To enter it, use MuControl's
Teleport action with map `82` and coordinates `(128,128)`. The central 16×16 hub
is safe; the rest of the map permits combat and deaths respawn in that hub.

Monster spot mutations:

- `POST /maps/spawn-areas`
- `POST /maps/spawn-areas/{spawnAreaId}/delete`
- `POST /maps/clear-monsters`

Server mutations:

- `POST /servers/{serverId}/start?dryRun={bool}`
- `POST /servers/{serverId}/stop?dryRun={bool}`
- `POST /servers/{serverId}/restart?dryRun={bool}`

Protected reads and all mutations accept either of these local authorization
mechanisms:

- An automatic HTTP-only local session, only when
  `MUCONTROL_LOCAL_UI_SESSION_ENABLED` is enabled and the request comes from
  the loopback, same-origin MuControl UI.
- Bearer authorization, which remains required for the PowerShell client and
  every nonlocal or non-browser API caller:

```http
Authorization: Bearer <operator-token>
```

Every mutation additionally requires:

```http
Idempotency-Key: <uuid>
X-MuControl-Reason: <3-200 character reason>
Content-Type: application/json
```

The summon preview finds a walkable, non-safe-zone tile near the target before
it reports success. If no such tile exists within the selected radius, it
returns `409 Conflict` with `monster_spawn_area_invalid`; move the player out
of the safe zone or increase the radius before retrying.

### Live map and monster spots

`GET /maps/{serverId}/{mapNumber}/objects` returns a full snapshot of the
players and non-player characters currently on the map, which the Live Map page
polls while it is visible. `GET /maps/{serverId}/{mapNumber}/terrain` returns
the terrain as a base64 PNG. Note that the image is transposed relative to the
game coordinates: the horizontal pixel axis is the game **y** coordinate and the
vertical pixel axis is the game **x** coordinate.

`POST /maps/spawn-areas` creates a **persistent** `MonsterSpawnArea` with
`SpawnTrigger.Automatic`. The request takes a center (`centerX`/`centerY`), a
`radius` and a `quantity` — a normal spot uses 5 monsters, a hot spot 7 — and the
service derives the clamped tile box from them. The preview reports the resulting
box plus `walkableTileCount`, and rejects an area which has no walkable
non-safe-zone tile with `monster_spawn_area_invalid`.

Because the area is saved through a caching persistence context, the
configuration change listener updates the cached configuration of the running
game servers and the monsters spawn immediately, without a restart. A map which
has not been instantiated yet — maps are created lazily when the first player
enters — reports `liveSpawn: false`; the spot is stored and applies when the map
is created. Deleting an area removes the monsters it spawned from the live maps.

`GET /maps/{mapNumber}/spawn-areas` returns **only monster spots**. Merchants,
guards, gates and statues are stored as spawn areas too, and listing them would
invite deleting a shop by accident; `POST /maps/spawn-areas/{id}/delete` rejects
them as well, with `spawn_area_not_a_monster_spot`. The areas are read from the
persistence store rather than from a running server's cached configuration,
because a spot which was just created is not guaranteed to appear in the cached
`GameMapDefinition.MonsterSpawns` collection.

`POST /maps/clear-monsters` removes every live monster from one map, which is
useful to empty a map before designing its spots. It never touches non-monster
npcs. The removal affects only the running map: the spawn areas stay in the
configuration, so the monsters return when the map is created again after a
restart. Delete the spots themselves to make it permanent.

Action request bodies include `dryRun`. A repeated action with the same
idempotency key, payload, and reason returns the saved result. Reusing the key
with different input returns a conflict.

## PowerShell client

The typed local client reads the operator token from the ignored secret file:

```powershell
.\scripts\management\Invoke-MuControl.ps1 Health
.\scripts\management\Invoke-MuControl.ps1 Online
.\scripts\management\Invoke-MuControl.ps1 Accounts -Query test -Offset 0 -Limit 25
.\scripts\management\Invoke-MuControl.ps1 Logs -LogLevel Error -Limit 50
```

Example dry run:

```powershell
.\scripts\management\Invoke-MuControl.ps1 Summon `
  -Character TestElf -MonsterNumber 1 -DryRun `
  -Reason 'Preview a nearby test spawn'
```

Use the same idempotency key only when retrying an identical request after an
uncertain response. Use a new key for the live request after a dry run.

## Durability and secret handling

MuControl stores append-only JSONL files in its named `/data` volume:

- Audit events: `/data/audit/audit.jsonl`
- Idempotency records: `/data/idempotency/idempotency.jsonl`

Passwords are replaced with presence flags in audit payloads. Runtime log
output redacts password, token, API-key, authorization, and bearer-secret
patterns, including legacy Basic credentials and security codes. Durable
request fingerprints use a purpose-separated HMAC. On startup, MuControl
discards and removes any pre-HMAC idempotency records instead of trusting or
retaining their weaker fingerprints. The UI and request previews redact
authorization headers.

Neither the secret file nor the named-volume data belongs in Git.

## Failure handling

- `401`: configure the operator token; do not bypass authentication.
- `400`: correct the exact validation error; do not substitute another
  player, account, item, or monster.
- `409`: inspect the saved idempotent result before retrying. For a summon
  preview with `monster_spawn_area_invalid`, there is no valid walkable,
  non-safe-zone tile within the requested radius; adjust the player position or
  radius instead of retrying unchanged.
- `502` or `503`: check `/api/v1/health` and container logs.
- Timeout after a mutation: inspect Audit with the same idempotency key before
  retrying.

For populated servers, preview and obtain confirmation before disconnects,
teleports, lifecycle operations, large grants, or multi-spawn actions.

## Scope

MuControl owns frequent local operations. The legacy panel remains available
for broad OpenMU configuration graphs and installation/setup flows that are not
runtime operations. Persistent configuration editing should continue through
the typed OpenMU configuration tools rather than being approximated with live
actions.
