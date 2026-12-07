# 03 · Arquitectura del backend

Java 25, Spring Boot 4.1.x (4.1.1 o posterior), Spring MVC con hilos virtuales, Spring
Modulith 2.1 y Spring Security 7.1. Gradle con Kotlin DSL y catálogo de versiones
(`gradle/libs.versions.toml`). Las librerías que no tienen versión en este documento se
toman en la última estable y se fijan en el catálogo en W1b.

El back se construye en la Etapa B. Implementa el contrato de `04-contrato.md` sin
cambiarlo: el front ya está aprobado contra ese contrato.

Tres ideas que ordenan todo lo demás:

1. **Monolito modular.** Un solo proceso, módulos con límites que verifica una prueba.
2. **Hexagonal por módulo.** El dominio no conoce Spring, HTTP ni SQL.
3. **La web no puede romper el juego.** No escribe en ninguna base, lee por vistas con un
   rol de solo lectura y habla con el juego por una API con permisos mínimos.

---

## 1. Módulos

Paquete base: `com.mudynasty.web`. Cada paquete de primer nivel es un módulo de Spring
Modulith.

| Módulo | Responsabilidad | Operaciones del contrato | API pública hacia otros módulos | Puertos de salida | Adaptadores de salida | Depende de |
| --- | --- | --- | --- | --- | --- | --- |
| `shared` (abierto) | ProblemDetail, tipos de valor, paginación, reloj, caché con último valor bueno | — | Todo el paquete | — | — | — |
| `gameserver` | Anticorrupción: el único que conoce la API Website de OpenMU y MuControl | — | `GameServerApi` | — | `OpenMuWebsiteClient`, `MuControlOnlinePlayersClient` (opcional) | `shared` |
| `site` | Apertura y fase, ajustes del sitio, datos clave, info, descargas, manifiesto | `getLaunch`, `getSiteSettings`, `getServerFacts`, `getServerInfo`, `getDownloads`, `getClientManifest` | `SiteApi` (fase y flags) | `ServerPopulationPort` | Adaptador a `ServerStatusApi` | `shared`, `serverstatus` |
| `serverstatus` | Estado en vivo y jugadores en línea | `getServerStatus` | `ServerStatusApi` | `GameServerStatusPort` | Adaptador a `GameServerApi` | `shared`, `gameserver` |
| `events` | Calendario de eventos y próximo evento | `listEvents`, `getNextEvent` | — | `UpcomingEventsPort`, `EventTimetablePort` | Adaptador a `GameServerApi`; horarios (punto abierto de W3b) | `shared`, `gameserver` |
| `content` | Noticias, páginas y FAQ desde `web/content/` | `listNews`, `getNewsArticle`, `getContentPage`, `listFaq` | — | `ContentSourcePort`, `MarkdownRendererPort` | `FileSystemContentSource`, `CommonMarkRenderer` | `shared` |
| `ranking` | Rankings de personajes, guilds y PK | `listCharacterRanking`, `getCharacterRank`, `listGuildRanking`, `listPkRanking` | — | `RankingSnapshotPort`, `OnlinePlayersPort` | `JdbcRankingSnapshotRepository`, adaptador a `GameServerApi` | `shared`, `gameserver` |
| `accounts` | Registro de cuentas | `createAccount` | — | `AccountRegistrarPort`, `HumanVerificationPort`, `BreachedPasswordPort`, `RegistrationThrottlePort`, `IdempotencyStorePort` | Adaptador a `GameServerApi`, `TurnstileClient`, `HibpRangeClient`, `Bucket4jThrottle`, `CaffeineIdempotencyStore` | `shared`, `gameserver`, `site` |

```mermaid
flowchart TD
  site --> serverstatus
  serverstatus --> gameserver
  events --> gameserver
  ranking --> gameserver
  accounts --> gameserver
  accounts --> site
  content
  site & serverstatus & events & ranking & accounts & content & gameserver --> shared
  gameserver -. HTTP, X-Api-Key .-> OpenMU[(API Website de OpenMU)]
  gameserver -. HTTP interno, opcional .-> MuControl[(MuControl)]
  ranking -. JDBC, web_readonly .-> PG[(PostgreSQL de OpenMU: vistas web.*)]
  content -. archivos .-> FS[(web/content)]
```

No hay ciclos. `gameserver` no depende de ningún módulo de negocio: ellos definen el puerto
que necesitan y lo implementan con un adaptador fino que delega en `GameServerApi`.

No existen los módulos `wiki` ni `news` del plan original: la wiki es un archivo estático
que sirve nginx, y las noticias son contenido como las páginas y la FAQ.

### 1.1 Declaración de un módulo

```java
// ranking/package-info.java
@org.springframework.modulith.ApplicationModule(
    displayName = "Ranking",
    allowedDependencies = {"shared", "gameserver"})
package com.mudynasty.web.ranking;
```

```java
// shared/package-info.java
@org.springframework.modulith.ApplicationModule(type = ApplicationModule.Type.OPEN)
package com.mudynasty.web.shared;
```

`allowedDependencies` es la tabla de arriba, escrita en código. Lo que un módulo expone a
los demás son solo los tipos de su paquete raíz (`ServerStatusApi`, `SiteApi`,
`GameServerApi` y los `record` que usan). Todo lo que está en `domain`, `application` e
`infrastructure` es interno y Modulith lo hace cumplir.

### 1.2 Prueba de modularidad

```java
// test/.../architecture/ModularityTests.java
class ModularityTests {

  private static final ApplicationModules MODULES = ApplicationModules.of(WebApplication.class);

  @Test
  void modulesRespectTheirBoundaries() {
    MODULES.verify();
  }

  @Test
  void writesModuleDocumentation() {
    new Documenter(MODULES, Documenter.Options.defaults().withOutputFolder("build/modulith"))
        .writeModulesAsPlantUml()
        .writeIndividualModulesAsPlantUml()
        .writeModuleCanvases();
  }
}
```

La tarea `copyModulithDocs` de Gradle copia `build/modulith/` a
`web/docs/architecture/modules/`. Los diagramas del repo salen del código.

---

## 2. Hexagonal dentro de un módulo

```text
ranking/
├── package-info.java
├── domain/            # modelo y reglas; Java puro
├── application/       # casos de uso y puertos de salida
└── infrastructure/
    ├── web/           # controlador, DTO, mapeo
    ├── persistence/   # JdbcClient
    └── client/        # adaptadores hacia otros módulos o servicios HTTP
```

| Capa | Puede usar | No puede usar |
| --- | --- | --- |
| `domain` | Java, `shared` (tipos de valor) | Spring, Jackson, JDBC, `application`, `infrastructure` |
| `application` | `domain`, `shared`, `@Service`, `@Transactional` no aplica (no hay escrituras) | `infrastructure`, `jakarta.servlet`, `org.springframework.web` |
| `infrastructure.web` | `application`, `domain`, Spring MVC, Bean Validation | Otros adaptadores, `JdbcClient`, `RestClient` |
| `infrastructure.persistence` / `client` / `cache` | `application` (implementa sus puertos), `domain` | `infrastructure.web` |

### 2.1 Ejemplo completo: `ranking`

El ranking se resuelve con una **foto en memoria**. Cada cinco minutos se lee cada vista
una vez; filtrar, paginar y buscar el puesto son operaciones del dominio sobre esa foto. Así
no hay una consulta SQL por combinación de filtros, la base del juego recibe tres consultas
cada cinco minutos pase lo que pase, y la lógica se prueba sin base.

```java
// ranking/domain/RankedCharacter.java
public record RankedCharacter(
    String name,
    CharacterClassRef characterClass,
    int level,
    int masterLevel,
    long experience,
    Instant createdAt,
    GuildRef guild) {

  public int score() {
    return level + masterLevel;
  }
}
```

```java
// ranking/domain/CharacterRanking.java
public final class CharacterRanking {

  /** Order of the ranking: score, then experience, then the older character. */
  public static final Comparator<RankedCharacter> ORDER =
      Comparator.comparingInt(RankedCharacter::score).reversed()
          .thenComparing(Comparator.comparingLong(RankedCharacter::experience).reversed())
          .thenComparing(RankedCharacter::createdAt);

  private final List<RankedCharacter> ordered; // immutable, already sorted
  private final Instant takenAt;

  public Page<Ranked<RankedCharacter>> page(CharacterFilter filter, PageRequest request) { … }

  public Optional<Ranked<RankedCharacter>> find(String name, CharacterFilter filter) { … }
}
```

```java
// ranking/application/RankingSnapshotPort.java  (puerto de salida)
public interface RankingSnapshotPort {
  List<RankedCharacter> loadCharacters(int limit);
  List<RankedGuild> loadGuilds(int limit);
  List<PkRecord> loadPkRecords(int limit);
}

// ranking/application/OnlinePlayersPort.java  (puerto de salida)
public interface OnlinePlayersPort {
  /** Empty when nobody can tell who is online; the page then answers onlineKnown=false. */
  Optional<Set<String>> onlineCharacterNames();
}

// ranking/application/BrowseCharacterRanking.java  (caso de uso)
@Service
public class BrowseCharacterRanking {

  private final RankingSnapshots snapshots;      // caché de la foto, ver §5
  private final OnlinePlayersPort onlinePlayers;

  public CharacterRankingView handle(CharacterRankingQuery query) { … }
}
```

```java
// ranking/infrastructure/persistence/JdbcRankingSnapshotRepository.java
@Repository
class JdbcRankingSnapshotRepository implements RankingSnapshotPort {

  private static final String CHARACTERS = """
      SELECT name, class_number, level, master_level, experience, created_at,
             guild_name, guild_logo
        FROM web.ranking_characters
       LIMIT :limit
      """;

  private final JdbcClient jdbc;

  @Override
  public List<RankedCharacter> loadCharacters(int limit) {
    return jdbc.sql(CHARACTERS).param("limit", limit).query(this::toCharacter).list();
  }
}
```

```java
// ranking/infrastructure/web/RankingController.java
@RestController
@RequestMapping("/api/ranking")
class RankingController {

  private final BrowseCharacterRanking browseCharacters;

  @GetMapping("/characters")
  ResponseEntity<CharacterRankingPageResponse> listCharacterRanking(
      @RequestParam(name = "class", required = false) ClassFamily family,
      @RequestParam(required = false) Boolean online,
      @RequestParam(defaultValue = "1") @Min(1) @Max(10000) int page,
      @RequestParam(defaultValue = "50") @Min(1) @Max(100) int size) {
    var view = browseCharacters.handle(new CharacterRankingQuery(family, online, page, size));
    return ResponseEntity.ok()
        .cacheControl(CachePolicies.RANKING)
        .body(RankingResponses.from(view));
  }
}
```

Reglas del borde web:

- Los DTO son `record` con sufijo `Response` o `Request`, en `infrastructure.web`. Sus
  nombres de campo son los del contrato. Nunca se devuelve un tipo del dominio.
- El mapeo es explícito, en una clase `…Responses` con métodos estáticos. Sin MapStruct: son
  pocos DTO y el mapeo a mano se lee y se prueba.
- La validación de entrada es Bean Validation en el controlador y en los `record` de
  pedido. El dominio valida sus invariantes en los constructores compactos.
- `Cache-Control` sale de constantes de `shared` (`CachePolicies`), una por fila de la tabla
  de `04-contrato.md` §5.
- La familia de clase y el nombre de la evolución salen de `CharacterClassCatalog`
  (`ranking/domain`), una tabla de número de clase → `ClassFamily` y nombre. La base guarda
  el nombre como texto localizado; no se usa.

### 2.2 `gameserver`: la capa anticorrupción

```java
// gameserver/GameServerApi.java  (API pública del módulo)
public interface GameServerApi {

  GameServerSnapshot status();                       // throws GameServerUnavailableException

  List<UpcomingGameEvent> upcomingEvents();          // throws GameServerUnavailableException

  AccountCreationOutcome createAccount(NewGameAccount account);

  Optional<Set<String>> onlineCharacterNames();      // empty when MuControl is not configured
}

public record GameServerSnapshot(boolean online, int players, Integer capacity) {}

public record UpcomingGameEvent(UUID id, String name, Instant nextStart) {}

public record NewGameAccount(String loginName, char[] password, String email) {}

public enum AccountCreationOutcome { CREATED, LOGIN_NAME_TAKEN, REJECTED }
```

- Los tipos de OpenMU (`WebsiteServerStatus`, `WebsiteServerEvents`) son `record` privados
  del paquete `gameserver.infrastructure.client`. Fuera del módulo nadie los ve.
- Con varios game servers, `status()` suma jugadores y capacidad, y `online` es verdadero si
  alguno lo está. `upcomingEvents()` toma, por evento, el inicio más próximo entre los
  servidores.
- La contraseña viaja como `char[]` y se borra después de la llamada. No pasa por ningún
  `toString()`, registro ni excepción.
- `GameServerApi` no tiene `ranking()`: el ranking de la API Website devuelve como máximo
  100 personajes ordenados por resets, sin guilds ni PK. No alcanza para la página.

### 2.3 `accounts`: el caso de uso de registro

```java
// accounts/application/RegisterAccount.java
@Service
public class RegisterAccount {

  public RegistrationResult handle(RegistrationCommand command) {
    // 1. Feature flag (SiteApi)            -> RegistrationDisabledException
    // 2. Idempotencia: ¿ya respondimos?    -> devuelve la respuesta guardada
    // 3. Límite por IP y por loginName     -> RateLimitedException
    // 4. Turnstile                         -> HumanVerificationFailedException
    // 5. Contraseña filtrada (HIBP)        -> PasswordCompromisedException
    // 6. Alta en el juego                  -> LoginNameTakenException | GameServerUnavailableException
    // 7. Guarda el resultado bajo la clave de idempotencia y publica AccountRegistered
  }
}
```

El orden importa: lo barato y lo que no revela nada va primero; la llamada al juego, que es
la que revela si un nombre existe, va al final y después de Turnstile.

`AccountRegistered` es un evento de aplicación (sin datos personales: solo la hora). Lo
escucha un contador de Micrometer. Es el único evento entre módulos del sistema.

Las sugerencias de `login-name-taken` las genera `LoginNameSuggester` (`accounts/domain`):
tres variantes del nombre pedido que respetan el patrón y el largo. No se consulta si están
libres, para no convertir el error en un oráculo.

---

## 3. Reglas de ArchUnit, listas para copiar

```java
// test/.../architecture/ArchitectureRulesTest.java
@AnalyzeClasses(packages = "com.mudynasty.web", importOptions = ImportOption.DoNotIncludeTests.class)
class ArchitectureRulesTest {

  private static final String DOMAIN = "..domain..";
  private static final String APPLICATION = "..application..";
  private static final String INFRASTRUCTURE = "..infrastructure..";
  private static final String WEB = "..infrastructure.web..";

  @ArchTest
  static final ArchRule domain_is_plain_java =
      noClasses().that().resideInAPackage(DOMAIN)
          .should().dependOnClassesThat().resideInAnyPackage(
              "org.springframework..", "jakarta..", "com.fasterxml..", "tools.jackson..",
              "java.sql..", APPLICATION, INFRASTRUCTURE);

  @ArchTest
  static final ArchRule application_does_not_know_adapters =
      noClasses().that().resideInAPackage(APPLICATION)
          .should().dependOnClassesThat().resideInAnyPackage(
              INFRASTRUCTURE, "org.springframework.web..", "org.springframework.http..",
              "org.springframework.jdbc..", "jakarta.servlet..");

  @ArchTest
  static final ArchRule controllers_only_talk_to_application =
      classes().that().areAnnotatedWith(RestController.class)
          .should().resideInAPackage(WEB)
          .andShould().onlyDependOnClassesThat().resideInAnyPackage(
              WEB, APPLICATION, DOMAIN, "com.mudynasty.web.shared..",
              "java..", "org.springframework..", "jakarta.validation..", "io.swagger.v3.oas.annotations..");

  @ArchTest
  static final ArchRule web_adapters_do_not_use_other_adapters =
      noClasses().that().resideInAPackage(WEB)
          .should().dependOnClassesThat().resideInAnyPackage(
              "..infrastructure.persistence..", "..infrastructure.client..", "..infrastructure.cache..");

  @ArchTest
  static final ArchRule http_clients_live_in_client_adapters =
      noClasses().that().resideOutsideOfPackage("..infrastructure.client..")
          .should().dependOnClassesThat().haveFullyQualifiedName("org.springframework.web.client.RestClient");

  @ArchTest
  static final ArchRule only_gameserver_knows_the_game_api =
      noClasses().that().resideOutsideOfPackage("com.mudynasty.web.gameserver..")
          .should().dependOnClassesThat().resideInAPackage("com.mudynasty.web.gameserver.infrastructure..");

  @ArchTest
  static final ArchRule jdbc_only_in_persistence_adapters =
      noClasses().that().resideOutsideOfPackage("..infrastructure.persistence..")
          .should().dependOnClassesThat().resideInAnyPackage("org.springframework.jdbc..", "java.sql..", "javax.sql..");

  @ArchTest
  static final ArchRule no_jpa_anywhere =
      noClasses().should().dependOnClassesThat().resideInAnyPackage("jakarta.persistence..", "org.hibernate..");

  @ArchTest
  static final ArchRule no_field_injection =
      noFields().should().beAnnotatedWith(Autowired.class)
          .because("dependencies come through the constructor");

  @ArchTest
  static final ArchRule no_legacy_date_types =
      noClasses().should().dependOnClassesThat().haveFullyQualifiedName("java.util.Date")
          .orShould().dependOnClassesThat().haveFullyQualifiedName("java.util.Calendar")
          .orShould().dependOnClassesThat().haveFullyQualifiedName("java.text.SimpleDateFormat");

  @ArchTest
  static final ArchRule time_comes_from_the_clock =
      noClasses().that().resideInAnyPackage(DOMAIN, APPLICATION)
          .should().callMethod(Instant.class, "now")
          .orShould().callMethod(LocalDateTime.class, "now")
          .because("inject java.time.Clock so tests control the time");

  @ArchTest
  static final ArchRule ports_are_interfaces =
      classes().that().haveSimpleNameEndingWith("Port").should().beInterfaces()
          .andShould().resideInAPackage(APPLICATION);

  @ArchTest
  static final ArchRule controllers_are_named_and_hidden =
      classes().that().areAnnotatedWith(RestController.class)
          .should().haveSimpleNameEndingWith("Controller").andShould().bePackagePrivate();

  @ArchTest
  static final ArchRule api_dtos_are_records =
      classes().that().resideInAPackage(WEB)
          .and().haveSimpleNameEndingWith("Response").or().haveSimpleNameEndingWith("Request")
          .should().beRecords();

  @ArchTest
  static final ArchRule adapters_are_hidden =
      classes().that().resideInAPackage(INFRASTRUCTURE).and().areNotInterfaces()
          .should().bePackagePrivate();

  @ArchTest
  static final ArchRule no_utility_dumping_grounds =
      noClasses().should().haveSimpleNameEndingWith("Utils")
          .orShould().haveSimpleNameEndingWith("Helper")
          .orShould().haveSimpleNameEndingWith("Manager");

  @ArchTest
  static final ArchRule no_standard_streams_or_generic_exceptions =
      noClasses().should(ACCESS_STANDARD_STREAMS).orShould(THROW_GENERIC_EXCEPTIONS);
}
```

Ajuste sobre la regla «solo `gameserver` usa `RestClient`»: `accounts` también necesita
HTTP (Turnstile y HIBP). Por eso la regla quedó en dos: `RestClient` solo dentro de
`infrastructure.client` de cualquier módulo, y **solo `gameserver` conoce la API del juego**
(nadie más toca sus adaptadores ni sus propiedades `mu.gameserver.*`).

W1b verifica la sintaxis contra la versión instalada de ArchUnit y deja, igual que el front
(`02-frontend.md` §1.3), una prueba con clases de ejemplo que viola cada regla, para saber
que las reglas muerden.

---

## 4. Errores: ProblemDetail

Un solo `@RestControllerAdvice` en `shared` (`ApiExceptionHandler`) arma todas las
respuestas de error. Los módulos lanzan excepciones del dominio; ninguno arma un
`ResponseEntity` de error.

```java
// shared/problem/ApiProblemException.java
public abstract class ApiProblemException extends RuntimeException {
  public abstract ProblemCode code();
  public Map<String, Object> extensions() { return Map.of(); }
  public Optional<Duration> retryAfter() { return Optional.empty(); }
}
```

`ProblemCode` es un `enum` con el `code` del contrato, el estado HTTP y la clave del título.
Los textos (`title`, `detail`) están en `messages_es.properties`.

| Excepción | Módulo | `code` | Estado | Extras |
| --- | --- | --- | --- | --- |
| `MethodArgumentNotValidException`, `HandlerMethodValidationException`, `ConstraintViolationException`, `MethodArgumentTypeMismatchException`, `HttpMessageNotReadableException` | Spring | `validation` | 400 | `errors[]` (`field`, `code`, `message`) |
| `ResourceNotFoundException`, `NoResourceFoundException` | `shared` | `not-found` | 404 | — |
| `LoginNameTakenException` | `accounts` | `login-name-taken` | 409 | `suggestions[]` |
| `PasswordCompromisedException` | `accounts` | `password-compromised` | 422 | — |
| `HumanVerificationFailedException` | `accounts` | `turnstile-failed` | 422 | — |
| `RateLimitedException` | `accounts` | `rate-limited` | 429 | `Retry-After` |
| `RegistrationDisabledException` | `accounts` | `registration-disabled` | 503 | — |
| `GameServerUnavailableException` | `gameserver` | `game-server-unavailable` | 503 | `Retry-After: 60` |
| `DependencyUnavailableException`, `DataAccessException` | `shared` | `unavailable` | 503 | `Retry-After: 30` |
| `HttpRequestMethodNotSupportedException`, `HttpMediaTypeNotSupportedException` | Spring | `validation` | 405 / 415 | — |
| Cualquier otra | — | `unexpected` | 500 | — |

Reglas:

- `Content-Type: application/problem+json` y `Cache-Control: no-store` siempre.
- `traceId` sale del `Span` actual de OpenTelemetry; `instance`, de la ruta del pedido.
- `type` es `${mu.problem-base-uri}/<code>`.
- Los códigos de Bean Validation se traducen a los del contrato en un solo lugar
  (`ValidationCodes`): `NotNull`/`NotBlank` → `required`, `Size` → `min-length` o
  `max-length`, `Pattern` → `pattern`, `Email` → `format`, `Min`/`Max` → `range`,
  `AssertTrue` → `must-be-true`.
- Un 5xx se registra con traza de pila en el log; al cliente no le llega nada interno.
  `server.error.include-*` queda en `never`.
- El estado en vivo es la excepción a «falla → error»: si OpenMU no responde y no hay un
  valor guardado, `getServerStatus` responde 200 con `state: offline` (§5.2).

---

## 5. Caché, límites e idempotencia

### 5.1 Caché

Caffeine en proceso (ADR 0020). Una instancia, sin Redis: el sitio corre en un solo nodo y
la caché se reconstruye en segundos.

| Caché | Clave | TTL | Tamaño | Sirve el último valor bueno |
| --- | --- | --- | --- | --- |
| `server-status` | — | 15 s | 1 | Sí, hasta 5 min |
| `upcoming-events` | — | 60 s | 1 | Sí, hasta 30 min |
| `ranking-characters`, `ranking-guilds`, `ranking-pk` | — | 5 min | 1 foto cada una | Sí, hasta 1 h |
| `online-players` | — | 30 s | 1 | No (pasa a `onlineKnown=false`) |
| `content` | — | Hasta que cambie un archivo; se revisa cada 60 s | 1 índice | Sí |
| `hibp-range` | Prefijo de 5 caracteres | 24 h | 10 000 | No |
| `idempotency` | `Idempotency-Key` | 24 h | 50 000 | — |

`shared/cache/StaleFallbackCache<T>` es la única implementación del patrón «último valor
bueno»: guarda el valor con su hora, lo refresca al vencer y, si la fuente falla, devuelve
el anterior mientras no pase el máximo. Un solo hilo refresca; los demás reciben el valor
anterior (no hay estampida contra el juego). Lo que vive en la configuración (`site`) no se
cachea: ya está en memoria.

No se usa `@Cacheable`: el valor cacheado es parte del modelo (la foto del ranking lleva su
`takenAt`, que es el `updatedAt` del contrato) y tiene que verse en el código.

### 5.2 Estado degradado

| Situación | Respuesta |
| --- | --- |
| OpenMU responde | Estado real |
| OpenMU falla y hay un valor de menos de 5 min | El valor guardado, con su `updatedAt` |
| OpenMU falla y no hay valor | `state: offline`, `playersOnline: 0` |
| `mu.server.maintenance: true` en la configuración | `state: maintenance`, sin consultar a OpenMU |
| Antes de la apertura (`phase = pre-launch`) | `state: offline` sin consultar; la portada no muestra el estado en ese modo |

### 5.3 Límite de pedidos

Bucket4j en memoria, solo en `POST /api/accounts`:

| Balde | Clave | Límite |
| --- | --- | --- |
| Por IP | IP del cliente | 5 intentos cada 10 min, ráfaga de 3 |
| Por nombre | `loginName` en minúsculas | 3 intentos cada 10 min |
| Global | — | 60 altas por minuto (freno de emergencia) |

- La IP sale de `X-Forwarded-For` **solo** si el pedido viene del proxy de confianza
  (`server.forward-headers-strategy: native` y `mu.ratelimit.trusted-proxies`). Si no, se
  usa la IP de la conexión.
- Los baldes viven en un mapa de Caffeine con vencimiento, para que no crezca sin límite.
- Al rechazar: 429, `Retry-After` con los segundos hasta la próxima ficha.
- Las lecturas no tienen límite en la aplicación: están cacheadas y nginx aplica un
  `limit_req` general por IP (`06-seguridad.md`).

### 5.4 Idempotencia

`Idempotency-Key` (UUID) es obligatoria en `createAccount`.

1. Se calcula la huella del pedido: SHA-256 de `loginName` + `email`. La contraseña no
   entra en la huella ni se guarda.
2. Si la clave existe con la misma huella, se devuelve la respuesta guardada (estado y
   cuerpo), sin volver a llamar al juego.
3. Si existe con otra huella: 400 `validation` sobre el campo `Idempotency-Key`.
4. Si existe y sigue en curso (dos envíos a la vez): el segundo espera al primero.
5. Solo se guardan los resultados definitivos (201 y 409). Un 503 no se guarda: reintentar
   tiene que poder funcionar.

El almacén es en memoria y se pierde al reiniciar. Es aceptable: protege del doble clic y
del reintento de red, no es un registro contable. Si el juego ya creó la cuenta y el
reintento llega después de un reinicio, responde 409 `login-name-taken`, que es verdad.

---

## 6. Configuración tipada

Todo lo que cambia sin tocar código vive en `application.yaml` bajo `mu.*`, enlazado a
`record` con `@ConfigurationProperties` y `@Validated`. Si falta un valor obligatorio o es
inválido, la aplicación no arranca. Los secretos no están en el YAML: llegan como archivos
(Docker secrets) por `spring.config.import: configtree:/run/secrets/`.

```yaml
mu:
  problem-base-uri: https://mudynasty.example/problems
  public-origin: https://mudynasty.example        # para la verificación de Origin
  time-zone: America/Argentina/Buenos_Aires

  launch:
    opens-at: 2027-01-16T00:00:00Z
    confirmed: false

  server:
    maintenance: false
    tagline: Un MU de Season 6 con refinamiento propio y sin resets.

  community:
    discord-url: https://discord.gg/ejemplo
    discord-members:            # vacío = no se conoce
    whatsapp-channel-url: https://whatsapp.com/channel/ejemplo

  announcement:                 # después de la apertura; antes, el aviso es el de la apertura
    id:
    kind: info                  # info | maintenance | event
    text:
    link: { label: , href: }

  features:
    registration: false         # apagado hasta tener la API key (W3c)
    launcher: false

  facts:                        # franja de la portada, en orden
    - { key: version, label: Versión, value: Season 6 Ep. 3 }
    - { key: experience, label: Experiencia, value: 500% }
    - { key: master-experience, label: Exp. master, value: 20% }
    - { key: drop, label: Drop, value: 70% }
    - { key: max-level, label: Nivel máximo, value: "400" }
  facts-show-players-online: true   # agrega «En línea» cuando phase = live

  info:
    version: { season: 6, episode: 3, label: Season 6 Ep. 3 }
    rates:
      - { key: experience, label: Experiencia, value: 500%, note: }
      - { key: resets, label: Resets, value: Sin resets, note: El progreso es por nivel y nivel master. }
    classes:
      - { family: dk, name: Dark Knight, evolutions: [Blade Knight, Blade Master] }
    maps: [Lorencia, Noria, Devias]
    commands:
      - { command: /post, usage: "/post <mensaje>", description: Manda un mensaje a todo el servidor., cost: }

  downloads:
    client:
      { name: Cliente completo, version: 1.0.0, released-at: 2027-01-10T00:00:00Z,
        size-bytes: 1932735283, url: https://mega.nz/file/ejemplo, host: MEGA, sha256: 9f86…0a08 }
    patch:                      # vacío = no hay parche
    launcher:
    requirements:
      minimum: { os: Windows 10 de 64 bits, cpu: Dual core de 2 GHz, ram: 4 GB, gpu: Compatible con OpenGL 3.3, storage: 4 GB }
      recommended: { os: Windows 11, cpu: Quad core de 3 GHz, ram: 8 GB, gpu: GeForce GTX 1050 o similar, storage: 6 GB en SSD }
    manifest-path: /config/client-manifest.json   # lo genera el proyecto del launcher

  events:
    catalog:                    # id de OpenMU -> cómo se muestra
      - { game-id: 95E68C14-AD87-4B3C-AF46-45B8F1C3BC2A, id: blood-castle, name: Blood Castle,
          kind: mini-game, description: "…", duration-minutes: 20 }
    hide-unknown: true          # los eventos que no están en el catálogo no se publican

  content:
    root: /content              # web/content montado de solo lectura

  ranking:
    max-entries: 10000
    refresh: 5m

  gameserver:
    base-url: http://openmu-startup:8080/api/website
    api-key: ${OPENMU_WEBSITE_API_KEY}       # secreto
    connect-timeout: 1s
    read-timeout: 2s
    register-timeout: 5s
    mucontrol-base-url:         # vacío = no se sabe quién está en línea

  turnstile:
    site-key: 1x00000000000000000000AA
    secret-key: ${TURNSTILE_SECRET_KEY}      # secreto
    verify-url: https://challenges.cloudflare.com/turnstile/v0/siteverify
    timeout: 3s

  hibp:
    enabled: true
    range-url: https://api.pwnedpasswords.com/range/
    timeout: 2s
    fail-open: true             # si HIBP no responde, el alta sigue (y se cuenta en una métrica)

  ratelimit:
    trusted-proxies: [172.28.0.0/16]
    per-ip: { capacity: 3, refill: 5, period: 10m }
    per-login-name: { capacity: 3, refill: 3, period: 10m }
    global: { capacity: 60, refill: 60, period: 1m }
```

Reglas:

- Un `record` de propiedades por módulo (`SiteProperties`, `GameServerProperties`,
  `RegistrationProperties`…), en `infrastructure` del módulo dueño. Nadie lee
  `Environment` ni usa `@Value`.
- `site` valida al arrancar lo que el contrato exige: de 4 a 6 `facts`, URL `https`,
  `sha256` de 64 hexadecimales, versiones `x.y.z`.
- Cambiar un valor es editar el YAML montado y reiniciar el contenedor (segundos). No hay
  recarga en caliente: es una pieza menos y el sitio tolera el reinicio.
- La fase (`pre-launch` o `live`) no se configura: la calcula `LaunchClock` (`site/domain`)
  comparando `opens-at` con el `Clock`.

---

## 7. Integración con el juego

### 7.1 API Website de OpenMU (ADR 0022)

OpenMU trae una API pensada para sitios web (`/api/website`, `WebsiteController`), con API
keys de rol **WebManager** y un permiso por función. La web usa una key que solo tiene
`website_status`, `website_register` y `website_events`. Con esa key no se puede banear,
dar items ni leer cuentas: es el «token de alcance mínimo» que pedía el plan (§3.4), sin
cambiar una línea de MuControl ni de OpenMU.

| Uso | Pedido | Respuesta de OpenMU | Qué hace `gameserver` |
| --- | --- | --- | --- |
| Estado | `GET /api/website/status` | `{ players, servers: [{ id, name, isOnline, players, maximumPlayers }] }` | Suma y reduce a `GameServerSnapshot` |
| Eventos | `GET /api/website/events` | `[{ serverId, serverName, events: [{ id, name, nextStartUtc }] }]` | Por evento, el inicio más próximo |
| Alta | `POST /api/website/accounts` con `{ loginName, password, eMail }` | 201, 409 o 400 | `CREATED`, `LOGIN_NAME_TAKEN`, `REJECTED` |

- Cabecera `X-Api-Key`. El cliente la agrega en un interceptor del `RestClient`; nunca se
  registra.
- OpenMU valida menos que la web (acepta nombres de 3 caracteres y contraseñas de 3). Las
  reglas de la web son las del contrato y se aplican antes de llamar.
- Un 400 de OpenMU después de pasar la validación propia es un defecto de la integración:
  se registra como error y el usuario recibe `game-server-unavailable`.
- Un 401 o 403 de OpenMU (key revocada o sin permiso) se trata igual y dispara una alerta.

```java
// gameserver/infrastructure/client/OpenMuWebsiteClient.java
@HttpExchange(accept = MediaType.APPLICATION_JSON_VALUE)
interface OpenMuWebsiteClient {

  @GetExchange("/status")
  WebsiteServerStatus status();

  @GetExchange("/events")
  List<WebsiteServerEvents> events();

  @PostExchange("/accounts")
  ResponseEntity<Void> register(@RequestBody WebsiteAccountRegistration registration);
}
```

Puntos que no cubre la API Website:

| Falta | Decisión |
| --- | --- |
| Quién está en línea, por personaje | `MuControlOnlinePlayersClient` llama a `GET /api/v1/players/online` de MuControl por la red interna y se queda **solo con `characterName`**; el resto de la respuesta (incluye nombres de cuenta) se descarta al deserializar. Si `mucontrol-base-url` está vacío o falla, `onlineKnown=false` |
| Horarios diarios de cada evento (`timesOfDay`) | Punto abierto de W3b. Opciones: una vista `web.event_timetable` sobre `config."PlugInConfiguration"` o el horario en `mu.events.catalog`. Mientras tanto, `timesOfDay: []`, que el contrato admite |

### 7.2 Resiliencia

| Medida | Dónde | Valor |
| --- | --- | --- |
| Tiempos de espera | `RestClient` de cada adaptador (`JdkClientHttpRequestFactory`) | Conexión 1 s; lectura 2 s; alta 5 s; Turnstile 3 s; HIBP 2 s |
| Reintentos | Solo lecturas (`status`, `events`, HIBP) | Uno, a los 200 ms, ante error de red o 5xx. **El alta no se reintenta nunca** |
| Cortacircuitos | `gameserver`, uno para las lecturas | Se abre con 5 fallos seguidos, 30 s abierto, una prueba para cerrar |
| Último valor bueno | §5.1 | Estado y eventos |
| Límite de concurrencia | Alta de cuentas | 10 llamadas simultáneas al juego |
| Base de datos | HikariCP | 4 conexiones, `connection-timeout` 2 s, `statement_timeout` 3 s en el rol |

Los reintentos y el límite de concurrencia usan las anotaciones de resiliencia de Spring
Framework 7 (`@Retryable`, `@ConcurrencyLimit`). El cortacircuitos es una clase chica de
`shared/resilience` (cerrado, abierto, medio abierto) con sus pruebas: no justifica otra
dependencia. Si W1b encuentra que Resilience4j ya da soporte estable a Boot 4, puede
proponerlo con un ADR.

Con hilos virtuales (`spring.threads.virtual.enabled: true`) una llamada lenta al juego no
ocupa un hilo de plataforma. Los límites de arriba son los que protegen a OpenMU.

### 7.3 Vistas SQL de solo lectura (ADR 0019)

Tres roles:

| Rol | Puede | Lo usa |
| --- | --- | --- |
| Dueño de la base de OpenMU | Todo | Una sola vez: crea los roles y da los `GRANT` iniciales |
| `web_owner` | Es dueño del esquema `web`; `SELECT` sobre las tablas que leen las vistas | Flyway, en un paso aparte del despliegue (`./gradlew flywayMigrate` o un contenedor de un solo uso) |
| `web_readonly` | `SELECT` sobre las tres vistas públicas | La aplicación |

La aplicación **no ejecuta Flyway al arrancar** (`spring.flyway.enabled: false`) y no tiene
la credencial de `web_owner`.

`resources/db/views/R__001_roles.sql` lo corre a mano el administrador de la base (está
versionado para que quede documentado):

```sql
CREATE ROLE web_owner LOGIN PASSWORD :'web_owner_password';
CREATE ROLE web_readonly LOGIN PASSWORD :'web_readonly_password';
ALTER ROLE web_readonly SET statement_timeout = '3s';
ALTER ROLE web_readonly SET default_transaction_read_only = on;

CREATE SCHEMA IF NOT EXISTS web AUTHORIZATION web_owner;

GRANT USAGE ON SCHEMA data, config, guild TO web_owner;
GRANT SELECT ON data."Character", data."Account", data."StatAttribute" TO web_owner;
GRANT SELECT ON config."CharacterClass" TO web_owner;
GRANT SELECT ON guild."Guild", guild."GuildMember" TO web_owner;

GRANT USAGE ON SCHEMA web TO web_readonly;
```

`V1__ranking_views.sql` (lo aplica Flyway como `web_owner`):

```sql
-- Base privada: una fila por personaje que puede aparecer en un ranking.
CREATE VIEW web.character_progress AS
SELECT c."Id"                              AS character_id,
       c."Name"                            AS name,
       cc."Number"                         AS class_number,
       COALESCE(lv."Value", 1)::int        AS level,
       COALESCE(ml."Value", 0)::int        AS master_level,
       c."Experience" + c."MasterExperience" AS experience,
       c."CreateDate"                      AS created_at,
       c."PlayerKillCount"                 AS kills,
       c."State"                           AS hero_state,
       gm."GuildId"                        AS guild_id,
       gm."Status"                         AS guild_position
  FROM data."Character" c
  JOIN data."Account" a            ON a."Id" = c."AccountId"
  JOIN config."CharacterClass" cc  ON cc."Id" = c."CharacterClassId"
  LEFT JOIN data."StatAttribute" lv
         ON lv."CharacterId" = c."Id"
        AND lv."DefinitionId" = '560931ad-0901-4342-b7f4-fd2e2fcc0563'   -- Level
  LEFT JOIN data."StatAttribute" ml
         ON ml."CharacterId" = c."Id"
        AND ml."DefinitionId" = '70cd8c10-391a-4c51-9aa4-a854600e3a9f'   -- MasterLevel
  LEFT JOIN guild."GuildMember" gm ON gm."Id" = c."Id"
 WHERE NOT a."IsBot"
   AND NOT a."IsTemplate"
   AND a."State" = 0                 -- Normal: sin GM ni baneados
   AND c."CharacterStatus" = 0;      -- Normal

CREATE VIEW web.ranking_characters AS
SELECT p.name, p.class_number, p.level, p.master_level, p.experience, p.created_at,
       g."Name"                 AS guild_name,
       encode(g."Logo", 'hex')  AS guild_logo
  FROM web.character_progress p
  LEFT JOIN guild."Guild" g ON g."Id" = p.guild_id
 ORDER BY (p.level + p.master_level) DESC, p.experience DESC, p.created_at ASC;

CREATE VIEW web.ranking_guilds AS
SELECT g."Name"                              AS name,
       encode(g."Logo", 'hex')               AS logo,
       max(p.name) FILTER (WHERE p.guild_position = 2) AS master_name,   -- GuildMaster
       count(*)::int                         AS members,
       sum(p.level + p.master_level)::int    AS score,
       min(p.created_at)                     AS oldest_member_at
  FROM guild."Guild" g
  JOIN web.character_progress p ON p.guild_id = g."Id"
 GROUP BY g."Id", g."Name", g."Logo"
 ORDER BY score DESC, members DESC, oldest_member_at ASC;

CREATE VIEW web.ranking_pk AS
SELECT p.name, p.class_number, p.level, p.master_level, p.kills, p.hero_state,
       g."Name"                 AS guild_name,
       encode(g."Logo", 'hex')  AS guild_logo
  FROM web.character_progress p
  LEFT JOIN guild."Guild" g ON g."Id" = p.guild_id
 WHERE p.kills > 0 OR p.hero_state IN (1, 2, 4, 5, 6);

GRANT SELECT ON web.ranking_characters, web.ranking_guilds, web.ranking_pk TO web_readonly;
-- web.character_progress no se concede: expone ids internos.
```

Notas:

- Las vistas corren con los permisos de su dueño (`web_owner`), así que `web_readonly` no
  necesita ningún permiso sobre las tablas del juego. Aunque la aplicación quede
  comprometida, no puede leer contraseñas, emails ni cuentas.
- Las vistas **no exponen** `AccountId`, `LoginName`, `EMail` ni ids de personaje.
- `hero_state` es el `HeroState` de OpenMU: 0 New, 1 Hero, 2 LightHero, 3 Normal,
  4 PlayerKillWarning, 5 PlayerKiller1stStage, 6 PlayerKiller2ndStage. El dominio lo traduce
  a `PkState` del contrato (`hero`, `light-hero`, `commoner`, `warning`, `killer-1`,
  `killer-2`; 0 y 3 son `commoner`).
- `guild_logo` son 64 hexadecimales (32 bytes, un nibble por píxel), que es el formato
  `GuildLogo` del contrato. Si viene nulo o con otro largo, el dominio devuelve 64 ceros.
- OpenMU guarda al persistir, no en cada cambio: el ranking puede atrasar unos minutos
  respecto del juego. Se suma a los 5 minutos de caché y se dice en la página.
- Los nombres de tablas y columnas son los del modelo de EF Core de OpenMU. Una
  actualización de OpenMU puede cambiarlos: la prueba de integración de W3a corre contra una
  base creada con las migraciones reales de OpenMU, para enterarse antes que el sitio.
- El costo de las tres consultas se mide en W3a con `EXPLAIN ANALYZE` sobre una base con
  10 000 personajes. Si pasa de 200 ms, se discute una vista materializada con el usuario
  (implica escribir en la base, aunque sea en el esquema `web`).

---

## 8. Contenido

`content` lee `mu.content.root` (el directorio `web/content/` montado de solo lectura).

| Fuente | Formato | Sale por |
| --- | --- | --- |
| `noticias/<fecha>-<slug>.md` | Encabezado YAML (`title`, `slug`, `date`, `category`, `cover`, `excerpt`, `featured`, `cta`) + Markdown | `listNews`, `getNewsArticle` |
| `paginas/<slug>.md` | Encabezado (`title`, `updated`) + Markdown | `getContentPage` |
| `faq.yaml` | Lista de `id`, `topic`, `question`, `answer` (Markdown), `featured` | `listFaq` |

- `ContentIndex` (`content/domain`) es la foto inmutable de todo el contenido ya
  convertido. Se arma al arrancar y se rearma cuando cambia la fecha de algún archivo.
- Un archivo con el encabezado inválido **no** tumba el sitio: se registra un error, se
  excluye y la métrica `mu.content.invalid` sube. En la CI, una prueba valida todo
  `web/content/` y ahí sí falla.
- Las noticias con `date` futura no se publican hasta esa hora.
- `MarkdownRendererPort` → `CommonMarkRenderer`: `commonmark-java` con las extensiones de
  tablas e ids de títulos, más dos extensiones propias (`[[item:…]]` y los avisos
  `> [!NOTE]`), y al final OWASP Java HTML Sanitizer con la lista de `04-contrato.md` §6. El
  saneado es el último paso y es obligatorio: el contenido es de confianza hoy, pero el
  control no depende de eso.
- `readingMinutes` = palabras / 200, mínimo 1. `related` = las tres notas más recientes de
  la misma categoría.
- Prueba de paridad: la salida del back para cada archivo de `web/content/` se compara con
  las instantáneas que dejó el mock de la Etapa A (`04-contrato.md` §6).

---

## 9. Seguridad de la aplicación

El detalle y el porqué están en `06-seguridad.md`. Acá está la cadena de filtros.

```java
// shared/security/SecurityConfiguration.java
@Configuration
@EnableWebSecurity
class SecurityConfiguration {

  @Bean
  SecurityFilterChain api(HttpSecurity http, FetchMetadataFilter fetchMetadata, OriginFilter origin)
      throws Exception {
    return http
        .securityMatcher("/api/**")
        .sessionManagement(s -> s.sessionCreationPolicy(SessionCreationPolicy.STATELESS))
        .requestCache(RequestCacheConfigurer::disable)
        .securityContext(SecurityContextConfigurer::disable)
        .csrf(CsrfConfigurer::disable)      // sin cookies no hay nada que falsificar; ver 06 §6
        .cors(CorsConfigurer::disable)      // mismo origen: no se emite ningún encabezado CORS
        .formLogin(FormLoginConfigurer::disable)
        .httpBasic(HttpBasicConfigurer::disable)
        .logout(LogoutConfigurer::disable)
        .anonymous(Customizer.withDefaults())
        .addFilterBefore(fetchMetadata, AuthorizationFilter.class)
        .addFilterBefore(origin, AuthorizationFilter.class)
        .authorizeHttpRequests(a -> a
            .requestMatchers(HttpMethod.GET, "/api/**").permitAll()
            .requestMatchers(HttpMethod.POST, "/api/accounts").permitAll()
            .anyRequest().denyAll())
        .headers(h -> h
            .contentSecurityPolicy(c -> c.policyDirectives("default-src 'none'; frame-ancestors 'none'"))
            .frameOptions(FrameOptionsConfig::deny)
            .contentTypeOptions(Customizer.withDefaults())
            .referrerPolicy(r -> r.policy(ReferrerPolicy.NO_REFERRER))
            .crossOriginResourcePolicy(c -> c.policy(CrossOriginResourcePolicy.SAME_ORIGIN)))
        .build();
  }

  @Bean
  @Order(Ordered.LOWEST_PRECEDENCE)
  SecurityFilterChain everythingElse(HttpSecurity http) throws Exception {
    return http.authorizeHttpRequests(a -> a.anyRequest().denyAll()).build();
  }
}
```

| Filtro | Regla |
| --- | --- |
| `FetchMetadataFilter` | Rechaza con 403 un pedido a `/api/**` con `Sec-Fetch-Site: cross-site`. Deja pasar `same-origin`, `same-site`, `none` y la ausencia del encabezado (el SSR y el launcher no lo mandan) |
| `OriginFilter` | En métodos no seguros, `Origin` tiene que ser `mu.public-origin`. Sin `Origin` en un `POST`, 403 |
| Tipo de contenido | `POST /api/accounts` solo consume `application/json`; otro tipo es 415 |
| Tamaño | `spring.servlet.multipart.enabled: false`; cuerpo máximo de 8 KB en Tomcat y en nginx |

- Actuator escucha en otro puerto (`management.server.port: 8081`), que no se publica.
  Expone `health`, `info` y `prometheus`. El `health` detallado no sale de la red interna.
- springdoc (`/v3/api-docs`) está activo solo con el perfil `contract`, que usa la prueba de
  contrato. En producción no hay Swagger UI.
- Jackson: `FAIL_ON_UNKNOWN_PROPERTIES` activado en los cuerpos de entrada (el contrato dice
  `additionalProperties: false`).
- `CreateAccountRequest` sobrescribe `toString()` para no imprimir la contraseña ni el
  token, y una regla de Semgrep prohíbe registrar ese tipo.

---

## 10. Observabilidad

| Señal | Con qué | Qué se ve |
| --- | --- | --- |
| Trazas | OpenTelemetry por OTLP a `http://otel-lgtm:4317` (el `docker-compose.monitoring.yml` que ya existe) | Un pedido de punta a punta: nginx → SSR → back → OpenMU o PostgreSQL |
| Métricas | Micrometer, exportadas por OTLP | Las de abajo, más JVM, HTTP y HikariCP |
| Logs | JSON estructurado (`logging.structured.format.console: ecs`), con `traceId` y `spanId` | Se correlacionan con la traza en Grafana |

Métricas propias:

| Métrica | Tipo | Etiquetas |
| --- | --- | --- |
| `mu.registration.attempts` | Contador | `outcome` (`created`, `taken`, `compromised`, `turnstile`, `rate_limited`, `unavailable`, `disabled`) |
| `mu.gameserver.calls` | Temporizador | `operation`, `outcome` |
| `mu.gameserver.circuit` | Indicador | `state` |
| `mu.cache.stale_served` | Contador | `cache` |
| `mu.ranking.snapshot.age` | Indicador | `ranking` |
| `mu.ranking.snapshot.load` | Temporizador | `ranking` |
| `mu.hibp.unavailable` | Contador | — |
| `mu.content.invalid` | Indicador | — |
| `mu.security.rejected` | Contador | `reason` (`fetch_metadata`, `origin`, `content_type`) |

Reglas de registro:

- Nunca se registran contraseñas, tokens de Turnstile, la API key, emails ni IP completas
  (la IP se trunca a /24 o /48).
- El nombre de usuario se registra solo en los eventos de seguridad del registro.
- El `traceId` que ve el usuario en un error es el mismo de la traza: con el «código de
  soporte» se encuentra el pedido.
- El SSR propaga `traceparent` hacia el back; el navegador no manda trazas.

El listado de eventos de seguridad y las alertas está en `06-seguridad.md`.

---

## 11. Pruebas del back (resumen)

La estrategia completa está en `07-calidad-y-pruebas.md`. Lo propio de esta arquitectura:

| Prueba | Qué cubre |
| --- | --- |
| Unitarias de `domain` | Orden y paginación del ranking, fase de apertura, sugerencias de nombre, traducción de estados. Sin Spring. Mutación con PIT |
| `@ApplicationModuleTest` por módulo | El módulo solo, con sus dependencias simuladas |
| Adaptadores HTTP | `OpenMuWebsiteClient`, Turnstile y HIBP contra WireMock: formas, tiempos de espera, 401, 5xx |
| Persistencia | Testcontainers con PostgreSQL y el esquema real de OpenMU; las vistas y los permisos de `web_readonly` (una prueba verifica que **no** puede leer `data."Account"`) |
| Contrato | springdoc con el perfil `contract` + `oasdiff` contra `web/api/openapi.yaml` |
| Arquitectura | `ModularityTests`, `ArchitectureRulesTest` |
| Abuso del registro | Ráfagas, repetidos, misma clave de idempotencia con otro cuerpo, cuerpo gigante, `Origin` ajeno, `Sec-Fetch-Site: cross-site` |
