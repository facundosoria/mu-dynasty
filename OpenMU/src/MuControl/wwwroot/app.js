import { createMapView, computeSpotBox, classifySpot } from "./livemap.js?v=20260730-15";

const STORAGE_KEYS = {
  apiBase: "mucontrol.apiBase",
  token: "mucontrol.token",
  reason: "mucontrol.reason",
  selectedPage: "mucontrol.selectedPage",
  selectedPlayer: "mucontrol.selectedPlayer",
  selectedItem: "mucontrol.selectedItem",
  selectedMonster: "mucontrol.selectedMonster",
  selectedAccount: "mucontrol.selectedAccount",
  selectedServer: "mucontrol.selectedServer",
  selectedLog: "mucontrol.selectedLog",
  activeTemplate: "mucontrol.activeTemplate",
  logFilters: "mucontrol.logFilters",
  mapView: "mucontrol.mapView",
  spotView: "mucontrol.spotView",
  spotMonster: "mucontrol.spotMonster",
  legacyBase: "mucontrol.legacyBase",
  legacyRoute: "mucontrol.legacyRoute"
};

const API = {
  health: "/api/v1/health",
  capabilities: "/api/v1/meta/capabilities",
  localSession: "/api/v1/session/local",
  players: "/api/v1/players/online",
  items: "/api/v1/catalog/items",
  monsters: "/api/v1/catalog/monsters",
  accounts: "/api/v1/accounts",
  logs: "/api/v1/logs",
  servers: "/api/v1/servers",
  serverCapacity: (serverId) => `/api/v1/servers/${serverId}/capacity`,
  events: "/api/v1/events",
  eventStart: (key) => `/api/v1/events/${encodeURIComponent(key)}/start`,
  experienceBoost: "/api/v1/events/experience-boost/start",
  dropRateBoost: "/api/v1/events/drop-rate-boost/start",
  eventEnabled: (key) => `/api/v1/events/${encodeURIComponent(key)}/enabled`,
  eventSchedule: (key) => `/api/v1/events/${encodeURIComponent(key)}/schedule`,
  plugins: "/api/v1/plugins",
  plugInConfiguration: (typeId) => `/api/v1/plugins/${encodeURIComponent(typeId)}/configuration`,
  plugInEnabled: (typeId) => `/api/v1/plugins/${encodeURIComponent(typeId)}/enabled`,
  audit: "/api/v1/audit",
  maps: "/api/v1/maps",
  spawnAreas: "/api/v1/maps/spawn-areas",
  mapTerrain: (serverId, mapNumber) => `/api/v1/maps/${serverId}/${mapNumber}/terrain`,
  mapObjects: (serverId, mapNumber) => `/api/v1/maps/${serverId}/${mapNumber}/objects`,
  mapSpawnAreas: (mapNumber) => `/api/v1/maps/${mapNumber}/spawn-areas`,
  deleteSpawnArea: (spawnAreaId) => `/api/v1/maps/spawn-areas/${spawnAreaId}/delete`,
  moveSpawnArea: (spawnAreaId) => `/api/v1/maps/spawn-areas/${spawnAreaId}/move`,
  clearMonsters: "/api/v1/maps/clear-monsters",
  removeMonster: "/api/v1/maps/remove-monster",
  characterStorage: (characterName, storage) => `/api/v1/characters/${encodeURIComponent(characterName)}/storage/${encodeURIComponent(storage)}`,
  itemPacks: "/api/v1/item-packs",
  deleteItemPack: (packId) => `/api/v1/item-packs/${packId}/delete`,
  actions: {
    dropItem: "/api/v1/actions/drop-item-near-player",
    giveMoney: "/api/v1/actions/give-money",
    summonMonster: "/api/v1/actions/summon-monster",
    teleport: "/api/v1/actions/teleport",
    broadcast: "/api/v1/actions/broadcast",
    disconnect: "/api/v1/actions/disconnect",
    addCharacterItem: "/api/v1/actions/add-character-item",
    removeCharacterItem: "/api/v1/actions/remove-character-item",
    applyItemPack: "/api/v1/actions/apply-item-pack"
  }
};

/** The monster quantity of each spot type, matching the server-side constants. */
const SPOT_QUANTITIES = { normal: 5, hot: 7 };

/** Socket element names, matching the server-side SocketSubOptionType enum values. */
const SOCKET_ELEMENT_NAMES = { 0: "Fire", 1: "Water", 2: "Ice", 3: "Wind", 4: "Lightning", 5: "Earth" };

const TEMPLATES = {
  broadcast: { title: "Broadcast", path: API.actions.broadcast, risk: "low" },
  "give-money": { title: "Give money", path: API.actions.giveMoney, risk: "medium" },
  "drop-item": { title: "Drop item near player", path: API.actions.dropItem, risk: "medium" },
  "summon-monster": { title: "Summon monster", path: API.actions.summonMonster, risk: "medium" },
  teleport: { title: "Teleport", path: API.actions.teleport, risk: "high", confirm: true },
  disconnect: { title: "Disconnect", path: API.actions.disconnect, risk: "high", confirm: true }
};

/** Configuration of the two custom rate-boost event forms on the Events page. */
const RATE_BOOST_CONFIGS = {
  experience: { formId: "experience-boost-form", previewKey: "experienceBoostPreview", path: API.experienceBoost, label: "Experience" },
  drop: { formId: "drop-boost-form", previewKey: "dropBoostPreview", path: API.dropRateBoost, label: "Drop rate" }
};

/** The port the all-in-one compose file publishes for the legacy admin panel. */
const LEGACY_DEFAULT_PORT = "8081";

/**
 * The legacy admin panel routes reachable from the "Panel viejo" page. The first group is what the
 * old panel still owns exclusively; the second one only duplicates pages MuControl already has, and
 * is kept for comparison while the remaining features are ported over.
 */
const LEGACY_ROUTES = [
  {
    group: "Only in the old panel",
    entries: [
      { label: "Items", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.Items.ItemDefinition/", hint: "Full item definitions" },
      { label: "Monsters", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.MonsterDefinition/", hint: "Stats, drops and attributes" },
      { label: "Skills", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.Skill/", hint: "Skill definitions" },
      { label: "Character classes", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.CharacterClass/", hint: "Classes and stat attributes" },
      { label: "Drop item groups", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.DropItemGroup/", hint: "Drop tables" },
      { label: "Game maps", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.GameMapDefinition/", hint: "Map definitions and spawns" },
      { label: "Mini games", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.MiniGameDefinition/", hint: "Blood Castle, Devil Square, …" },
      { label: "Warp list", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.WarpInfo/", hint: "Gate costs and levels" },
      { label: "Jewel mixes", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.JewelMix/", hint: "Chaos machine mixes" },
      { label: "Game clients", path: "edit-config-grid/MUnique.OpenMU.DataModel.Configuration.GameClientDefinition/", hint: "Supported client versions" },
      { label: "Merchant stores", path: "merchants/", hint: "NPC shop stock" },
      { label: "Map editor", path: "map-editor", hint: "Offline spawn editing" },
      { label: "System configuration", path: "edit-config/MUnique.OpenMU.DataModel.Configuration.SystemConfiguration/", hint: "Host-level settings" },
      { label: "Full configuration", path: "edit-config/MUnique.OpenMU.DataModel.Configuration.GameConfiguration/", hint: "Every collection at once" },
      { label: "Setup", path: "setup", hint: "Install and reinstall the data" },
      { label: "Configuration updates", path: "config-updates", hint: "Apply pending data updates" },
      { label: "Create game server", path: "create-game-server", hint: "New game server config" },
      { label: "Create connect server", path: "create-connect-server", hint: "New connect server config" },
      { label: "Admin users", path: "users", hint: "Admin panel logins" }
    ]
  },
  {
    group: "Already in MuControl",
    entries: [
      { label: "Home", path: "", hint: "Old panel start page" },
      { label: "Servers", path: "servers", hint: "See the Servers page" },
      { label: "Accounts", path: "accounts", hint: "See the Accounts page" },
      { label: "Online accounts", path: "logged-in", hint: "See the Players page" },
      { label: "Live map", path: "live-map", hint: "See the Live Map page" },
      { label: "Log files", path: "logfiles", hint: "See the Logs page" }
    ]
  }
];

const state = {
  apiBase: readStorage(STORAGE_KEYS.apiBase) || "",
  token: readStorage(STORAGE_KEYS.token) || "",
  reason: readStorage(STORAGE_KEYS.reason) || "",
  selectedPage: readStorage(STORAGE_KEYS.selectedPage) || "dashboard",
  selectedPlayer: readStorage(STORAGE_KEYS.selectedPlayer) || "",
  selectedItem: safeJson(readStorage(STORAGE_KEYS.selectedItem)),
  selectedMonster: safeJson(readStorage(STORAGE_KEYS.selectedMonster)),
  selectedAccount: safeJson(readStorage(STORAGE_KEYS.selectedAccount)),
  selectedServer: safeJson(readStorage(STORAGE_KEYS.selectedServer)),
  selectedLog: safeJson(readStorage(STORAGE_KEYS.selectedLog)),
  activeTemplate: readStorage(STORAGE_KEYS.activeTemplate) || "broadcast",
  logFilters: safeJson(readStorage(STORAGE_KEYS.logFilters)) || { severity: "", component: "", query: "", limit: 100 },
  health: null,
  capabilities: null,
  players: [],
  items: [],
  monsters: [],
  accounts: [],
  servers: [],
  events: [],
  selectedEvent: null,
  plugins: [],
  selectedPlugin: null,
  plugInConfiguration: null,
  logs: [],
  audit: [],
  maps: [],
  // The two map pages share the renderer but keep independent selections.
  map: {
    ...{ serverId: null, mapNumber: null, discriminator: null, refreshMs: 1000, highlight: "", teleportMode: false, toggles: { players: true, mobs: true, invasionMobs: true, npcs: true, names: false } },
    ...(safeJson(readStorage(STORAGE_KEYS.mapView)) || {}),
    snapshot: null,
    selectedObject: null,
    terrainKey: ""
  },
  spot: {
    ...{ serverId: null, mapNumber: null, discriminator: null, refreshMs: 2000, toggles: { players: true, mobs: true, invasionMobs: true, npcs: false, names: false, spotNormal: true, spotHot: true, spotOther: true } },
    ...(safeJson(readStorage(STORAGE_KEYS.spotView)) || {}),
    snapshot: null,
    selectedObject: null,
    terrainKey: "",
    spawnAreas: [],
    pendingSpot: null,
    lastPreview: null,
    interactionMode: "idle",
    armedMoveArea: null,
    pendingMove: null
  },
  spotMonsters: [],
  selectedSpotMonster: safeJson(readStorage(STORAGE_KEYS.spotMonster)),
  itemEditor: {
    characterName: "",
    storage: "Inventory",
    storageResponse: null,
    searchResults: [],
    selectedItem: null,
    selectedItemId: ""
  },
  itemPacks: {
    packs: [],
    selectedPack: null,
    draftEntries: []
  },
  legacy: {
    base: readStorage(STORAGE_KEYS.legacyBase) || "",
    route: readStorage(STORAGE_KEYS.legacyRoute) || "",
    currentUrl: "",
    loaded: false
  },
  loading: {
    health: false,
    capabilities: false,
    players: false,
    items: false,
    monsters: false,
    accounts: false,
    servers: false,
    events: false,
    plugins: false,
    plugInConfiguration: false,
    logs: false,
    audit: false,
    maps: false,
    spotMonsters: false,
    spawnAreas: false,
    characterStorage: false,
    itemEditorSearch: false,
    itemPacks: false
  },
  pendingActions: 0,
  confirmAction: null,
  lastPreview: null,
  localSession: false
};

const el = {};

// The map renderers and the snapshot timer of the Live Map / Spot Editor pages.
// They must be declared here, before boot() runs below, not next to their functions.
const mapViews = { livemap: null, spots: null };
let mapPollHandle = 0;
let mapPollInFlight = false;

const PAGE_TITLES = {
  dashboard: "Dashboard",
  players: "Players",
  accounts: "Accounts",
  world: "World Actions",
  livemap: "Live Map",
  spots: "Spot Editor",
  items: "Items",
  "item-editor": "Item Editor",
  "item-packs": "Item Packs",
  monsters: "Monsters",
  events: "Events",
  servers: "Servers",
  plugins: "Plugins",
  logs: "Logs",
  audit: "Audit",
  legacy: "Panel viejo",
  settings: "Settings"
};

const paletteCommands = [
  { id: "dashboard", label: "Dashboard", description: "Open the overview", action: () => setPage("dashboard") },
  { id: "players", label: "Players", description: "Inspect online players", action: () => setPage("players") },
  { id: "accounts", label: "Accounts", description: "Search and update accounts", action: () => setPage("accounts") },
  { id: "world", label: "World Actions", description: "Run runtime actions", action: () => setPage("world") },
  { id: "livemap", label: "Live Map", description: "Watch players and mobs on a map", action: () => setPage("livemap") },
  { id: "spots", label: "Spot Editor", description: "Place persistent monster spots", action: () => setPage("spots") },
  { id: "items", label: "Items", description: "Search the item catalog", action: () => setPage("items") },
  { id: "item-editor", label: "Item Editor", description: "Add or remove items in a character's inventory/vault", action: () => setPage("item-editor") },
  { id: "item-packs", label: "Item Packs", description: "Manage and apply saved item packs", action: () => setPage("item-packs") },
  { id: "monsters", label: "Monsters", description: "Search the monster catalog", action: () => setPage("monsters") },
  { id: "events", label: "Events", description: "Force-start mini games and invasions", action: () => setPage("events") },
  { id: "servers", label: "Servers", description: "Lifecycle, live player capacity, and status", action: () => setPage("servers") },
  { id: "plugins", label: "Plugins", description: "Enable, disable and configure any plugin", action: () => setPage("plugins") },
  { id: "logs", label: "Logs", description: "Review the live tail", action: () => setPage("logs") },
  { id: "audit", label: "Audit", description: "Review mutations", action: () => setPage("audit") },
  { id: "legacy", label: "Panel viejo", description: "Open the legacy admin panel features", action: () => setPage("legacy") },
  { id: "settings", label: "Settings", description: "Update base URL and token", action: () => setPage("settings") },
  { id: "refresh-all", label: "Refresh all", description: "Reload all datasets", action: () => refreshAll() },
  { id: "summon", label: "Summon monster", description: "Open the summon form", action: () => openTemplate("summon-monster") },
  { id: "drop-item", label: "Drop item", description: "Open the drop-item form", action: () => openTemplate("drop-item") },
  { id: "broadcast", label: "Broadcast", description: "Open the broadcast form", action: () => openTemplate("broadcast") },
  { id: "teleport", label: "Teleport", description: "Open the teleport form", action: () => openTemplate("teleport") },
  { id: "disconnect", label: "Disconnect", description: "Open the disconnect form", action: () => openTemplate("disconnect") }
];

boot().catch((error) => {
  console.error(error);
  showToast(error.message || "MuControl boot failed", "error");
});

async function boot() {
  cacheElements();
  bindEvents();
  initMapViews();
  syncStoredFields();
  setPage(state.selectedPage, { persist: false });
  setTemplate(state.activeTemplate, { persist: false });
  renderAll();
  await establishLocalSession();
  await refreshAll();
}

function cacheElements() {
  const ids = [
    "settings-api-base",
    "settings-token",
    "operator-reason",
    "request-preview",
    "header-preview",
    "item-request-preview",
    "monster-request-preview",
    "item-action-form",
    "monster-action-form",
    "players-list",
    "player-detail",
    "items-results",
    "item-detail",
    "character-storage-form",
    "character-storage-list",
    "item-editor-search",
    "item-editor-results",
    "item-editor-options",
    "item-editor-action-form",
    "item-editor-preview",
    "item-packs-list",
    "item-pack-detail",
    "item-pack-apply-form",
    "item-pack-draft-list",
    "item-pack-save-form",
    "monsters-results",
    "monster-detail",
    "accounts-search-form",
    "accounts-list",
    "account-detail",
    "account-create-form",
    "account-update-form",
    "account-preview",
    "servers-list",
    "server-detail",
    "server-preview",
    "server-action-form",
    "events-list",
    "event-detail",
    "event-preview",
    "event-action-form",
    "experience-boost-form",
    "experience-boost-preview",
    "drop-boost-form",
    "drop-boost-preview",
    "event-schedule-form",
    "event-schedule-preview",
    "plugins-list",
    "plugins-filter-form",
    "plugin-detail",
    "plugin-action-form",
    "plugin-config-form",
    "plugin-config-empty",
    "logs-filter-form",
    "logs-tail",
    "log-detail",
    "audit-list",
    "legacy-frame",
    "legacy-links",
    "legacy-base",
    "legacy-base-form",
    "legacy-open-tab",
    "legacy-settings-link",
    "livemap-canvas",
    "map-controls",
    "map-object-detail",
    "map-players-list",
    "spots-canvas",
    "spot-controls",
    "spot-monster-search",
    "spot-monster-list",
    "spot-monster-detail",
    "spot-create-form",
    "spot-existing-list",
    "spot-request-preview",
    "map-context-menu",
    "dashboard-players",
    "dashboard-audit",
    "palette-dialog",
    "palette-search",
    "palette-results",
    "confirm-dialog",
    "confirm-input",
    "toast-region",
    "world-form"
  ];

  for (const id of ids) {
    el[id.replace(/-([a-z])/g, (_, letter) => letter.toUpperCase())] = document.getElementById(id);
  }

  el.pageTitle = document.getElementById("page-title");
  el.apiStatus = document.querySelector('[data-field="api-status"]');
  el.connectionBadge = document.querySelector('[data-field="connection-badge"]');
  el.environmentBadge = document.querySelector('[data-field="environment-badge"]');
  el.healthSummary = document.querySelector('[data-field="health-summary"]');
  el.healthDetail = document.querySelector('[data-field="health-detail"]');
  el.onlineCount = document.querySelector('[data-field="online-count"]');
  el.onlineDetail = document.querySelector('[data-field="online-detail"]');
  el.pendingActions = document.querySelector('[data-field="pending-actions"]');
  el.pendingDetail = document.querySelector('[data-field="pending-detail"]');
  el.capabilityCount = document.querySelector('[data-field="capability-count"]');
  el.capabilityDetail = document.querySelector('[data-field="capability-detail"]');
  el.playersLoaded = document.querySelector('[data-field="players-loaded"]');
  el.selectedPlayerName = document.querySelector('[data-field="selected-player-name"]');
  el.selectedItemName = document.querySelector('[data-field="selected-item-name"]');
  el.selectedMonsterName = document.querySelector('[data-field="selected-monster-name"]');
  el.worldItemName = document.querySelector('[data-field="world-item-name"]');
  el.worldMonsterName = document.querySelector('[data-field="world-monster-name"]');
  el.useSelectedItem = document.querySelector('[data-command="use-selected-item"]');
  el.useSelectedMonster = document.querySelector('[data-command="use-selected-monster"]');
  el.accountsCapability = document.querySelector('[data-field="accounts-capability"]');
  el.serversCapability = document.querySelector('[data-field="servers-capability"]');
  el.selectedServerName = document.querySelector('[data-field="selected-server-name"]');
  el.serversSummary = document.querySelector('[data-field="servers-summary"]');
  el.serversDetail = document.querySelector('[data-field="servers-detail"]');
  el.eventsCapability = document.querySelector('[data-field="events-capability"]');
  el.selectedEventName = document.querySelector('[data-field="selected-event-name"]');
  el.eventEnabledState = document.querySelector('[data-field="event-enabled-state"]');
  el.eventScheduleName = document.querySelector('[data-field="event-schedule-name"]');
  el.eventScheduleSummary = document.querySelector('[data-field="event-schedule-summary"]');
  el.eventUtcHint = document.querySelector('[data-field="event-utc-hint"]');
  el.eventMultiplierField = document.querySelector('[data-field="event-multiplier-field"]');
  el.pluginsCount = document.querySelector('[data-field="plugins-count"]');
  el.selectedPluginName = document.querySelector('[data-field="selected-plugin-name"]');
  el.pluginConfigType = document.querySelector('[data-field="plugin-config-type"]');
  el.auditCount = document.querySelector('[data-field="audit-count"]');
  el.legacyCurrent = document.querySelector('[data-field="legacy-current"]');
  el.legacyCurrentPath = document.querySelector('[data-field="legacy-current-path"]');
  el.legacyBaseBadge = document.querySelector('[data-field="legacy-base-badge"]');
  el.actionTitle = document.querySelector('[data-field="action-title"]');
  el.riskBadge = document.querySelector('[data-field="risk-badge"]');
  el.previewMethod = document.querySelector('[data-field="preview-method"]');
  el.previewPath = document.querySelector('[data-field="preview-path"]');
  el.itemPreviewPath = document.querySelector('[data-field="item-preview-path"]');
  el.characterOnlineBadge = document.querySelector('[data-field="character-online-badge"]');
  el.characterStorageSummary = document.querySelector('[data-field="character-storage-summary"]');
  el.itemEditorSelectedName = document.querySelector('[data-field="item-editor-selected-name"]');
  el.itemPackSelectedName = document.querySelector('[data-field="item-pack-selected-name"]');
  el.monsterPreviewPath = document.querySelector('[data-field="monster-preview-path"]');
  el.confirmTitle = document.querySelector('[data-field="confirm-title"]');
  el.confirmCopy = document.querySelector('[data-field="confirm-copy"]');
  el.confirmPreview = document.querySelector('[data-field="confirm-preview"]');
  el.confirmLabel = document.querySelector('[data-field="confirm-label"]');
  el.mapServerOptions = document.querySelector('[data-field="map-server-options"]');
  el.mapMapOptions = document.querySelector('[data-field="map-map-options"]');
  el.mapTitle = document.querySelector('[data-field="map-title"]');
  el.mapCounts = document.querySelector('[data-field="map-counts"]');
  el.mapHover = document.querySelector('[data-field="map-hover"]');
  el.mapPlayerCount = document.querySelector('[data-field="map-player-count"]');
  el.spotServerOptions = document.querySelector('[data-field="spot-server-options"]');
  el.spotMapOptions = document.querySelector('[data-field="spot-map-options"]');
  el.spotMapTitle = document.querySelector('[data-field="spot-map-title"]');
  el.spotMapCounts = document.querySelector('[data-field="spot-map-counts"]');
  el.spotHover = document.querySelector('[data-field="spot-hover"]');
  el.spotMonsterName = document.querySelector('[data-field="spot-monster-name"]');
  el.spotExistingCount = document.querySelector('[data-field="spot-existing-count"]');
  el.spotPlacementToggle = document.querySelector('[data-field="spot-placement-toggle"]');
}

function bindEvents() {
  document.querySelectorAll("[data-nav]").forEach((button) => {
    button.addEventListener("click", () => setPage(button.dataset.nav));
  });

  document.querySelectorAll("[data-command]").forEach((button) => {
    button.addEventListener("click", () => handleCommand(button.dataset.command, button));
  });

  document.querySelectorAll("[data-quick]").forEach((button) => {
    button.addEventListener("click", () => openTemplate(quickToTemplate(button.dataset.quick)));
  });

  document.querySelectorAll("[data-action-set]").forEach((button) => {
    button.addEventListener("click", () => openTemplate(button.dataset.actionSet));
  });

  document.querySelectorAll("[data-template]").forEach((button) => {
    button.addEventListener("click", () => setTemplate(button.dataset.template));
  });

  document.addEventListener("keydown", handleGlobalKeydown);

  el.legacyBaseForm.addEventListener("submit", (event) => {
    event.preventDefault();
    applyLegacyBase(el.legacyBase.value, { reload: true });
  });

  document.getElementById("settings-api-base").addEventListener("change", updateApiBaseFromSettings);
  document.getElementById("settings-token").addEventListener("change", updateToken);
  document.getElementById("operator-reason").addEventListener("input", updateReason);

  document.getElementById("items-search").addEventListener("submit", (event) => {
    event.preventDefault();
    loadItems(new FormData(event.currentTarget));
  });

  el.characterStorageForm.addEventListener("submit", (event) => {
    event.preventDefault();
    loadCharacterStorage(new FormData(event.currentTarget));
  });
  el.characterStorageForm.addEventListener("change", (event) => {
    if (event.target.name === "storage") {
      state.itemEditor.storage = event.target.value;
      renderItemEditorPreview();
    }
  });

  el.itemEditorSearch.addEventListener("submit", (event) => {
    event.preventDefault();
    searchItemEditorCatalog(new FormData(event.currentTarget));
  });

  el.itemEditorOptions.addEventListener("input", onItemEditorOptionsChanged);
  el.itemEditorOptions.addEventListener("change", onItemEditorOptionsChanged);
  el.itemEditorActionForm.addEventListener("input", renderItemEditorPreview);

  el.itemPackSaveForm.addEventListener("submit", (event) => {
    event.preventDefault();
    runSaveItemPack(new FormData(event.currentTarget));
  });

  document.getElementById("monsters-search").addEventListener("submit", (event) => {
    event.preventDefault();
    loadMonsters(new FormData(event.currentTarget));
  });

  document.getElementById("accounts-search-form").addEventListener("submit", (event) => {
    event.preventDefault();
    loadAccounts(new FormData(event.currentTarget));
  });

  document.getElementById("logs-filter-form").addEventListener("submit", (event) => {
    event.preventDefault();
    loadLogs(new FormData(event.currentTarget));
  });

  document.getElementById("world-form").addEventListener("input", renderWorldPreview);
  el.itemActionForm.addEventListener("input", renderCatalogActionPreviews);
  el.monsterActionForm.addEventListener("input", renderCatalogActionPreviews);
  document.getElementById("account-create-form").addEventListener("input", renderAccountPreview);
  document.getElementById("account-update-form").addEventListener("input", renderAccountPreview);
  document.getElementById("server-action-form").addEventListener("input", renderServerPreview);
  document.getElementById("event-action-form").addEventListener("input", renderEventPreview);
  el.experienceBoostForm.addEventListener("input", () => renderRateBoostPreview("experience"));
  el.dropBoostForm.addEventListener("input", () => renderRateBoostPreview("drop"));
  el.eventScheduleForm.addEventListener("input", renderEventSchedulePreview);
  el.eventScheduleForm.addEventListener("change", () => {
    syncScheduleModeVisibility();
    renderEventSchedulePreview();
  });
  el.pluginsFilterForm.addEventListener("input", renderPlugIns);
  el.pluginsFilterForm.addEventListener("change", renderPlugIns);
  document.getElementById("logs-filter-form").addEventListener("input", renderLogs);

  el.paletteSearch.addEventListener("input", renderPalette);

  el.paletteDialog.addEventListener("close", () => {
    el.paletteSearch.value = "";
    renderPalette();
  });

  el.confirmDialog.addEventListener("close", () => {
    // Canceling a move confirmation keeps the spot armed, so the operator can just pick another
    // destination tile instead of having to click the spot again.
    if (state.confirmAction?.type === "spot-move" && state.spot.armedMoveArea) {
      state.spot.pendingMove = null;
      mapViews.spots?.setPendingMove(null);
    }
    state.confirmAction = null;
    el.confirmInput.value = "";
  });

  el.confirmInput.addEventListener("input", updateConfirmState);

  el.mapControls.addEventListener("change", onMapControlsChanged);
  el.mapControls.addEventListener("input", onMapControlsChanged);
  el.spotControls.addEventListener("change", onSpotControlsChanged);
  el.spotCreateForm.addEventListener("input", onSpotFormChanged);
  el.spotCreateForm.addEventListener("change", onSpotFormChanged);

  el.spotMonsterSearch.addEventListener("submit", (event) => {
    event.preventDefault();
    loadSpotMonsters(new FormData(event.currentTarget).get("query"));
  });

  // Polling only runs while a map page is visible; there is no background timer otherwise.
  document.addEventListener("visibilitychange", syncMapPolling);

  // Dismiss the map context menu on any interaction outside it.
  document.addEventListener("pointerdown", (event) => {
    if (el.mapContextMenu && !el.mapContextMenu.hidden && !el.mapContextMenu.contains(event.target)) {
      closeMapContextMenu();
    }
  });
  document.addEventListener("keydown", (event) => {
    if (event.key === "Escape") {
      closeMapContextMenu();
    }
  });
  window.addEventListener("blur", closeMapContextMenu);

  window.addEventListener("storage", (event) => {
    if (event.key === STORAGE_KEYS.apiBase || event.key === STORAGE_KEYS.token || event.key === STORAGE_KEYS.reason) {
      syncStoredFields();
    }
  });
}

async function refreshAll() {
  await Promise.allSettled([
    loadHealth(),
    loadCapabilities(),
    loadPlayers(),
    loadItems(new FormData(document.getElementById("items-search"))),
    loadMonsters(new FormData(document.getElementById("monsters-search"))),
    loadAccounts(new FormData(document.getElementById("accounts-search-form"))),
    loadServers(),
    loadEvents(),
    loadPlugIns(),
    loadLogs(new FormData(document.getElementById("logs-filter-form"))),
    loadAudit(),
    loadMaps(),
    loadSpotMonsters(new FormData(el.spotMonsterSearch).get("query"))
  ]);
  renderAll();
  syncMapPolling();
}

function renderAll() {
  syncStoredFields();
  renderSummary();
  renderPlayers();
  renderItems();
  renderMonsters();
  renderAccounts();
  renderServers();
  renderLogs();
  renderAudit();
  renderPlayerDetail();
  renderItemDetail();
  renderCharacterStorage();
  renderItemEditorResults();
  renderItemEditorOptions();
  renderItemEditorPreview();
  renderSelectedItemActionOptions();
  renderItemPacks();
  renderItemPackDetail();
  renderDraftEntries();
  renderMonsterDetail();
  renderCatalogActionPreviews();
  renderAccountDetail();
  renderServerDetail();
  renderEvents();
  renderEventDetail();
  renderEventPreview();
  renderEventSchedulePreview();
  renderRateBoostPreview("experience");
  renderRateBoostPreview("drop");
  renderPlugIns();
  renderPlugInDetail();
  renderWorldPreview();
  renderAccountPreview();
  renderServerPreview();
  renderMapSelectors();
  renderMapPanels();
  renderSpotMonsters();
  renderSpotMonsterDetail();
  renderSpotPlacementToggle();
  renderSpawnAreas();
  renderSpotPreview();
  renderPalette();
}

function syncStoredFields() {
  el.settingsApiBase.value = state.apiBase || "";
  el.settingsToken.value = state.token || "";
  el.operatorReason.value = state.reason || "";
  syncLegacyFields();
  mirrorSelectedCharacters();
  updateConnectionBadges();
  updatePageCapabilityBadges();
}

function updateConnectionBadges() {
  const hasToken = Boolean(state.token);
  const hasLocalSession = state.localSession === true;
  const health = normalizeHealth(state.health);
  const healthStatus = String(health?.status || "connecting").toLowerCase();
  const healthClass = healthStatus === "healthy" || healthStatus === "ok"
    ? "is-good"
    : "is-warn";
  el.connectionBadge.textContent = capitalize(healthStatus);
  el.connectionBadge.className = `status-badge ${healthClass}`;
  el.environmentBadge.textContent = state.apiBase ? "Custom loopback" : "Loopback";
  el.environmentBadge.className = "status-badge is-good is-muted";
  el.apiStatus.textContent = hasToken
    ? "Token ready"
    : hasLocalSession
      ? "Local session ready"
      : "Authentication required";
  el.apiStatus.className = `status-chip ${hasToken || hasLocalSession ? "is-good" : "is-warn"}`;
}

function hasOperatorAccess() {
  return Boolean(state.token) || state.localSession === true;
}

async function establishLocalSession() {
  state.localSession = false;
  try {
    const session = await requestJson(API.localSession, { method: "POST" });
    state.localSession = session?.authenticated === true;
  } catch {
    // A custom API base or a deployment with local sessions disabled still
    // supports explicit bearer-token authentication.
  }
  updateConnectionBadges();
}

function updatePageCapabilityBadges() {
  if (el.accountsCapability) {
    el.accountsCapability.textContent = hasCapabilityRoute("/api/v1/accounts") ? "Available" : "Capability unavailable";
  }
  if (el.serversCapability) {
    el.serversCapability.textContent = hasCapabilityRoute("/api/v1/servers") ? "Available" : "Capability unavailable";
  }
  if (el.eventsCapability) {
    el.eventsCapability.textContent = hasCapabilityRoute("/api/v1/events") ? "Available" : "Capability unavailable";
  }
}

function renderSummary() {
  const health = normalizeHealth(state.health);
  const readCapabilities = Array.isArray(state.capabilities?.readEndpoints) ? state.capabilities.readEndpoints : [];
  const mutationCapabilities = Array.isArray(state.capabilities?.mutationEndpoints) ? state.capabilities.mutationEndpoints : [];
  const capabilityCount = readCapabilities.length + mutationCapabilities.length;
  el.healthSummary.textContent = health ? health.status : (state.loading.health ? "Loading…" : "Unavailable");
  el.healthDetail.textContent = health ? health.detail : "Waiting for /api/v1/health";
  el.onlineCount.textContent = state.loading.players ? "Loading…" : String(state.players.length);
  el.onlineDetail.textContent = state.players.length ? "Online roster loaded." : "No online players returned.";
  el.pendingActions.textContent = String(state.pendingActions);
  el.pendingDetail.textContent = state.pendingActions ? "One or more mutations are in flight." : "No active mutations.";
  el.capabilityCount.textContent = state.loading.capabilities ? "Loading…" : String(capabilityCount);
  el.capabilityDetail.textContent = capabilityCount ? "Capabilities document loaded." : "No capability document returned.";
  el.playersLoaded.textContent = `${state.players.length} loaded`;
  el.auditCount.textContent = String(state.audit.length);
  el.selectedPlayerName.textContent = state.selectedPlayer || "No player selected";
  el.selectedItemName.textContent = state.selectedItem ? formatEntityTitle(state.selectedItem) : "No item selected";
  el.selectedMonsterName.textContent = state.selectedMonster ? formatEntityTitle(state.selectedMonster) : "No monster selected";
  el.worldItemName.textContent = state.selectedItem ? formatEntityTitle(state.selectedItem) : "No item selected";
  el.worldMonsterName.textContent = state.selectedMonster ? formatEntityTitle(state.selectedMonster) : "No monster selected";
  el.useSelectedItem.disabled = !state.selectedItem;
  el.useSelectedMonster.disabled = !state.selectedMonster;
  el.selectedServerName.textContent = state.selectedServer ? formatServerTitle(state.selectedServer) : "No server selected";
  el.selectedEventName.textContent = state.selectedEvent ? state.selectedEvent.name : "No event selected";
  const template = TEMPLATES[state.activeTemplate];
  el.actionTitle.textContent = template.title;
  el.riskBadge.textContent = template.risk;
  el.riskBadge.className = `risk-badge is-${template.risk}`;
  el.previewMethod.textContent = "POST";
  el.previewPath.textContent = template.path;
  el.itemPreviewPath.textContent = API.actions.dropItem;
  el.monsterPreviewPath.textContent = API.actions.summonMonster;
}

function renderPlayers() {
  if (state.loading.players && !state.players.length) {
    el.playersList.replaceChildren(makeSkeleton(3, "Loading players…"));
    el.dashboardPlayers.replaceChildren(makeSkeleton(3, "Loading players…"));
    return;
  }

  const rows = state.players.length
    ? state.players.map((player) => cardRow(
      isSamePlayer(player, state.selectedPlayer),
      formatPlayerTitle(player),
      formatPlayerSubline(player),
      () => selectPlayer(player)
    ))
    : [makeEmptyState("No online players were returned.")];

  el.playersList.replaceChildren(...rows);
  el.dashboardPlayers.replaceChildren(...(state.players.length ? state.players.slice(0, 3).map((player) => cardRow(false, formatPlayerTitle(player), formatPlayerSubline(player), () => selectPlayer(player))) : [makeEmptyState("No online players available.")]));
}

function renderPlayerDetail() {
  if (!state.selectedPlayer) {
    el.playerDetail.replaceChildren(makeEmptyState("Select a player to inspect details."));
    return;
  }

  const player = findSelectedPlayer();
  if (!player) {
    el.playerDetail.replaceChildren(makeEmptyState("The selected player is no longer online."));
    return;
  }

  el.playerDetail.replaceChildren(renderKeyValueCard(player, [
    ["Server", player.serverId],
    ["Character", player.characterName],
    ["Account", player.accountName],
    ["Class", player.characterClass],
    ["Level", player.level],
    ["Master level", player.masterLevel],
    ["Map", player.mapName],
    ["Map id", player.mapId],
    ["X", player.x],
    ["Y", player.y],
    ["Health", `${player.currentHealth} / ${player.maximumHealth}`],
    ["Mana", `${player.currentMana} / ${player.maximumMana}`],
    ["Current Zen", player.currentMoney ?? "0"],
    ["Maximum Zen", player.maximumInventoryMoney ?? "0"]
  ]));
}

function renderItems() {
  if (state.loading.items && !state.items.length) {
    el.itemsResults.replaceChildren(makeSkeleton(3, "Searching items…"));
    return;
  }

  const rows = state.items.length
    ? state.items.map((item) => cardRow(
      isSameEntity(item, state.selectedItem),
      formatEntityTitle(item),
      formatEntitySubline(item),
      () => selectItem(item)
    ))
    : [makeEmptyState("Search the item catalog to populate this list.")];

  el.itemsResults.replaceChildren(...rows);
}

function renderItemDetail() {
  if (!state.selectedItem) {
    el.itemDetail.replaceChildren(makeEmptyState("Search and select an item."));
    return;
  }

  const details = [
    ["Definition id", state.selectedItem.definitionId],
    ["Group", state.selectedItem.group],
    ["Number", state.selectedItem.number],
    ["Name", state.selectedItem.name],
    ["Width", state.selectedItem.width],
    ["Height", state.selectedItem.height],
    ["Max level", state.selectedItem.maximumItemLevel],
    ["Base durability", state.selectedItem.baseDurability],
    ["Stackable", state.selectedItem.isStackable],
    ["Core jewel", state.selectedItem.isCoreJewel]
  ];
  if (state.selectedItem.isStackable) {
    details.push(["Stack capacity", state.selectedItem.stackCapacity]);
  }

  el.itemDetail.replaceChildren(renderKeyValueCard(state.selectedItem, details));
}

async function loadCharacterStorage(formData) {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("load character storage"), "warn");
    return;
  }

  const characterName = String(formData.get("characterName") || "").trim();
  const storage = String(formData.get("storage") || state.itemEditor.storage || "Inventory");
  if (!characterName) {
    showToast("Enter a character name to load its storage.", "warn");
    return;
  }

  state.itemEditor.characterName = characterName;
  state.itemEditor.storage = storage;
  state.loading.characterStorage = true;
  renderCharacterStorage();
  try {
    state.itemEditor.storageResponse = await requestJson(API.characterStorage(characterName, storage), { auth: true });
  } catch (error) {
    state.itemEditor.storageResponse = null;
    showToast(`Character storage: ${error.message}`, "error");
  } finally {
    state.loading.characterStorage = false;
    renderCharacterStorage();
    renderItemEditorPreview();
  }
}

function renderCharacterStorage() {
  const response = state.itemEditor.storageResponse;
  if (state.loading.characterStorage) {
    el.characterStorageList.replaceChildren(makeSkeleton(3, "Loading storage…"));
    el.characterOnlineBadge.textContent = "Loading…";
    el.characterOnlineBadge.className = "status-badge is-muted";
    el.characterStorageSummary.textContent = "";
    return;
  }

  if (!response) {
    el.characterStorageList.replaceChildren(makeEmptyState("Load a character to see their inventory or vault."));
    el.characterOnlineBadge.textContent = "Not loaded";
    el.characterOnlineBadge.className = "status-badge is-muted";
    el.characterStorageSummary.textContent = "";
    return;
  }

  el.characterOnlineBadge.textContent = response.online ? "Online" : "Offline";
  el.characterOnlineBadge.className = `status-badge ${response.online ? "is-good" : "is-warn"}`;
  el.characterStorageSummary.textContent = `${response.characterName} · ${response.storage} · ${response.usedSlots}/${response.totalSlots} slots · ${response.money} zen`;

  const items = response.items || [];
  const rows = items.length
    ? items.map((item) => {
      const row = document.createElement("div");
      row.className = "card-row";
      row.innerHTML = `
        <span class="card-title">${escapeHtml(item.description || `#${item.itemGroup}/${item.itemNumber}`)}</span>
        <span class="card-sub">Slot ${escapeHtml(item.slot)} · Sockets ${escapeHtml(item.socketCount)}${item.stackQuantity !== null && item.stackQuantity !== undefined ? ` · Stack x${escapeHtml(item.stackQuantity)}` : ""}</span>
      `;
      const removeButton = document.createElement("button");
      removeButton.type = "button";
      removeButton.className = "ghost-button compact-button";
      removeButton.textContent = "Remove";
      removeButton.addEventListener("click", () => openConfirmForRemoveCharacterItem(item));
      row.appendChild(removeButton);
      return row;
    })
    : [makeEmptyState("This storage is empty.")];

  el.characterStorageList.replaceChildren(...rows);
}

function openConfirmForRemoveCharacterItem(item) {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("remove items"), "warn");
    return;
  }

  state.confirmAction = { type: "remove-character-item", item };
  el.confirmTitle.textContent = `Remove item from ${state.itemEditor.characterName}`;
  el.confirmCopy.textContent = `This permanently removes "${item.description}" from the ${state.itemEditor.storage} of ${state.itemEditor.characterName}. Type the character name exactly to confirm.`;
  el.confirmPreview.textContent = stringifyJson({
    targetCharacter: state.itemEditor.characterName,
    storage: state.itemEditor.storage,
    itemId: item.itemId
  });
  el.confirmLabel.textContent = "Type the character name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
}

async function executeRemoveCharacterItem(item) {
  const reason = firstNonEmpty(readFormReason("item-editor-action-form"), "MuControl UI: Remove item");
  state.pendingActions += 1;
  renderSummary();
  try {
    await requestJson(API.actions.removeCharacterItem, {
      method: "POST",
      body: { targetCharacter: state.itemEditor.characterName, storage: state.itemEditor.storage, itemId: item.itemId, dryRun: true },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const response = await requestJson(API.actions.removeCharacterItem, {
      method: "POST",
      body: { targetCharacter: state.itemEditor.characterName, storage: state.itemEditor.storage, itemId: item.itemId, dryRun: false },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const outcomeWarning = mutationOutcomeWarning(response);
    showToast(outcomeWarning ? `Remove item: ${outcomeWarning}` : "Item removed.", outcomeWarning ? "warn" : "success");
    await loadCharacterStorage(new FormData(el.characterStorageForm));
    await loadAudit();
  } catch (error) {
    showToast(`Remove item: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

async function searchItemEditorCatalog(formData) {
  const query = String(formData.get("query") || "").trim();
  state.loading.itemEditorSearch = true;
  renderItemEditorResults();
  try {
    const response = await requestJson(API.items, { query: { query, limit: 20 } });
    state.itemEditor.searchResults = normalizeList(response);
  } catch (error) {
    state.itemEditor.searchResults = [];
    showToast(`Item search: ${error.message}`, "error");
  } finally {
    state.loading.itemEditorSearch = false;
    renderItemEditorResults();
  }
}

function renderItemEditorResults() {
  if (state.loading.itemEditorSearch && !state.itemEditor.searchResults.length) {
    el.itemEditorResults.replaceChildren(makeSkeleton(3, "Searching items…"));
    return;
  }

  const rows = state.itemEditor.searchResults.length
    ? state.itemEditor.searchResults.map((item) => cardRow(
      item.definitionId === state.itemEditor.selectedItemId,
      formatEntityTitle(item),
      formatEntitySubline(item),
      () => selectItemEditorEntry(item)
    ))
    : [makeEmptyState("Search the item catalog to add an item.")];

  el.itemEditorResults.replaceChildren(...rows);
}

function selectItemEditorEntry(item) {
  state.itemEditor.selectedItem = item;
  state.itemEditor.selectedItemId = item.definitionId;
  el.itemEditorSelectedName.textContent = formatEntityTitle(item);
  renderItemEditorResults();
  renderItemEditorOptions();
  renderItemEditorPreview();
}

function getStackCapacity(item) {
  const stackCapacity = Number(item?.stackCapacity);
  return Number.isInteger(stackCapacity) && stackCapacity > 0 ? stackCapacity : 255;
}

/**
 * Builds the option controls for the currently selected item, driven entirely by the capability
 * flags the server computed from that item's actual PossibleItemOptions (see BuildItemCatalogEntry
 * in RuntimeManagementService.cs) — not a hardcoded per-category list.
 */
function renderItemEditorOptions() {
  const item = state.itemEditor.selectedItem;
  if (!item) {
    el.itemEditorOptions.replaceChildren(makeEmptyState("Select an item to configure its options."));
    return;
  }

  const parts = [];
  const stackCapacity = getStackCapacity(item);
  parts.push(`
    <div class="form-row form-row-compact">
      <label>
        <span>Level (0-${item.maximumItemLevel})</span>
        <input data-opt="level" type="number" min="0" max="${item.maximumItemLevel}" value="0">
      </label>
      ${item.isCoreJewel ? "" : `
      <label>
        <span>Durability (0 = automatic)</span>
        <input data-opt="durability" type="number" min="0" max="255" value="0">
      </label>
      `}
    </div>
  `);

  if (item.isStackable) {
    parts.push(`
      <label>
        <span>${item.isCoreJewel ? `Jewel quantity (1-${stackCapacity})` : "Count"}</span>
        <input data-opt="count" type="number" min="1" max="${item.isCoreJewel ? stackCapacity : 255}" value="1">
      </label>
    `);
  }

  if (item.hasLuck || item.hasSkill) {
    parts.push('<div class="form-row form-row-compact">');
    if (item.hasLuck) {
      parts.push('<label class="checkbox-row"><input data-opt="luck" type="checkbox"><span>Luck</span></label>');
    }
    if (item.hasSkill) {
      parts.push('<label class="checkbox-row"><input data-opt="skill" type="checkbox"><span>Skill</span></label>');
    }
    parts.push('</div>');
  }

  if (item.hasOption) {
    parts.push(`
      <label>
        <span>Option level (0-4)</span>
        <input data-opt="optionLevel" type="number" min="0" max="4" value="0">
      </label>
    `);
  }

  if (item.excellentOptionCount > 0) {
    const boxes = [];
    for (let index = 1; index <= item.excellentOptionCount; index += 1) {
      boxes.push(`<label class="checkbox-row"><input data-opt="excellent" data-bit="${index}" type="checkbox"><span>Excellent ${index}</span></label>`);
    }
    parts.push(`
      <div class="detail-card">
        <strong>Excellent options (max ${item.maxExcellentOptions})</strong>
        <div class="form-row">${boxes.join("")}</div>
      </div>
    `);
  }

  if (item.ancientDiscriminators && item.ancientDiscriminators.length) {
    const options = item.ancientDiscriminators.map((discriminator) => `<option value="${discriminator}">Set ${discriminator}</option>`).join("");
    parts.push(`
      <div class="form-row form-row-compact">
        <label>
          <span>Ancient set</span>
          <select data-opt="ancientDiscriminator">
            <option value="0">None</option>
            ${options}
          </select>
        </label>
        <label>
          <span>Ancient bonus level (1-2)</span>
          <input data-opt="ancientBonusLevel" type="number" min="1" max="2" value="1">
        </label>
      </div>
    `);
  }

  if (item.wingOptionCount > 0) {
    const options = [];
    for (let index = 1; index <= item.wingOptionCount; index += 1) {
      options.push(`<option value="${index}">Wing option ${index}</option>`);
    }
    parts.push(`
      <label>
        <span>Wing bonus option</span>
        <select data-opt="wingOption">
          <option value="0">None</option>
          ${options.join("")}
        </select>
      </label>
    `);
  }

  if (item.maxSockets > 0) {
    const elementOptions = (item.socketElements || []).map((element) => `<option value="${element}">${SOCKET_ELEMENT_NAMES[element] || `Element ${element}`}</option>`).join("");
    const socketRows = [];
    for (let index = 0; index < item.maxSockets; index += 1) {
      socketRows.push(`
        <div class="form-row form-row-compact" data-socket-row="${index}">
          <label>
            <span>Socket ${index + 1} element</span>
            <select data-opt="socketElement" data-index="${index}">
              <option value="">None</option>
              ${elementOptions}
            </select>
          </label>
          <label>
            <span>Sub-option (0-5)</span>
            <input data-opt="socketNumber" data-index="${index}" type="number" min="0" max="5" value="0">
          </label>
          <label>
            <span>Level (1-5)</span>
            <input data-opt="socketLevel" data-index="${index}" type="number" min="1" max="5" value="1">
          </label>
        </div>
      `);
    }
    parts.push(`<div class="detail-card"><strong>Sockets (${item.maxSockets})</strong>${socketRows.join("")}</div>`);
    parts.push(`
      <label>
        <span>Socket bonus option number (0 = none)</span>
        <input data-opt="socketBonusNumber" type="number" min="0" max="5" value="0">
      </label>
    `);
  }

  el.itemEditorOptions.innerHTML = parts.join("");
}

function onItemEditorOptionsChanged(event) {
  if (event.target?.dataset?.opt === "excellent") {
    enforceExcellentLimit();
  }
  renderItemEditorPreview();
}

function enforceExcellentLimit() {
  const item = state.itemEditor.selectedItem;
  if (!item) {
    return;
  }
  const boxes = Array.from(el.itemEditorOptions.querySelectorAll('[data-opt="excellent"]'));
  const checked = boxes.filter((box) => box.checked);
  if (checked.length > item.maxExcellentOptions) {
    checked[checked.length - 1].checked = false;
    showToast(`This item allows at most ${item.maxExcellentOptions} excellent option(s).`, "warn");
  }
}

function readItemEditorOptionsForm() {
  const container = el.itemEditorOptions;
  const getNumber = (selector, fallback = 0) => {
    const input = container.querySelector(selector);
    return input ? clampNumber(input.value, Number(input.min) || 0, Number(input.max) || 255, fallback) : fallback;
  };
  const getChecked = (selector) => Boolean(container.querySelector(selector)?.checked);

  let excellentMask = 0;
  container.querySelectorAll('[data-opt="excellent"]').forEach((box) => {
    if (box.checked) {
      excellentMask |= (1 << (Number(box.dataset.bit) - 1));
    }
  });

  const sockets = [];
  container.querySelectorAll('[data-opt="socketElement"]').forEach((select) => {
    if (select.value === "") {
      return;
    }
    const index = Number(select.dataset.index);
    const numberInput = container.querySelector(`[data-opt="socketNumber"][data-index="${index}"]`);
    const levelInput = container.querySelector(`[data-opt="socketLevel"][data-index="${index}"]`);
    sockets.push({
      index,
      element: Number(select.value),
      number: numberInput ? clampNumber(numberInput.value, 0, 5, 0) : 0,
      level: levelInput ? clampNumber(levelInput.value, 1, 5, 1) : 1
    });
  });

  return {
    level: getNumber('[data-opt="level"]', 0),
    durability: getNumber('[data-opt="durability"]', 0),
    count: getNumber('[data-opt="count"]', 1) || 1,
    skill: getChecked('[data-opt="skill"]'),
    luck: getChecked('[data-opt="luck"]'),
    optionLevel: getNumber('[data-opt="optionLevel"]', 0),
    excellentMask,
    ancientDiscriminator: getNumber('[data-opt="ancientDiscriminator"]', 0),
    ancientBonusLevel: getNumber('[data-opt="ancientBonusLevel"]', 1) || 1,
    wingOption: getNumber('[data-opt="wingOption"]', 0),
    sockets,
    socketBonusNumber: getNumber('[data-opt="socketBonusNumber"]', 0)
  };
}

function getItemEditorTargetStorage() {
  return el.itemEditorActionForm.querySelector('[name="targetStorage"]:checked')?.value || "Inventory";
}

function buildAddCharacterItemPayload(dryRun) {
  const item = state.itemEditor.selectedItem;
  if (!item || !state.itemEditor.characterName) {
    return null;
  }

  return {
    targetCharacter: state.itemEditor.characterName,
    storage: getItemEditorTargetStorage(),
    itemGroup: item.group,
    itemNumber: item.number,
    ...readItemEditorOptionsForm(),
    dryRun: Boolean(dryRun)
  };
}

function renderItemEditorPreview() {
  const payload = buildAddCharacterItemPayload(true);
  el.itemEditorPreview.textContent = payload ? stringifyJson(payload) : "Load a character and select an item to preview the payload.";
}

async function runItemEditorAdd(dryRun) {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("add items"), "warn");
    return;
  }

  const payload = buildAddCharacterItemPayload(dryRun);
  if (!payload) {
    showToast("Load a character and select an item before adding it.", "warn");
    return;
  }

  const reason = readFormReason("item-editor-action-form");
  state.pendingActions += 1;
  renderSummary();
  try {
    const response = await requestJson(API.actions.addCharacterItem, {
      method: "POST",
      body: payload,
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const outcomeWarning = mutationOutcomeWarning(response);
    if (dryRun) {
      showToast(outcomeWarning ? `Preview: ${outcomeWarning}` : "Preview validated.", outcomeWarning ? "warn" : "success");
    } else {
      showToast(outcomeWarning ? `Add item: ${outcomeWarning}` : "Item added.", outcomeWarning ? "warn" : "success");
      await loadCharacterStorage(new FormData(el.characterStorageForm));
      await loadAudit();
    }
  } catch (error) {
    showToast(`${dryRun ? "Preview" : "Add item"}: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

async function loadItemPacks() {
  if (!hasOperatorAccess()) {
    state.itemPacks.packs = [];
    renderItemPacks();
    return;
  }

  state.loading.itemPacks = true;
  renderItemPacks();
  try {
    const response = await requestJson(API.itemPacks, { auth: true });
    state.itemPacks.packs = normalizeList(response);
    if (state.itemPacks.selectedPack) {
      state.itemPacks.selectedPack = state.itemPacks.packs.find((pack) => pack.id === state.itemPacks.selectedPack.id) || null;
    }
  } catch (error) {
    state.itemPacks.packs = [];
    showToast(`Item packs: ${error.message}`, "error");
  } finally {
    state.loading.itemPacks = false;
    renderItemPacks();
    renderItemPackDetail();
  }
}

function renderItemPacks() {
  if (state.loading.itemPacks && !state.itemPacks.packs.length) {
    el.itemPacksList.replaceChildren(makeSkeleton(3, "Loading packs…"));
    return;
  }

  const rows = state.itemPacks.packs.length
    ? state.itemPacks.packs.map((pack) => cardRow(
      state.itemPacks.selectedPack?.id === pack.id,
      pack.name,
      `${(pack.items || []).length} item(s)`,
      () => selectItemPack(pack)
    ))
    : [makeEmptyState("No saved packs yet. Build one in the Draft pack panel.")];

  el.itemPacksList.replaceChildren(...rows);
}

function selectItemPack(pack) {
  state.itemPacks.selectedPack = pack;
  el.itemPackSelectedName.textContent = pack.name;
  renderItemPacks();
  renderItemPackDetail();
}

function renderItemPackDetail() {
  const pack = state.itemPacks.selectedPack;
  if (!pack) {
    el.itemPackDetail.replaceChildren(makeEmptyState("Select a saved pack."));
    return;
  }

  const items = pack.items || [];
  const detail = document.createElement("div");
  detail.className = "detail-kv";
  detail.innerHTML = `
    <div class="detail-line"><span>Name</span><span>${escapeHtml(pack.name)}</span></div>
    <div class="detail-line"><span>Items</span><span>${items.length}</span></div>
    <div class="detail-line"><span>Created</span><span>${escapeHtml(formatValue(pack.createdAtUtc))}</span></div>
  `;
  const list = document.createElement("div");
  list.className = "stacked-list";
  list.replaceChildren(...(items.length
    ? items.map((entry) => {
      const row = document.createElement("div");
      row.className = "card-row";
      row.innerHTML = `
        <span class="card-title">${escapeHtml(entry.displayName || `#${entry.itemGroup}/${entry.itemNumber}`)}</span>
        <span class="card-sub">Level ${escapeHtml(entry.level)} · #${escapeHtml(entry.itemGroup)}/${escapeHtml(entry.itemNumber)}</span>
      `;
      return row;
    })
    : [makeEmptyState("This pack has no items.")]));

  el.itemPackDetail.replaceChildren(detail, list);
}

function addDraftEntryFromItemEditor() {
  const item = state.itemEditor.selectedItem;
  if (!item) {
    showToast("Select and configure an item on the Item Editor tab first.", "warn");
    return;
  }

  const options = readItemEditorOptionsForm();
  state.itemPacks.draftEntries.push({
    displayName: formatEntityTitle(item),
    itemGroup: item.group,
    itemNumber: item.number,
    ...options
  });
  renderDraftEntries();
  showToast(`Added ${formatEntityTitle(item)} to the draft pack.`, "success");
}

function renderDraftEntries() {
  const entries = state.itemPacks.draftEntries;
  const rows = entries.length
    ? entries.map((entry, index) => {
      const row = document.createElement("div");
      row.className = "card-row";
      row.innerHTML = `
        <span class="card-title">${escapeHtml(entry.displayName)}</span>
        <span class="card-sub">Level ${escapeHtml(entry.level)} · #${escapeHtml(entry.itemGroup)}/${escapeHtml(entry.itemNumber)}</span>
      `;
      const removeButton = document.createElement("button");
      removeButton.type = "button";
      removeButton.className = "ghost-button compact-button";
      removeButton.textContent = "Remove";
      removeButton.addEventListener("click", () => {
        state.itemPacks.draftEntries.splice(index, 1);
        renderDraftEntries();
      });
      row.appendChild(removeButton);
      return row;
    })
    : [makeEmptyState("No draft items yet.")];

  el.itemPackDraftList.replaceChildren(...rows);
}

async function runSaveItemPack(formData) {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("save item packs"), "warn");
    return;
  }

  const name = String(formData.get("name") || "").trim();
  if (!name) {
    showToast("Enter a pack name.", "warn");
    return;
  }
  if (!state.itemPacks.draftEntries.length) {
    showToast("Add at least one item to the draft pack before saving.", "warn");
    return;
  }

  const reason = firstNonEmpty(state.reason, "MuControl UI: Save item pack");
  const payload = { name, items: state.itemPacks.draftEntries, dryRun: false };
  state.pendingActions += 1;
  renderSummary();
  try {
    await requestJson(API.itemPacks, {
      method: "POST",
      body: payload,
      headers: buildMutationHeaders(createUuid(), reason)
    });
    showToast(`Pack "${name}" saved.`, "success");
    state.itemPacks.draftEntries = [];
    renderDraftEntries();
    el.itemPackSaveForm.reset();
    await loadItemPacks();
    await loadAudit();
  } catch (error) {
    showToast(`Save pack: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

async function runItemPackApply(dryRun) {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("apply item packs"), "warn");
    return;
  }

  const pack = state.itemPacks.selectedPack;
  if (!pack) {
    showToast("Select a saved pack first.", "warn");
    return;
  }

  const form = new FormData(el.itemPackApplyForm);
  const targetCharacter = String(form.get("targetCharacter") || "").trim();
  const storage = String(form.get("storage") || "Inventory");
  if (!targetCharacter) {
    showToast("Enter a target character.", "warn");
    return;
  }

  const reason = readFormReason("item-pack-apply-form");
  state.pendingActions += 1;
  renderSummary();
  try {
    const response = await requestJson(API.actions.applyItemPack, {
      method: "POST",
      body: { targetCharacter, storage, packId: pack.id, dryRun },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const outcomeWarning = mutationOutcomeWarning(response);
    if (dryRun) {
      showToast(outcomeWarning ? `Preview: ${outcomeWarning}` : "Preview validated.", outcomeWarning ? "warn" : "success");
    } else {
      showToast(outcomeWarning ? `Apply pack: ${outcomeWarning}` : `Pack "${pack.name}" applied to ${targetCharacter}.`, outcomeWarning ? "warn" : "success");
      await loadAudit();
    }
  } catch (error) {
    showToast(`${dryRun ? "Preview" : "Apply pack"}: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

function openConfirmForDeleteItemPack() {
  const pack = state.itemPacks.selectedPack;
  if (!pack) {
    showToast("Select a saved pack first.", "warn");
    return;
  }
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("delete item packs"), "warn");
    return;
  }

  state.confirmAction = { type: "delete-item-pack", pack };
  el.confirmTitle.textContent = `Delete pack "${pack.name}"`;
  el.confirmCopy.textContent = `This permanently deletes the saved pack "${pack.name}" (${(pack.items || []).length} item(s)). Type the pack name exactly to confirm.`;
  el.confirmPreview.textContent = stringifyJson({ packId: pack.id, name: pack.name });
  el.confirmLabel.textContent = "Type the pack name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
}

async function executeDeleteItemPack(pack) {
  const reason = firstNonEmpty(state.reason, "MuControl UI: Delete item pack");
  state.pendingActions += 1;
  renderSummary();
  try {
    await requestJson(API.deleteItemPack(pack.id), {
      method: "POST",
      body: { dryRun: true },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    await requestJson(API.deleteItemPack(pack.id), {
      method: "POST",
      body: { dryRun: false },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    showToast(`Pack "${pack.name}" deleted.`, "success");
    if (state.itemPacks.selectedPack?.id === pack.id) {
      state.itemPacks.selectedPack = null;
      el.itemPackSelectedName.textContent = "No pack selected";
    }
    await loadItemPacks();
    await loadAudit();
  } catch (error) {
    showToast(`Delete pack: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

function renderMonsters() {
  if (state.loading.monsters && !state.monsters.length) {
    el.monstersResults.replaceChildren(makeSkeleton(3, "Searching monsters…"));
    return;
  }

  const rows = state.monsters.length
    ? state.monsters.map((monster) => cardRow(
      isSameEntity(monster, state.selectedMonster),
      formatEntityTitle(monster),
      formatEntitySubline(monster),
      () => selectMonster(monster)
    ))
    : [makeEmptyState("Search the monster catalog to populate this list.")];

  el.monstersResults.replaceChildren(...rows);
}

function renderMonsterDetail() {
  if (!state.selectedMonster) {
    el.monsterDetail.replaceChildren(makeEmptyState("Search and select a monster."));
    return;
  }

  el.monsterDetail.replaceChildren(renderKeyValueCard(state.selectedMonster, [
    ["Definition id", state.selectedMonster.definitionId],
    ["Number", state.selectedMonster.number],
    ["Name", state.selectedMonster.name],
    ["Object kind", state.selectedMonster.objectKind],
    ["Level", state.selectedMonster.level],
    ["Maximum health", state.selectedMonster.maximumHealth],
    ["Attack range", state.selectedMonster.attackRange],
    ["Move range", state.selectedMonster.moveRange]
  ]));
}

function renderAccounts() {
  if (state.loading.accounts && !state.accounts.length) {
    el.accountsList.replaceChildren(makeSkeleton(3, "Loading accounts…"));
    return;
  }

  const rows = state.accounts.length
    ? state.accounts.map((account) => {
      const label = accountLabel(account);
      const subline = accountSubline(account);
      return cardRow(isSameAccount(account, state.selectedAccount), label, subline, () => selectAccount(account));
    })
    : [makeEmptyState(state.token ? "No accounts matched the query." : "Accounts require an operator token.")];

  el.accountsList.replaceChildren(...rows);
}

function renderAccountDetail() {
  if (!state.selectedAccount) {
    el.accountDetail.replaceChildren(makeEmptyState("Select an account to inspect or update it."));
    return;
  }

  el.accountDetail.replaceChildren(renderGenericObject(state.selectedAccount, [
    "loginName",
    "name",
    "accountName",
    "locked",
    "state",
    "characterNames",
    "zen",
    "vault",
    "email"
  ]));
}

function renderServers() {
  if (state.loading.servers && !state.servers.length) {
    el.serversList.replaceChildren(makeSkeleton(3, "Loading servers…"));
    return;
  }

  const rows = state.servers.length
    ? state.servers.map((server) => buildServerRow(server))
    : [makeEmptyState("No server data returned.")];

  el.serversList.replaceChildren(...rows);

  const startedCount = state.servers.filter((server) => String(server.state).toLowerCase() === "started").length;
  const totalPlayers = state.servers.reduce((sum, server) => sum + (Number(server.currentConnections) || 0), 0);
  el.serversSummary.textContent = state.loading.servers ? "Loading…" : `${startedCount}/${state.servers.length} up`;
  el.serversDetail.textContent = state.servers.length ? `${totalPlayers} players online across all servers` : "From /api/v1/servers";
}

function buildServerRow(server) {
  const selected = isSameServer(server, state.selectedServer);
  const row = document.createElement("button");
  row.type = "button";
  row.className = `card-row${selected ? " is-selected" : ""}`;

  const current = Number(server.currentConnections) || 0;
  const max = Number(server.maximumConnections) || 0;
  const hasCap = max > 0 && max < 2147483647;
  const pct = hasCap ? Math.min(100, Math.round((current / max) * 100)) : 0;
  const fillClass = pct >= 90 ? "is-warn" : "";
  const meterFillClass = pct >= 95 ? "is-bad" : fillClass;

  row.innerHTML = `
    <div class="card-row-head">
      <span class="card-title">${escapeHtml(formatServerTitle(server))}</span>
      <span class="status-badge ${serverStateBadgeClass(server.state)}">${escapeHtml(server.state)}</span>
    </div>
    <span class="card-sub">${escapeHtml(current)} / ${hasCap ? escapeHtml(max) : "∞"} players${hasCap ? ` · ${pct}%` : ""}</span>
    ${hasCap ? `<div class="capacity-meter"><div class="capacity-meter-fill ${meterFillClass}" style="width:${pct}%"></div></div>` : ""}
  `;
  row.addEventListener("click", () => selectServer(server));
  return row;
}

function serverStateBadgeClass(serverState) {
  switch (String(serverState || "").toLowerCase()) {
    case "started":
      return "is-good";
    case "starting":
    case "stopping":
      return "is-warn";
    case "stopped":
    case "timeout":
      return "is-bad";
    default:
      return "is-muted";
  }
}

function renderServerDetail() {
  if (!state.selectedServer) {
    el.serverDetail.replaceChildren(makeEmptyState("Select a server to inspect lifecycle state."));
    return;
  }

  const server = state.selectedServer;
  const max = Number(server.maximumConnections) || 0;
  const hasCap = max > 0 && max < 2147483647;
  el.serverDetail.replaceChildren(renderKeyValueCard(server, [
    ["Server id", server.serverId],
    ["Description", server.description],
    ["State", server.state],
    ["Players online", server.currentConnections],
    ["Live capacity", hasCap ? server.maximumConnections : "Unlimited"]
  ]));
}

function renderServerPreview() {
  const server = state.selectedServer;
  const form = new FormData(document.getElementById("server-action-form"));
  const serverId = clampNumber(form.get("serverId"), 0, 999999, server?.serverId ?? 0);
  const action = state.confirmAction?.kind || "restart";
  const path = `${API.servers}/${serverId}/${action}`;
  const body = { serverId, dryRun: true };
  el.serverPreview.textContent = stringifyJson({
    method: "POST",
    path: `${path}?dryRun=true`,
    headers: redactedHeaders(buildMutationHeaders(undefined, readFormReason("server-action-form"))),
    body
  });
}

function renderEvents() {
  if (state.loading.events && !state.events.length) {
    el.eventsList.replaceChildren(makeSkeleton(3, "Loading events…"));
    return;
  }

  const rows = state.events.length
    ? state.events.map((eventEntry) => buildEventRow(eventEntry))
    : [makeEmptyState("No launchable events were returned. Enable a Devil Square, Blood Castle, Chaos Castle, or invasion plugin in the legacy admin panel first.")];

  el.eventsList.replaceChildren(...rows);
}

function buildEventRow(eventEntry) {
  const selected = state.selectedEvent?.key === eventEntry.key;
  const row = document.createElement("button");
  row.type = "button";
  row.className = `card-row${selected ? " is-selected" : ""}`;
  row.innerHTML = `
    <div class="card-row-head">
      <span class="card-title">${escapeHtml(eventEntry.name)}</span>
      <span class="status-badge ${eventEntry.isActive ? "is-good" : "is-bad"}">${eventEntry.isActive ? "ON" : "OFF"}</span>
    </div>
    <span class="card-sub">${escapeHtml(eventEntry.category)} · ${escapeHtml(formatScheduleSummary(eventEntry))}</span>
  `;
  row.addEventListener("click", () => selectEvent(eventEntry));
  return row;
}

/** Short human-readable description of an event's schedule, for the list rows. */
function formatScheduleSummary(eventEntry) {
  if (!eventEntry.supportsSchedule) {
    return "on demand";
  }

  const schedule = eventEntry.schedule;
  if (!schedule || !(schedule.times || []).length) {
    return "no schedule";
  }

  const timing = schedule.intervalHours
    ? `every ${formatNumber(schedule.intervalHours)}h from ${schedule.startTime} UTC`
    : `${schedule.times.join(", ")} UTC`;
  const days = (schedule.daysOfWeek || []).length
    ? `${schedule.daysOfWeek.map(shortDayName).join(", ")} · `
    : "";
  return `${days}${timing}`;
}

const DAY_SHORT_NAMES = {
  Monday: "Lun",
  Tuesday: "Mar",
  Wednesday: "Mié",
  Thursday: "Jue",
  Friday: "Vie",
  Saturday: "Sáb",
  Sunday: "Dom"
};

function shortDayName(day) {
  return DAY_SHORT_NAMES[day] || day;
}

function formatNumber(value) {
  return Number.isInteger(value) ? String(value) : String(Math.round(value * 100) / 100);
}

function selectEvent(eventEntry) {
  state.selectedEvent = eventEntry;
  const select = document.querySelector('#event-action-form [name="serverId"]');
  const activeIds = eventEntry?.activeServerIds || [];
  select.innerHTML = `<option value="">All active servers</option>${activeIds.map((id) => `<option value="${id}">Server ${id}</option>`).join("")}`;
  fillScheduleForm(eventEntry);
  renderEvents();
  renderEventDetail();
  renderEventPreview();
  renderEventSchedulePreview();
  renderSummary();
}

/** Loads the selected event's stored schedule into the editor form. */
function fillScheduleForm(eventEntry) {
  const form = el.eventScheduleForm;
  const schedule = eventEntry?.schedule;
  const times = schedule?.times || [];

  // An evenly spaced timetable is shown in the simpler "every N hours" mode.
  const mode = schedule?.intervalHours ? "interval" : "list";
  form.querySelector('[name="scheduleMode"]').value = mode;
  form.querySelector('[name="intervalHours"]').value = schedule?.intervalHours ?? "";
  form.querySelector('[name="startTime"]').value = schedule?.startTime ?? "";
  form.querySelector('[name="times"]').value = times.join(", ");
  form.querySelector('[name="durationMinutes"]').value = eventEntry?.durationMinutes ?? "";
  form.querySelector('[name="multiplier"]').value = eventEntry?.multiplier ?? "";

  // Messages start empty on purpose: an empty field means "keep the current one".
  form.querySelector('[name="startMessage"]').value = "";
  form.querySelector('[name="endMessage"]').value = "";

  const days = schedule?.daysOfWeek || [];
  form.querySelectorAll('[name="day"]').forEach((checkbox) => {
    checkbox.checked = days.includes(checkbox.value);
  });

  syncScheduleModeVisibility();
}

function syncScheduleModeVisibility() {
  const mode = el.eventScheduleForm.querySelector('[name="scheduleMode"]').value;
  el.eventScheduleForm.querySelectorAll("[data-schedule-mode]").forEach((field) => {
    field.classList.toggle("is-hidden", field.dataset.scheduleMode !== mode);
  });
}

function renderEventDetail() {
  if (!state.selectedEvent) {
    el.eventDetail.replaceChildren(makeEmptyState("Select an event to launch or schedule it."));
    el.eventEnabledState.textContent = "Select an event to see whether it is enabled.";
    el.eventScheduleName.textContent = "No event selected";
    el.eventScheduleSummary.textContent = "";
    el.eventMultiplierField.hidden = true;
    return;
  }

  const eventEntry = state.selectedEvent;
  el.eventDetail.replaceChildren(renderKeyValueCard(eventEntry, [
    ["Name", eventEntry.name],
    ["Category", eventEntry.category],
    ["Enabled", eventEntry.isActive ? "Yes" : "No"],
    ["Description", eventEntry.description],
    ["Schedule", formatScheduleSummary(eventEntry)],
    ["Duration", eventEntry.durationMinutes ? `${formatNumber(eventEntry.durationMinutes)} min` : null],
    ["Multiplier", eventEntry.multiplier ? `x${formatNumber(eventEntry.multiplier)}` : null],
    ["Active on servers", (eventEntry.activeServerIds || []).join(", ") || "None running"]
  ]));

  el.eventEnabledState.textContent = eventEntry.isActive
    ? `${eventEntry.name} is enabled and follows its schedule.`
    : `${eventEntry.name} is disabled and will not start on its own.`;
  el.eventScheduleName.textContent = eventEntry.name;
  el.eventScheduleSummary.textContent = eventEntry.supportsSchedule
    ? formatScheduleSummary(eventEntry)
    : "This event is started on demand and has no schedule.";
  el.eventMultiplierField.hidden = eventEntry.multiplier === null || eventEntry.multiplier === undefined;
  updateUtcHint();
}

/** Keeps the "current UTC time vs. yours" hint honest, so nobody schedules in the wrong offset. */
function updateUtcHint() {
  const now = new Date();
  const utc = `${String(now.getUTCHours()).padStart(2, "0")}:${String(now.getUTCMinutes()).padStart(2, "0")}`;
  const local = `${String(now.getHours()).padStart(2, "0")}:${String(now.getMinutes()).padStart(2, "0")}`;
  el.eventUtcHint.textContent = `Now: ${utc} UTC · ${local} your time`;
}

/** Reads the schedule editor into the request body shape the API expects. */
function buildSchedulePayload() {
  const form = el.eventScheduleForm;
  const data = new FormData(form);
  const mode = data.get("scheduleMode");

  let times = null;
  if (mode === "interval") {
    const intervalHours = clampFloat(String(data.get("intervalHours") || "").trim(), 0.25, 24, NaN);
    const startTime = String(data.get("startTime") || "").trim();
    if (Number.isFinite(intervalHours) && startTime) {
      times = generateTimeSequence(intervalHours, startTime);
    }
  } else {
    times = String(data.get("times") || "")
      .split(",")
      .map((value) => value.trim())
      .filter(Boolean);
  }

  const days = [...form.querySelectorAll('[name="day"]')].filter((checkbox) => checkbox.checked).map((checkbox) => checkbox.value);
  const durationRaw = String(data.get("durationMinutes") || "").trim();
  const multiplierRaw = String(data.get("multiplier") || "").trim();
  const startMessage = String(data.get("startMessage") || "").trim();
  const endMessage = String(data.get("endMessage") || "").trim();

  return {
    times,
    daysOfWeek: days,
    durationMinutes: durationRaw ? Number(durationRaw) : null,
    startMessage: startMessage || null,
    endMessage: endMessage || null,
    multiplier: multiplierRaw ? Number(multiplierRaw) : null
  };
}

/** Mirrors PeriodicTaskConfiguration.GenerateTimeSequence, so the panel and the server agree. */
function generateTimeSequence(intervalHours, startTime) {
  const [hours, minutes] = startTime.split(":").map(Number);
  if (!Number.isFinite(hours) || !Number.isFinite(minutes)) {
    return [];
  }

  const stepMinutes = Math.round(intervalHours * 60);
  if (stepMinutes <= 0) {
    return [];
  }

  const times = [];
  for (let current = hours * 60 + minutes; current < 24 * 60; current += stepMinutes) {
    times.push(`${String(Math.floor(current / 60)).padStart(2, "0")}:${String(current % 60).padStart(2, "0")}`);
  }
  return times;
}

function renderEventSchedulePreview() {
  const eventEntry = state.selectedEvent;
  const payload = buildSchedulePayload();
  el.eventSchedulePreview.textContent = stringifyJson({
    method: "POST",
    path: API.eventSchedule(eventEntry?.key || "<event-key>"),
    headers: redactedHeaders(buildMutationHeaders(undefined, readFormReason("event-schedule-form"))),
    body: { ...payload, dryRun: true }
  });
  updateUtcHint();
}

function renderEventPreview() {
  const eventEntry = state.selectedEvent;
  const form = document.getElementById("event-action-form");
  const serverId = new FormData(form).get("serverId");
  el.eventPreview.textContent = stringifyJson({
    method: "POST",
    path: API.eventStart(eventEntry?.key || "<event-key>"),
    headers: redactedHeaders(buildMutationHeaders(undefined, readFormReason("event-action-form"))),
    body: { serverId: serverId ? Number(serverId) : null, dryRun: true }
  });
}

function renderRateBoostPreview(kind) {
  const config = RATE_BOOST_CONFIGS[kind];
  const form = document.getElementById(config.formId);
  const data = new FormData(form);
  const percentIncrease = data.get("percentIncrease");
  const durationHours = data.get("durationHours");
  const eventName = String(data.get("eventName") || "").trim();
  const serverIdRaw = String(data.get("serverId") || "").trim();
  el[config.previewKey].textContent = stringifyJson({
    method: "POST",
    path: config.path,
    headers: redactedHeaders(buildMutationHeaders(undefined, readFormReason(config.formId))),
    body: {
      serverId: serverIdRaw ? Number(serverIdRaw) : null,
      percentIncrease: percentIncrease ? Number(percentIncrease) : null,
      durationHours: durationHours ? Number(durationHours) : null,
      eventName: eventName || null,
      dryRun: true
    }
  });
}

/** Rebuilds the extension-point filter from whatever the server actually reported. */
function syncExtensionPointOptions() {
  const select = el.pluginsFilterForm.querySelector('[name="extensionPoint"]');
  const previous = select.value;
  const points = [...new Set(state.plugins.map((plugin) => plugin.extensionPointName).filter(Boolean))].sort((a, b) => a.localeCompare(b));
  select.innerHTML = `<option value="">All</option>${points.map((point) => `<option value="${escapeHtml(point)}">${escapeHtml(point)}</option>`).join("")}`;
  select.value = points.includes(previous) ? previous : "";
}

function filterPlugIns() {
  const data = new FormData(el.pluginsFilterForm);
  const query = String(data.get("query") || "").trim().toLowerCase();
  const extensionPoint = String(data.get("extensionPoint") || "");
  const stateFilter = String(data.get("state") || "");

  return state.plugins.filter((plugin) => {
    if (extensionPoint && plugin.extensionPointName !== extensionPoint) {
      return false;
    }
    if (stateFilter === "active" && !plugin.isActive) {
      return false;
    }
    if (stateFilter === "inactive" && plugin.isActive) {
      return false;
    }
    if (query) {
      const haystack = `${plugin.name} ${plugin.typeName || ""} ${plugin.description || ""}`.toLowerCase();
      if (!haystack.includes(query)) {
        return false;
      }
    }
    return true;
  });
}

function renderPlugIns() {
  if (state.loading.plugins && !state.plugins.length) {
    el.pluginsList.replaceChildren(makeSkeleton(3, "Loading plugins…"));
    return;
  }

  const filtered = filterPlugIns();
  el.pluginsCount.textContent = `${filtered.length} of ${state.plugins.length}`;

  const rows = filtered.length
    ? filtered.map((plugin) => buildPlugInRow(plugin))
    : [makeEmptyState(state.plugins.length ? "No plugin matches the filters." : "No plugin data returned.")];

  el.pluginsList.replaceChildren(...rows);
}

function buildPlugInRow(plugin) {
  const selected = state.selectedPlugin?.typeId === plugin.typeId;
  const row = document.createElement("button");
  row.type = "button";
  row.className = `card-row${selected ? " is-selected" : ""}`;
  row.innerHTML = `
    <div class="card-row-head">
      <span class="card-title">${escapeHtml(plugin.name)}</span>
      <span class="status-badge ${plugin.isActive ? "is-good" : "is-bad"}">${plugin.isActive ? "ON" : "OFF"}</span>
    </div>
    <span class="card-sub">${escapeHtml(plugin.extensionPointName || "No extension point")}</span>
  `;
  row.addEventListener("click", () => selectPlugIn(plugin));
  return row;
}

function selectPlugIn(plugin) {
  state.selectedPlugin = plugin;
  state.plugInConfiguration = null;
  renderPlugIns();
  renderPlugInDetail();
  loadPlugInConfiguration(plugin);
}

function renderPlugInDetail() {
  if (!state.selectedPlugin) {
    el.pluginDetail.replaceChildren(makeEmptyState("Select a plugin to inspect or change it."));
    el.selectedPluginName.textContent = "No plugin selected";
    renderPlugInConfiguration();
    return;
  }

  const plugin = state.selectedPlugin;
  el.selectedPluginName.textContent = plugin.name;
  el.pluginDetail.replaceChildren(renderKeyValueCard(plugin, [
    ["Name", plugin.name],
    ["Enabled", plugin.isActive ? "Yes" : "No"],
    ["Description", plugin.description],
    ["Extension point", plugin.extensionPointName],
    ["Type", plugin.typeName],
    ["Id", plugin.typeId]
  ]));
  renderPlugInConfiguration();
}

function renderPlugInConfiguration() {
  const plugin = state.selectedPlugin;
  const hasConfig = Boolean(plugin?.hasCustomConfiguration);
  el.pluginConfigForm.hidden = !hasConfig;
  el.pluginConfigType.textContent = hasConfig ? (plugin.configurationTypeName || "") : "";

  if (!plugin) {
    el.pluginConfigEmpty.replaceChildren(makeEmptyState("Select a plugin to see its configuration."));
    return;
  }

  if (!hasConfig) {
    el.pluginConfigEmpty.replaceChildren(makeEmptyState(`${plugin.name} has no custom configuration.`));
    return;
  }

  if (state.loading.plugInConfiguration) {
    el.pluginConfigEmpty.replaceChildren(makeSkeleton(1, "Loading configuration…"));
    return;
  }

  el.pluginConfigEmpty.replaceChildren();
  const textarea = el.pluginConfigForm.querySelector('[name="configuration"]');
  textarea.value = formatJsonForEditing(state.plugInConfiguration?.configuration);
}

function formatJsonForEditing(raw) {
  if (!raw) {
    return "";
  }

  try {
    return JSON.stringify(JSON.parse(raw), null, 2);
  } catch {
    // Show it as-is rather than hiding a payload the operator may need to repair by hand.
    return raw;
  }
}

function renderLogs() {
  if (state.loading.logs && !state.logs.length) {
    el.logsTail.replaceChildren(makeSkeleton(3, "Loading logs…"));
    return;
  }

  const filtered = filterLogs(state.logs, state.logFilters);
  const rows = filtered.length
    ? filtered.map((entry) => cardRow(
      isSameLog(entry, state.selectedLog),
      formatLogTitle(entry),
      formatLogSubline(entry),
      () => selectLog(entry)
    ))
    : [makeEmptyState(hasOperatorAccess() ? "No log entries matched the current filters." : "Logs require operator authentication.")];

  el.logsTail.replaceChildren(...rows);
}

function renderLogDetail() {
  if (!state.selectedLog) {
    el.logDetail.replaceChildren(makeEmptyState("Select a log entry to inspect raw fields."));
    return;
  }

  el.logDetail.replaceChildren(renderGenericObject(state.selectedLog, [
    "timestamp",
    "time",
    "severity",
    "level",
    "component",
    "source",
    "message",
    "requestId",
    "actionId",
    "serverId"
  ]));
}

function renderAudit() {
  if (state.loading.audit && !state.audit.length) {
    el.auditList.replaceChildren(makeSkeleton(3, "Loading audit…"));
    el.dashboardAudit.replaceChildren(makeSkeleton(3, "Loading audit…"));
    return;
  }

  const rows = state.audit.length
    ? state.audit.map((entry) => cardRow(
      isSameLog(entry, state.selectedLog),
      formatAuditTitle(entry),
      formatAuditSubline(entry),
      () => selectLog(entry)
    ))
    : [makeEmptyState(hasOperatorAccess() ? "No audit entries returned." : "Audit history requires operator authentication.")];

  el.auditList.replaceChildren(...rows);
  el.dashboardAudit.replaceChildren(...(state.audit.length ? state.audit.slice(0, 3).map((entry) => cardRow(false, formatAuditTitle(entry), formatAuditSubline(entry), () => selectLog(entry))) : [makeEmptyState("No recent audit events.")]));
}

function renderWorldPreview() {
  const template = TEMPLATES[state.activeTemplate];
  const payload = buildWorldPayload(state.activeTemplate, "world-form");
  const reason = readFormReason("world-form");
  state.lastPreview = {
    path: template.path,
    payload,
    headers: redactedHeaders(buildMutationHeaders(undefined, reason))
  };
  el.requestPreview.textContent = stringifyJson(payload);
  el.headerPreview.textContent = stringifyJson(state.lastPreview.headers);
}

function renderCatalogActionPreviews() {
  const itemReason = readFormReason("item-action-form");
  const monsterReason = readFormReason("monster-action-form");
  el.itemRequestPreview.textContent = stringifyJson({
    method: "POST",
    path: API.actions.dropItem,
    headers: redactedHeaders(buildMutationHeaders(undefined, itemReason)),
    body: buildWorldPayload("drop-item", "item-action-form")
  });
  el.monsterRequestPreview.textContent = stringifyJson({
    method: "POST",
    path: API.actions.summonMonster,
    headers: redactedHeaders(buildMutationHeaders(undefined, monsterReason)),
    body: buildWorldPayload("summon-monster", "monster-action-form")
  });
}

function renderPalette() {
  const query = el.paletteSearch.value.trim().toLowerCase();
  const commands = !query
    ? paletteCommands
    : paletteCommands.filter((command) => [command.label, command.description, command.id].some((value) => value.toLowerCase().includes(query)));

  if (!commands.length) {
    el.paletteResults.replaceChildren(makeEmptyState("No commands match that query."));
    return;
  }

  el.paletteResults.replaceChildren(...commands.map((command) => cardRow(false, command.label, command.description, () => {
    command.action();
    closePalette();
  })));
}

function renderSelectedItemActionOptions() {
  const form = document.getElementById("item-action-form");
  if (!form) {
    return;
  }

  const countInput = form.querySelector('[name="count"]');
  const durabilityInput = form.querySelector('[name="durability"]');
  const coreJewel = Boolean(state.selectedItem?.isCoreJewel);
  const stackCapacity = getStackCapacity(state.selectedItem);
  if (countInput) {
    countInput.max = String(coreJewel ? stackCapacity : 255);
    countInput.value = String(clampNumber(countInput.value, 1, Number(countInput.max), 1));
    const countLabel = countInput.closest("label")?.querySelector("span");
    if (countLabel) {
      countLabel.textContent = coreJewel ? `Jewel quantity (1-${stackCapacity})` : "Count";
    }
  }

  if (durabilityInput) {
    durabilityInput.value = coreJewel ? "0" : durabilityInput.value;
    const durabilityLabel = durabilityInput.closest("label");
    if (durabilityLabel) {
      durabilityLabel.hidden = coreJewel;
    }
  }
}

function buildWorldPayload(templateKey = state.activeTemplate, formId = "world-form") {
  const form = new FormData(document.getElementById(formId));
  const targetCharacter = firstNonEmpty(form.get("targetCharacter"), state.selectedPlayer);
  const message = String(form.get("message") || "").trim();
  const amount = String(form.get("amount") || "").trim();
  const mode = String(form.get("mode") || "add");
  const count = clampNumber(form.get("count"), 1, 20, 1);
  const radius = clampNumber(form.get("radius"), 0, 10, 3);
  const activeAi = form.get("activeAi") === "on";
  const item = state.selectedItem;
  const coreJewel = Boolean(item?.isCoreJewel);
  const itemCountMaximum = getStackCapacity(item);
  const monster = state.selectedMonster;

  switch (templateKey) {
    case "give-money":
      return { targetCharacter, amount, mode };
    case "drop-item":
      return {
        targetCharacter,
        itemGroup: item?.group ?? null,
        itemNumber: item?.number ?? null,
        durability: coreJewel
          ? 0
          : form.has("durability")
            ? clampNumber(form.get("durability"), 0, 255, 0)
            : clampNumber(item?.baseDurability, 0, 255, 0),
        count: clampNumber(form.get("count"), 1, coreJewel ? itemCountMaximum : 255, 1),
        level: clampNumber(form.get("level"), 0, 255, 0),
        radius: formId === "item-action-form"
          ? clampNumber(form.get("radius"), 0, 10, 1)
          : 1
      };
    case "summon-monster":
      return { targetCharacter, monsterNumber: monster?.number ?? null, count, activeAi, radius };
    case "teleport":
      return {
        targetCharacter,
        mapNumber: clampNumber(form.get("mapNumber"), 0, 65535, playerCoordinates()?.mapId || 0),
        x: clampNumber(form.get("x"), 0, 255, playerCoordinates()?.x || 0),
        y: clampNumber(form.get("y"), 0, 255, playerCoordinates()?.y || 0)
      };
    case "disconnect":
      return { targetCharacter };
    case "broadcast":
    default:
      return { message };
  }
}

function validateWorldPayload(templateKey, payload) {
  const requiresTarget = templateKey !== "broadcast";
  if (requiresTarget && !payload.targetCharacter) {
    return "Select an online player or enter an exact target character name.";
  }

  if (payload.targetCharacter?.length > 10) {
    return "Target character names cannot exceed 10 characters.";
  }

  switch (templateKey) {
    case "broadcast":
      if (!payload.message) {
        return "Enter a broadcast message.";
      }
      return payload.message.length <= 200 ? "" : "Broadcast messages cannot exceed 200 characters.";
    case "give-money": {
      const amount = parseCanonicalZen(payload.amount);
      if (amount === null) {
        return "Zen must be a canonical decimal value from 0 through 18446744073709551615.";
      }

      if (payload.mode === "add" && amount === 0n) {
        return "Add amount must be at least 1 Zen.";
      }

      const player = findSelectedPlayer();
      const maximum = player ? parseCanonicalZen(player.maximumInventoryMoney) : null;
      if (maximum !== null && amount > maximum) {
        return `Zen amount exceeds ${maximum.toString()} for the selected player's configured maximum.`;
      }

      if (payload.mode === "add" && player) {
        const current = parseCanonicalZen(player.currentMoney);
        if (current !== null && maximum !== null && amount > maximum - current) {
          return `Adding ${amount.toString()} Zen would exceed the selected player's configured maximum of ${maximum.toString()}.`;
        }
      }

      return "";
    }
    case "drop-item":
      if (!Number.isInteger(payload.itemGroup) || !Number.isInteger(payload.itemNumber)) {
        return "Choose an item from the catalog before executing this action.";
      }
      if (state.selectedItem?.maximumItemLevel != null && payload.level > Number(state.selectedItem.maximumItemLevel)) {
        return `Item level cannot exceed ${state.selectedItem.maximumItemLevel} for the selected item.`;
      }
      return "";
    case "summon-monster":
      return Number.isInteger(payload.monsterNumber)
        ? ""
        : "Choose a monster from the catalog before executing this action.";
    default:
      return "";
  }
}

function buildCreateAccountPayload(form, dryRun) {
  return {
    loginName: String(form.get("loginName") || "").trim(),
    password: String(form.get("password") || "").trim() || undefined,
    email: String(form.get("email") || "").trim() || undefined,
    securityCode: String(form.get("securityCode") || "").trim() || undefined,
    dryRun
  };
}

function buildCreateAccountRequest(form, dryRun) {
  return {
    path: API.accounts,
    body: buildCreateAccountPayload(form, dryRun)
  };
}

function buildUpdateAccountRequest(form, dryRun) {
  const loginName = String(form.get("loginName") || state.selectedAccount?.loginName || state.selectedAccount?.name || state.selectedAccount?.accountName || "").trim();
  const password = String(form.get("password") || "").trim();
  const operation = String(form.get("operation") || "password");
  const locked = form.get("locked") === "on";
  if (!loginName) {
    return { path: null, body: null, error: "Select an account or enter its exact login name." };
  }

  if (operation === "password") {
    if (password.length < 8 || password.length > 20) {
      return { path: null, body: null, error: "Password resets require 8-20 characters." };
    }

    return {
      path: `${API.accounts}/${encodeURIComponent(loginName)}/password`,
      body: { password, dryRun }
    };
  }

  return {
    path: `${API.accounts}/${encodeURIComponent(loginName)}/state`,
    body: {
      state: locked ? "Banned" : "Normal",
      dryRun
    }
  };
}

function redactAccountRequest(request) {
  if (!request || !request.body) {
    return request;
  }

  return {
    ...request,
    body: {
      ...request.body,
      ...(request.body.password ? { password: "••••••••" } : {}),
      ...(request.body.securityCode ? { securityCode: "••••" } : {})
    }
  };
}

function buildServerActionQuery(dryRun) {
  return { dryRun: String(Boolean(dryRun)) };
}

function buildLogsQuery(formData) {
  return {
    limit: String(clampNumber(formData.get("limit"), 1, 500, state.logFilters.limit || 100)),
    level: String(formData.get("severity") || "").trim() || undefined,
    query: String(formData.get("query") || "").trim() || undefined
  };
}

function filterLogs(entries, filters) {
  const severity = String(filters?.severity || "").toLowerCase();
  const component = String(filters?.component || "").toLowerCase();
  const query = String(filters?.query || "").toLowerCase();
  return entries.filter((entry) => {
    const entrySeverity = String(entry.severity || entry.level || entry.logLevel || "").toLowerCase();
    const entryComponent = String(entry.component || entry.source || entry.logger || entry.category || "").toLowerCase();
    const text = stringifyJson(entry).toLowerCase();
    if (severity && entrySeverity !== severity) {
      return false;
    }
    if (component && !entryComponent.includes(component) && !text.includes(component)) {
      return false;
    }
    if (query && !text.includes(query)) {
      return false;
    }
    return true;
  });
}

async function loadHealth() {
  state.loading.health = true;
  try {
    state.health = await requestJson(API.health, { auth: false });
  } catch (error) {
    state.health = { status: "unavailable", detail: error.message };
  } finally {
    state.loading.health = false;
    updateConnectionBadges();
    renderSummary();
  }
}

async function loadCapabilities() {
  state.loading.capabilities = true;
  try {
    state.capabilities = await requestJson(API.capabilities, { auth: false });
  } catch (error) {
    state.capabilities = { readEndpoints: [], mutationEndpoints: [], error: error.message };
  } finally {
    state.loading.capabilities = false;
    updatePageCapabilityBadges();
    syncLegacyFields();
    renderSummary();
  }
}

async function loadPlayers() {
  state.loading.players = true;
  try {
    const response = await requestJson(API.players);
    state.players = normalizeList(response);
    if (state.selectedPlayer && !findSelectedPlayer()) {
      state.selectedPlayer = "";
      saveStorage(STORAGE_KEYS.selectedPlayer, "");
    }
  } catch (error) {
    state.players = [];
    showToast(`Players: ${error.message}`, "error");
  } finally {
    state.loading.players = false;
    renderPlayers();
    renderPlayerDetail();
    renderSummary();
  }
}

async function loadItems(formData) {
  state.loading.items = true;
  const query = String(formData.get("query") || "").trim();
  const limit = clampNumber(formData.get("limit"), 1, 50, 20);
  try {
    const response = await requestJson(API.items, { query: { query, limit } });
    state.items = normalizeList(response);
  } catch (error) {
    state.items = [];
    showToast(`Items: ${error.message}`, "error");
  } finally {
    state.loading.items = false;
    renderItems();
    renderItemDetail();
    renderWorldPreview();
    renderCatalogActionPreviews();
    renderSummary();
  }
}

async function loadMonsters(formData) {
  state.loading.monsters = true;
  const query = String(formData.get("query") || "").trim();
  const limit = clampNumber(formData.get("limit"), 1, 50, 20);
  try {
    const response = await requestJson(API.monsters, { query: { query, limit } });
    state.monsters = normalizeList(response).sort((a, b) => (a.level ?? 0) - (b.level ?? 0));
  } catch (error) {
    state.monsters = [];
    showToast(`Monsters: ${error.message}`, "error");
  } finally {
    state.loading.monsters = false;
    renderMonsters();
    renderMonsterDetail();
    renderWorldPreview();
    renderCatalogActionPreviews();
    renderSummary();
  }
}

async function loadAccounts(formData) {
  if (!hasOperatorAccess()) {
    state.accounts = [];
    state.loading.accounts = false;
    renderAccounts();
    renderAccountDetail();
    renderAccountPreview();
    renderSummary();
    return;
  }

  state.loading.accounts = true;
  const query = String(formData.get("query") || "").trim();
  const offset = clampNumber(formData.get("offset"), 0, 1000000, 0);
  const limit = clampNumber(formData.get("limit"), 1, 100, 20);
  try {
    const response = await requestJson(API.accounts, { query: { query, offset, limit }, auth: true });
    state.accounts = normalizeList(response);
    if (state.selectedAccount) {
      state.selectedAccount = state.accounts.find((account) => isSameAccount(account, state.selectedAccount)) || null;
      saveStorage(STORAGE_KEYS.selectedAccount, state.selectedAccount ? JSON.stringify(state.selectedAccount) : "");
    }
  } catch (error) {
    state.accounts = [];
    showToast(`Accounts: ${error.message}`, "error");
  } finally {
    state.loading.accounts = false;
    renderAccounts();
    renderAccountDetail();
    renderAccountPreview();
    renderSummary();
  }
}

async function loadServers() {
  state.loading.servers = true;
  try {
    const response = await requestJson(API.servers);
    state.servers = normalizeList(response);
    if (state.selectedServer) {
      state.selectedServer = state.servers.find((server) => isSameServer(server, state.selectedServer)) || null;
      saveStorage(STORAGE_KEYS.selectedServer, state.selectedServer ? JSON.stringify(state.selectedServer) : "");
    }
  } catch (error) {
    state.servers = [];
    showToast(`Servers: ${error.message}`, "error");
  } finally {
    state.loading.servers = false;
    renderServers();
    renderServerDetail();
    renderServerPreview();
    renderSummary();
  }
}

async function loadEvents() {
  state.loading.events = true;
  try {
    const response = await requestJson(API.events);
    state.events = normalizeList(response);
    if (state.selectedEvent) {
      state.selectedEvent = state.events.find((event) => event.key === state.selectedEvent.key) || null;
    }
  } catch (error) {
    state.events = [];
    showToast(`Events: ${error.message}`, "error");
  } finally {
    state.loading.events = false;
    renderEvents();
    renderEventDetail();
    renderEventPreview();
    renderEventSchedulePreview();
  }
}

async function loadPlugIns() {
  state.loading.plugins = true;
  try {
    const response = await requestJson(API.plugins);
    state.plugins = normalizeList(response);
    if (state.selectedPlugin) {
      state.selectedPlugin = state.plugins.find((plugin) => plugin.typeId === state.selectedPlugin.typeId) || null;
    }
    syncExtensionPointOptions();
  } catch (error) {
    state.plugins = [];
    showToast(`Plugins: ${error.message}`, "error");
  } finally {
    state.loading.plugins = false;
    renderPlugIns();
    renderPlugInDetail();
  }
}

async function loadPlugInConfiguration(plugin) {
  if (!plugin?.hasCustomConfiguration) {
    state.plugInConfiguration = null;
    renderPlugInConfiguration();
    return;
  }

  state.loading.plugInConfiguration = true;
  renderPlugInConfiguration();
  try {
    state.plugInConfiguration = await requestJson(API.plugInConfiguration(plugin.typeId));
  } catch (error) {
    state.plugInConfiguration = null;
    showToast(`Plugin configuration: ${error.message}`, "error");
  } finally {
    state.loading.plugInConfiguration = false;
    renderPlugInConfiguration();
  }
}

async function loadLogs(formData) {
  const nextFilters = {
    severity: String(formData.get("severity") || "").trim(),
    component: String(formData.get("component") || "").trim(),
    query: String(formData.get("query") || "").trim(),
    limit: clampNumber(formData.get("limit"), 1, 500, state.logFilters.limit || 100)
  };
  state.logFilters = nextFilters;
  saveStorage(STORAGE_KEYS.logFilters, JSON.stringify(nextFilters));
  if (!hasOperatorAccess()) {
    state.logs = [];
    state.loading.logs = false;
    renderLogs();
    renderLogDetail();
    renderSummary();
    return;
  }

  state.loading.logs = true;
  try {
    const response = await requestJson(API.logs, { query: buildLogsQuery(formData), auth: true });
    state.logs = normalizeList(response);
    if (state.selectedLog && !state.logs.some((entry) => isSameLog(entry, state.selectedLog))) {
      state.selectedLog = null;
      saveStorage(STORAGE_KEYS.selectedLog, "");
    }
  } catch (error) {
    state.logs = [];
    showToast(`Logs: ${error.message}`, "error");
  } finally {
    state.loading.logs = false;
    renderLogs();
    renderLogDetail();
    renderSummary();
  }
}

async function loadAudit() {
  if (!hasOperatorAccess()) {
    state.audit = [];
    state.loading.audit = false;
    renderAudit();
    renderSummary();
    return;
  }

  state.loading.audit = true;
  try {
    const response = await requestJson(API.audit, { query: { limit: 50 }, auth: true });
    state.audit = normalizeList(response);
  } catch (error) {
    state.audit = [];
  } finally {
    state.loading.audit = false;
    renderAudit();
    renderSummary();
  }
}

// ---------------------------------------------------------------------------
// Live Map and Spot Editor
//
// Both pages render through the shared canvas view in livemap.js and poll the
// snapshot endpoint while their page is visible. state.map holds the live map
// selection, state.spot the spot editor selection.
// ---------------------------------------------------------------------------

function initMapViews() {
  mapViews.livemap = createMapView(el.livemapCanvas, {
    onTerrainClick: (tile) => onLiveMapTerrainClick(tile),
    onObjectClick: (object) => selectMapObject("map", object),
    onHoverChange: (hover) => renderHoverHint(el.mapHover, hover, liveMapHintText()),
    onContextMenu: (context) => openMapContextMenu("map", context)
  });

  mapViews.spots = createMapView(el.spotsCanvas, {
    onTerrainClick: (tile) => onSpotTerrainClick(tile),
    onSpotClick: (area) => onSpotAreaClick(area),
    onSpotDragStart: (area) => onSpotDragStart(area),
    onSpotDragEnd: (area, tile) => onSpotDragEnd(area, tile),
    onObjectClick: (object) => selectMapObject("spot", object),
    onHoverChange: (hover) => renderHoverHint(el.spotHover, hover, spotHintText()),
    onContextMenu: (context) => openMapContextMenu("spot", context)
  });

  applyMapControlsFromState();
  applySpotControlsFromState();
}

/** Writes the persisted selections back into the two control forms. */
function applyMapControlsFromState() {
  const form = el.mapControls;
  form.elements.refreshMs.value = String(state.map.refreshMs ?? 1000);
  form.elements.highlight.value = state.map.highlight || "";
  if (form.elements.teleportMode) {
    form.elements.teleportMode.checked = Boolean(state.map.teleportMode);
  }
  for (const [key, value] of Object.entries(state.map.toggles)) {
    if (form.elements[key]) {
      form.elements[key].checked = Boolean(value);
    }
  }
  mapViews.livemap?.setToggles(state.map.toggles);
  mapViews.livemap?.setHighlightedName(state.map.highlight);
  mapViews.livemap?.setTerrainOnlyClicks(state.map.teleportMode);
}

function applySpotControlsFromState() {
  const form = el.spotControls;
  form.elements.refreshMs.value = String(state.spot.refreshMs ?? 2000);
  for (const [key, value] of Object.entries(state.spot.toggles)) {
    if (form.elements[key]) {
      form.elements[key].checked = Boolean(value);
    }
  }
  mapViews.spots?.setToggles(state.spot.toggles);
}

function persistMapView() {
  saveStorage(STORAGE_KEYS.mapView, JSON.stringify({
    serverId: state.map.serverId,
    mapNumber: state.map.mapNumber,
    discriminator: state.map.discriminator,
    refreshMs: state.map.refreshMs,
    highlight: state.map.highlight,
    teleportMode: state.map.teleportMode,
    toggles: state.map.toggles
  }));
}

function persistSpotView() {
  saveStorage(STORAGE_KEYS.spotView, JSON.stringify({
    serverId: state.spot.serverId,
    mapNumber: state.spot.mapNumber,
    discriminator: state.spot.discriminator,
    refreshMs: state.spot.refreshMs,
    toggles: state.spot.toggles
  }));
}

function onMapControlsChanged() {
  const form = el.mapControls;
  const previousKey = mapSelectionKey(state.map);
  state.map.serverId = maybeNumber(form.elements.serverId.value);
  applyMapSelection(state.map, form.elements.mapNumber.value);
  state.map.refreshMs = Number(form.elements.refreshMs.value) || 0;
  state.map.highlight = form.elements.highlight.value || "";
  state.map.teleportMode = form.elements.teleportMode?.checked ?? false;
  state.map.toggles = readToggles(form);

  mapViews.livemap.setToggles(state.map.toggles);
  mapViews.livemap.setHighlightedName(state.map.highlight);
  mapViews.livemap.setTerrainOnlyClicks(state.map.teleportMode);
  persistMapView();

  if (mapSelectionKey(state.map) !== previousKey) {
    state.map.snapshot = null;
    state.map.selectedObject = null;
    mapViews.livemap.clear();
    // Keep the Spot Editor on the same map, then refresh both selects.
    syncSelectionToOtherScope("map");
    renderMapSelectors();
    loadMapTerrain("map");
    refreshMapSnapshot("map");
    loadSpawnAreas();
  }

  renderMapPanels();
  syncMapPolling();
}

function onSpotControlsChanged() {
  const form = el.spotControls;
  const previousKey = mapSelectionKey(state.spot);
  state.spot.serverId = maybeNumber(form.elements.serverId.value);
  applyMapSelection(state.spot, form.elements.mapNumber.value);
  state.spot.refreshMs = Number(form.elements.refreshMs.value) || 0;
  state.spot.toggles = readToggles(form);

  mapViews.spots.setToggles(state.spot.toggles);
  persistSpotView();
  renderSpawnAreas();

  if (mapSelectionKey(state.spot) !== previousKey) {
    state.spot.snapshot = null;
    state.spot.selectedObject = null;
    state.spot.pendingSpot = null;
    state.spot.lastPreview = null;
    mapViews.spots.clear();
    // Keep the Live Map on the same map, then refresh both selects.
    syncSelectionToOtherScope("spot");
    renderMapSelectors();
    loadMapTerrain("spot");
    refreshMapSnapshot("spot");
    loadSpawnAreas();
  }

  renderMapPanels();
  renderSpotPreview();
  syncMapPolling();
}

function readToggles(form) {
  return {
    players: form.elements.players?.checked ?? true,
    mobs: form.elements.mobs?.checked ?? true,
    invasionMobs: form.elements.invasionMobs?.checked ?? true,
    npcs: form.elements.npcs?.checked ?? true,
    names: form.elements.names?.checked ?? false,
    // Only the Spot Editor has these; the Live Map keeps them on.
    spotNormal: form.elements.spotNormal?.checked ?? true,
    spotHot: form.elements.spotHot?.checked ?? true,
    spotOther: form.elements.spotOther?.checked ?? true
  };
}

// The map option values encode "number:discriminator", because several definitions can share a number.
function mapOptionValue(map) {
  return `${map.number}:${map.discriminator ?? 0}`;
}

function applyMapSelection(target, optionValue) {
  const [number, discriminator] = String(optionValue || "").split(":");
  // A blank value means "no map available". It must stay null: Number("") is 0,
  // which would silently select Lorencia.
  target.mapNumber = String(number ?? "").trim() === "" ? null : maybeNumber(number);
  target.discriminator = discriminator === undefined || discriminator === "" ? null : maybeNumber(discriminator);
}

function mapSelectionKey(selection) {
  return `${selection.serverId}:${selection.mapNumber}:${selection.discriminator ?? ""}`;
}

/**
 * Mirrors the selected server and map from one map page onto the other, so the Spot Editor always
 * shows the spawn areas of the map being viewed on the Live Map, and vice versa.
 *
 * Only the selection is shared. The refresh interval and the visibility toggles stay per page,
 * because they are view preferences rather than a statement about which map is being inspected.
 *
 * @returns {boolean} whether the other page had to be invalidated.
 */
function syncSelectionToOtherScope(fromScope) {
  const from = fromScope === "map" ? state.map : state.spot;
  const to = fromScope === "map" ? state.spot : state.map;
  if (mapSelectionKey(to) === mapSelectionKey(from)) {
    return false;
  }

  to.serverId = from.serverId;
  to.mapNumber = from.mapNumber;
  to.discriminator = from.discriminator;
  to.snapshot = null;
  to.selectedObject = null;
  to.terrainKey = "";
  (fromScope === "map" ? mapViews.spots : mapViews.livemap)?.clear();

  if (to === state.spot) {
    // Drop the spawn areas of the previous map; setPage/loadSpawnAreas refetches them.
    to.spawnAreas = [];
    to.pendingSpot = null;
    to.lastPreview = null;
  }

  persistMapView();
  persistSpotView();
  return true;
}

function onSpotFormChanged(event) {
  disarmSpotMove();
  const form = el.spotCreateForm;
  if (event?.target?.name === "spotType") {
    form.elements.quantity.value = String(SPOT_QUANTITIES[form.elements.spotType.value] ?? SPOT_QUANTITIES.normal);
  }

  const centerX = optionalTile(form.elements.centerX.value);
  const centerY = optionalTile(form.elements.centerY.value);
  const radius = clampNumber(form.elements.radius.value, 0, 64, 5);
  if (centerX === null || centerY === null) {
    state.spot.pendingSpot = null;
  } else {
    state.spot.pendingSpot = computeSpotBox(centerX, centerY, radius);
  }

  // Any change invalidates the previous preview, so the create button needs a fresh one.
  state.spot.lastPreview = null;
  mapViews.spots.setPendingSpot(state.spot.pendingSpot);
  renderSpotPreview();
}

/**
 * Click-to-teleport, like the legacy live map: with a character chosen, clicking a tile moves them
 * there. It still goes through the audited dry-run then execute path, so the action is validated by
 * the runtime and recorded in the audit journal.
 *
 * A click never navigates away from the Live Map, in either click mode. Without a chosen character
 * there is nobody to move, so the click only prefills the manual form and says what is missing.
 */
async function onLiveMapTerrainClick(tile) {
  if (state.map.mapNumber === null) {
    showToast("Select a map first.", "warn");
    return;
  }

  const target = resolveTeleportTarget();
  if (!target) {
    // Deliberately stays on the Live Map: being thrown onto another page after clicking the map is
    // disorienting. The form is prefilled anyway, so the manual path is one nav click away.
    prefillTeleportForm(tile);
    const candidates = (state.map.snapshot?.players || []).map((player) => player.name);
    const hint = candidates.length > 1
      ? `Several players are here (${candidates.slice(0, 4).join(", ")}). Click one on the map or in "Players on this map" to choose who moves.`
      : `No player is on this map. Log a character in, or name one in the World Actions teleport form.`;
    showToast(`Tile ${tile.x}/${tile.y} set. ${hint}`, "warn");
    return;
  }

  // Keep the global selection in step, so the roster and the action forms agree with the click.
  if (state.selectedPlayer !== target) {
    state.selectedPlayer = target;
    saveStorage(STORAGE_KEYS.selectedPlayer, target);
    mirrorSelectedCharacters(true);
  }

  if (!hasOperatorAccess()) {
    showToast(authenticationHint("teleport"), "warn");
    return;
  }

  prefillTeleportForm(tile);
  const payload = { targetCharacter: target, mapNumber: state.map.mapNumber, x: tile.x, y: tile.y };
  const reason = firstNonEmpty(state.reason, `MuControl live map: teleport ${target}`);
  await executeWorldAction("teleport", payload, reason);
  await refreshMapSnapshot("map");
}

/**
 * Who a map click should teleport, in order of how explicit the choice is: the object selected on
 * the map, then the global player selection, then whatever name is already typed in the teleport
 * form. The form is included because typing a name there is an explicit choice of target, and
 * ignoring it made a click report "no player is selected" while the name sat right there.
 */
function resolveTeleportTarget() {
  if (state.map.selectedObject?.kind === "player") {
    return state.map.selectedObject.name;
  }

  const formTarget = document.getElementById("world-form")?.elements?.targetCharacter?.value;
  const explicit = firstNonEmpty(state.selectedPlayer, formTarget);
  if (explicit) {
    return explicit;
  }

  // Exactly one player on the map being viewed: there is nobody else it could mean, so requiring an
  // explicit pick would be busywork. With several players the choice stays with the operator.
  const players = state.map.snapshot?.players || [];
  return players.length === 1 ? players[0].name : "";
}

/** Mirrors the clicked tile into the World Actions teleport form, so the manual path stays usable. */
function prefillTeleportForm(tile) {
  const form = document.getElementById("world-form");
  setTemplate("teleport");
  if (form.elements.mapNumber) {
    form.elements.mapNumber.value = String(state.map.mapNumber);
  }
  if (form.elements.x) {
    form.elements.x.value = String(tile.x);
  }
  if (form.elements.y) {
    form.elements.y.value = String(tile.y);
  }
  renderWorldPreview();
}

/** Radius to preview/move an armed spot with, derived from its current box (capped like the server). */
function armedSpotRadius(area) {
  return Math.min(64, Math.max(Math.ceil(Math.abs(area.x2 - area.x1) / 2), Math.ceil(Math.abs(area.y2 - area.y1) / 2)));
}

function onSpotTerrainClick(tile) {
  if (state.spot.interactionMode === "moving-existing" && state.spot.armedMoveArea) {
    const area = state.spot.armedMoveArea;
    const radius = armedSpotRadius(area);
    const box = computeSpotBox(tile.x, tile.y, radius);
    state.spot.pendingMove = box;
    mapViews.spots.setPendingMove(box);
    openConfirmForSpotMove(area, tile, radius);
    return;
  }

  if (state.spot.interactionMode !== "placing-new") {
    // Not armed: a click on empty terrain does nothing until "Place on map" is pressed.
    return;
  }

  const form = el.spotCreateForm;
  form.elements.centerX.value = String(tile.x);
  form.elements.centerY.value = String(tile.y);
  onSpotFormChanged();
}

/** Arms an existing spot for a move, or disarms it if the same spot is clicked again. */
function onSpotAreaClick(area) {
  setPage("spots");
  if (state.spot.interactionMode === "moving-existing" && state.spot.armedMoveArea?.id === area.id) {
    disarmSpotMove();
    return;
  }

  armSpotMove(area);
}

function armSpotMove(area) {
  state.spot.interactionMode = "moving-existing";
  state.spot.armedMoveArea = area;
  state.spot.pendingMove = null;
  state.spot.pendingSpot = null;
  mapViews.spots.setPendingSpot(null);
  mapViews.spots.setArmedSpawnArea(area.id);
  mapViews.spots.setPendingMove(null);
  renderSpotPlacementToggle();
  el.spotHover.textContent = spotHintText();
}

/** Picking up a spot with the mouse: arm it the same way a click would. */
function onSpotDragStart(area) {
  setPage("spots");
  armSpotMove(area);
}

/** Dropping: dropping back onto the same spot cancels, anywhere else previews the drop tile and confirms. */
function onSpotDragEnd(area, tile) {
  if (tile.x >= Math.min(area.x1, area.x2) && tile.x <= Math.max(area.x1, area.x2)
    && tile.y >= Math.min(area.y1, area.y2) && tile.y <= Math.max(area.y1, area.y2)) {
    disarmSpotMove();
    return;
  }

  const radius = armedSpotRadius(area);
  state.spot.pendingMove = computeSpotBox(tile.x, tile.y, radius);
  mapViews.spots.setPendingMove(state.spot.pendingMove);
  openConfirmForSpotMove(area, tile, radius);
}

/** Cancels move mode, falling back to "placing-new" if a monster is still selected. */
function disarmSpotMove() {
  if (state.spot.interactionMode !== "moving-existing") {
    return;
  }
  state.spot.interactionMode = "idle";
  state.spot.armedMoveArea = null;
  state.spot.pendingMove = null;
  mapViews.spots?.setArmedSpawnArea(null);
  mapViews.spots?.setPendingMove(null);
  if (el.spotHover) {
    el.spotHover.textContent = spotHintText();
  }
}

/** Arms "click the map to place a spot" - requires a monster to already be selected. */
function armSpotPlacement() {
  if (!state.selectedSpotMonster) {
    showToast("Pick a monster first.", "warn");
    return;
  }
  disarmSpotMove();
  state.spot.interactionMode = "placing-new";
  renderSpotPlacementToggle();
  if (el.spotHover) {
    el.spotHover.textContent = spotHintText();
  }
}

/** Cancels "click the map to place a spot" without touching the selected monster. */
function disarmSpotPlacement() {
  if (state.spot.interactionMode === "placing-new") {
    state.spot.interactionMode = "idle";
  }
  renderSpotPlacementToggle();
  if (el.spotHover) {
    el.spotHover.textContent = spotHintText();
  }
}

function toggleSpotPlacement() {
  if (state.spot.interactionMode === "placing-new") {
    disarmSpotPlacement();
  } else {
    armSpotPlacement();
  }
}

function renderSpotPlacementToggle() {
  const button = el.spotPlacementToggle;
  if (!button) {
    return;
  }
  const armed = state.spot.interactionMode === "placing-new";
  button.disabled = !state.selectedSpotMonster;
  button.textContent = armed ? "Cancel placement" : "Place on map";
  button.className = armed ? "accent-button" : "ghost-button";
}

function selectMapObject(scope, object) {
  const slice = scope === "map" ? state.map : state.spot;
  slice.selectedObject = object;
  const view = scope === "map" ? mapViews.livemap : mapViews.spots;
  view.setSelectedObject(object?.key || null);

  if (scope === "map" && object?.kind === "player" && object.name) {
    // Reuse the global player selection so the world-action forms follow along.
    state.selectedPlayer = object.name;
    saveStorage(STORAGE_KEYS.selectedPlayer, state.selectedPlayer);
    mirrorSelectedCharacters(true);
  }

  renderMapPanels();
}

/** What a click does right now, which depends on the teleport-mode toggle. */
function liveMapHintText() {
  const selected = resolveTeleportTarget();

  if (state.map.teleportMode) {
    return selected
      ? `Teleport mode: click any tile to move ${selected} there, even over a mob. Right-click for actions.`
      : `Teleport mode: choose a character from "Players on this map" first, then click any tile. Right-click for actions.`;
  }

  return selected
    ? `Click a tile to teleport ${selected} there, or click another player to select them. Right-click for actions.`
    : "Click a player to select them, then click a tile to teleport them there. Right-click for actions.";
}

/** What a click on the Spot Editor map does right now, which depends on interactionMode. */
function spotHintText() {
  if (state.spot.interactionMode === "moving-existing") {
    const name = state.spot.armedMoveArea?.monsterName;
    return name
      ? `Click a destination tile to preview moving ${name}, or click the armed spot again to cancel.`
      : "Click a destination tile to preview the move, or click the armed spot again to cancel.";
  }
  if (state.spot.interactionMode === "placing-new" && state.selectedSpotMonster) {
    return `Click the map to place a spot of ${state.selectedSpotMonster.name} — or drag an existing spot to move it.`;
  }
  if (state.selectedSpotMonster) {
    return `Press "Place on map" to place a spot of ${state.selectedSpotMonster.name} — or drag an existing spot to move it.`;
  }
  return "Pick a monster, then press \"Place on map\" — or drag an existing spot to move it.";
}

function renderHoverHint(target, hover, fallback) {
  if (!target) {
    return;
  }
  if (!hover) {
    target.textContent = fallback;
    return;
  }

  const tile = hover.tile ? `x ${hover.tile.x} / y ${hover.tile.y}` : "";
  target.textContent = hover.name ? `${hover.name} — ${tile}` : (tile || fallback);
}

async function loadMaps() {
  state.loading.maps = true;
  try {
    const response = await requestJson(API.maps);
    state.maps = normalizeList(response);
  } catch (error) {
    state.maps = [];
  } finally {
    state.loading.maps = false;
    renderMapSelectors();
  }
}

/** Fills the server and map selects, defaulting to the first live map on the first server. */
function renderMapSelectors() {
  const servers = state.servers.length
    ? state.servers.map((server) => ({ id: server.serverId, label: `${server.serverId} — ${server.description || "Game server"}` }))
    : [{ id: 0, label: "0 — Game server" }];

  for (const [scope, serverSelect, mapSelect] of [
    ["map", el.mapServerOptions, el.mapMapOptions],
    ["spot", el.spotServerOptions, el.spotMapOptions]
  ]) {
    const slice = scope === "map" ? state.map : state.spot;

    serverSelect.replaceChildren(...servers.map((server) => {
      const option = document.createElement("option");
      option.value = String(server.id);
      option.textContent = server.label;
      return option;
    }));

    if (slice.serverId === null || !servers.some((server) => server.id === slice.serverId)) {
      slice.serverId = servers[0].id;
    }
    serverSelect.value = String(slice.serverId);

    const maps = state.maps.length ? state.maps : [];
    mapSelect.replaceChildren(...maps.map((map) => {
      const option = document.createElement("option");
      option.value = mapOptionValue(map);
      const live = (map.live || []).find((entry) => entry.serverId === slice.serverId);
      const liveLabel = live ? ` · ${live.playerCount}p / ${live.npcCount}n` : " · not loaded";
      const discriminatorLabel = map.discriminator ? ` (#${map.discriminator})` : "";
      option.textContent = `${map.number} — ${map.name}${discriminatorLabel}${liveLabel}`;
      return option;
    }));

    if (maps.length === 0) {
      mapSelect.replaceChildren(new Option("No maps available", ""));
      continue;
    }

    const current = maps.find((map) => map.number === slice.mapNumber
      && (slice.discriminator === null || (map.discriminator ?? 0) === slice.discriminator));
    const fallback = maps.find((map) => (map.live || []).some((entry) => entry.serverId === slice.serverId)) || maps[0];
    const selected = current || fallback;
    slice.mapNumber = selected.number;
    slice.discriminator = selected.discriminator ?? null;
    mapSelect.value = mapOptionValue(selected);
  }

  // Both pages always inspect the same map. Persisted selections can disagree across reloads, so
  // the Spot Editor is aligned to the Live Map here.
  if (mapSelectionKey(state.spot) !== mapSelectionKey(state.map) && state.map.mapNumber !== null) {
    state.spot.serverId = state.map.serverId;
    state.spot.mapNumber = state.map.mapNumber;
    state.spot.discriminator = state.map.discriminator;
    state.spot.spawnAreas = [];
    state.spot.terrainKey = "";
    el.spotServerOptions.value = String(state.spot.serverId);
    el.spotMapOptions.value = `${state.spot.mapNumber}:${state.spot.discriminator ?? 0}`;
    persistSpotView();
  }
}

async function loadMapTerrain(scope) {
  const slice = scope === "map" ? state.map : state.spot;
  const view = scope === "map" ? mapViews.livemap : mapViews.spots;
  if (slice.serverId === null || slice.mapNumber === null) {
    return;
  }

  const key = mapSelectionKey(slice);
  if (slice.terrainKey === key) {
    return;
  }

  try {
    const response = await requestJson(API.mapTerrain(slice.serverId, slice.mapNumber), {
      query: slice.discriminator === null ? undefined : { discriminator: slice.discriminator }
    });
    slice.terrainKey = key;
    view.setTerrain(response?.pngBase64);
  } catch (error) {
    slice.terrainKey = "";
    view.setTerrain(null);
    showToast(`Map terrain: ${error.message}`, "error");
  }
}

async function refreshMapSnapshot(scope, { quiet = true } = {}) {
  const slice = scope === "map" ? state.map : state.spot;
  const view = scope === "map" ? mapViews.livemap : mapViews.spots;
  if (slice.serverId === null || slice.mapNumber === null) {
    return;
  }

  try {
    const response = await requestJson(API.mapObjects(slice.serverId, slice.mapNumber), {
      query: slice.discriminator === null ? undefined : { discriminator: slice.discriminator }
    });
    slice.snapshot = response;
    slice.snapshotError = null;
    view.setSnapshot(response, { interpolationMs: slice.refreshMs || 1000 });
  } catch (error) {
    slice.snapshot = null;
    slice.snapshotError = error.message;
    if (!quiet) {
      showToast(`Map objects: ${error.message}`, "error");
    }
  } finally {
    renderMapPanels();
  }
}

/** Starts or stops the snapshot timer so it only runs for the visible map page. */
function syncMapPolling() {
  const scope = state.selectedPage === "livemap" ? "map" : (state.selectedPage === "spots" ? "spot" : null);
  if (mapPollHandle) {
    window.clearInterval(mapPollHandle);
    mapPollHandle = 0;
  }

  if (!scope || document.hidden) {
    return;
  }

  const slice = scope === "map" ? state.map : state.spot;
  loadMapTerrain(scope);
  refreshMapSnapshot(scope);

  const interval = Number(slice.refreshMs) || 0;
  if (interval <= 0) {
    return;
  }

  mapPollHandle = window.setInterval(async () => {
    // Skip a tick rather than queueing requests when the runtime is slow.
    if (mapPollInFlight) {
      return;
    }
    mapPollInFlight = true;
    try {
      await refreshMapSnapshot(scope);
    } finally {
      mapPollInFlight = false;
    }
  }, interval);
}

function renderMapPanels() {
  renderMapPanel("map", el.mapTitle, el.mapCounts);
  renderMapPanel("spot", el.spotMapTitle, el.spotMapCounts);
  renderMapObjectDetail();
  renderMapPlayers();
}

function renderMapPanel(scope, titleTarget, countsTarget) {
  const slice = scope === "map" ? state.map : state.spot;
  // Match the discriminator too: several definitions can share a map number (Crywolf states).
  const map = state.maps.find((entry) => entry.number === slice.mapNumber
    && (slice.discriminator === null || (entry.discriminator ?? 0) === slice.discriminator));
  titleTarget.textContent = map
    ? `${map.name} (map ${map.number}) on server ${slice.serverId}`
    : "No map selected";

  const counts = slice.snapshot?.counts;
  if (counts) {
    countsTarget.textContent = `Players ${counts.players} · Mobs ${counts.monsters} · Invasion ${counts.invasionMonsters} · NPCs ${counts.npcs}`;
  } else {
    countsTarget.textContent = slice.snapshotError || "No snapshot yet";
  }
}

function renderMapObjectDetail() {
  const object = state.map.selectedObject;
  if (!object) {
    el.mapObjectDetail.replaceChildren(makeEmptyState("Click an object on the map to inspect it."));
    setDisabled('[data-command="map-teleport-selected"]', true);
    if (el.mapHover) {
      el.mapHover.textContent = liveMapHintText();
    }
    return;
  }

  const pairs = object.kind === "player"
    ? [
      ["Kind", "Player"],
      ["Name", object.name],
      ["Runtime id", object.id],
      ["Level", object.level],
      ["Class", object.characterClass],
      ["Position", `${object.x} / ${object.y}`],
      ["Facing", object.direction],
      ["Health", `${object.currentHealth} / ${object.maximumHealth}`]
    ]
    : [
      ["Kind", object.objectKind],
      ["Name", object.name],
      ["Monster number", object.monsterNumber],
      ["Runtime id", object.id],
      ["Invasion", object.isInvasion],
      ["Position", `${object.x} / ${object.y}`],
      ["Facing", object.direction],
      ["Health", `${object.currentHealth} / ${object.maximumHealth}`]
    ];

  el.mapObjectDetail.replaceChildren(renderKeyValueCard(object, pairs));
  setDisabled('[data-command="map-teleport-selected"]', object.kind !== "player");

  // The hint names the selected player, so refresh it whenever the selection changes.
  if (el.mapHover) {
    el.mapHover.textContent = liveMapHintText();
  }
}

function renderMapPlayers() {
  const players = state.map.snapshot?.players || [];
  el.mapPlayerCount.textContent = String(players.length);
  const rows = players.length
    ? players.map((player) => cardRow(
      state.map.selectedObject?.key === `p${player.id}`,
      `${player.name} · Lv ${player.level}`,
      `${player.characterClass || "Unknown class"} · x ${player.x} / y ${player.y} · HP ${player.currentHealth}/${player.maximumHealth}`,
      () => selectMapObject("map", { key: `p${player.id}`, kind: "player", ...player })
    ))
    : [makeEmptyState(state.map.snapshotError || "No players on this map.")];
  el.mapPlayersList.replaceChildren(...rows);
}

async function loadSpotMonsters(query) {
  state.loading.spotMonsters = true;
  try {
    const response = await requestJson(API.monsters, { query: { query: query || "", limit: 1000 } });
    state.spotMonsters = normalizeList(response).sort((a, b) => (a.level ?? 0) - (b.level ?? 0));
  } catch (error) {
    state.spotMonsters = [];
  } finally {
    state.loading.spotMonsters = false;
    renderSpotMonsters();
    renderSpotMonsterDetail();
  }
}

function renderSpotMonsters() {
  if (state.loading.spotMonsters && !state.spotMonsters.length) {
    el.spotMonsterList.replaceChildren(makeSkeleton(3, "Loading monsters…"));
    return;
  }

  const rows = state.spotMonsters.length
    ? state.spotMonsters.map((monster) => cardRow(
      isSameEntity(monster, state.selectedSpotMonster),
      `#${monster.number} · ${monster.name} · Lv ${monster.level}`,
      formatNaturalSpawnSummary(monster),
      () => selectSpotMonster(monster)
    ))
    : [makeEmptyState("No monsters matched the query.")];

  el.spotMonsterList.replaceChildren(...rows);
  el.spotMonsterName.textContent = state.selectedSpotMonster
    ? `#${state.selectedSpotMonster.number} ${state.selectedSpotMonster.name}`
    : "No monster selected";
}

/**
 * Maps that have no live spot for this monster yet, but where it officially belongs per the
 * OpenMU Season 6 seed data (Version075/Maps + VersionSeasonSix/Maps/Elvenland.cs). Used as a
 * placement hint only - it does not create any spot.
 */
const OFFICIAL_MONSTER_MAP_HINTS = {
  0: "Lorencia", 1: "Lorencia", 2: "Lorencia", 3: "Lorencia", 4: "Lorencia", 6: "Lorencia", 7: "Lorencia",
  19: "Devias", 20: "Devias", 21: "Devias", 22: "Devias", 23: "Devias", 24: "Devias", 25: "Devias",
  26: "Noria", 27: "Noria", 28: "Noria", 29: "Noria", 30: "Noria", 31: "Noria", 32: "Noria", 33: "Noria",
  418: "Elvenland", 419: "Elvenland", 420: "Elvenland", 421: "Elvenland", 422: "Elvenland", 423: "Elvenland", 424: "Elvenland", 425: "Elvenland"
};

/** One-line summary of where a monster naturally spawns, e.g. "Devias, Tarkan (+2 more)". */
function formatNaturalSpawnSummary(monster) {
  const spawns = monster.naturalSpawns || [];
  if (spawns.length === 0) {
    const hint = OFFICIAL_MONSTER_MAP_HINTS[monster.number];
    return hint
      ? `HP ${monster.maximumHealth} · usually ${hint} (no spot placed yet)`
      : `HP ${monster.maximumHealth} · no configured spawn`;
  }

  const names = [...new Set(spawns.map((spawn) => spawn.mapName))];
  const shown = names.slice(0, 3).join(", ");
  const extra = names.length > 3 ? ` (+${names.length - 3} more)` : "";
  return `HP ${monster.maximumHealth} · ${shown}${extra}`;
}

function selectSpotMonster(monster) {
  state.selectedSpotMonster = monster;
  saveStorage(STORAGE_KEYS.spotMonster, JSON.stringify(monster));
  state.spot.lastPreview = null;
  // Picking a monster only makes placement available - it does not arm it. The operator still has
  // to press "Place on map" before a click on the map does anything.
  disarmSpotMove();
  disarmSpotPlacement();
  renderSpotMonsters();
  renderSpotMonsterDetail();
  renderSpotPreview();
}

function renderSpotMonsterDetail() {
  const monster = state.selectedSpotMonster;
  if (!monster) {
    el.spotMonsterDetail.replaceChildren(makeEmptyState("Select the monster which the spot should spawn."));
    return;
  }

  const card = renderKeyValueCard(monster, [
    ["Number", monster.number],
    ["Name", monster.name],
    ["Level", monster.level],
    ["Maximum health", monster.maximumHealth],
    ["Attack range", monster.attackRange],
    ["Move range", monster.moveRange]
  ]);

  const spawns = monster.naturalSpawns || [];
  const section = document.createElement("div");
  section.className = "natural-spawns";
  const heading = document.createElement("p");
  heading.className = "eyebrow";
  heading.textContent = spawns.length ? "Natural spawns" : "Natural spawns — none configured";
  section.appendChild(heading);

  for (const spawn of spawns) {
    const line = document.createElement("div");
    line.className = "detail-line";
    const name = document.createElement("span");
    name.textContent = `${spawn.mapName} (${spawn.mapNumber})`;
    const detail = document.createElement("span");
    const trigger = spawn.spawnTrigger && spawn.spawnTrigger !== "Automatic" ? ` · ${spawn.spawnTrigger}` : "";
    detail.textContent = `x ${spawn.x1}-${spawn.x2}, y ${spawn.y1}-${spawn.y2} · qty ${spawn.quantity}${trigger}`;
    line.append(name, detail);
    section.appendChild(line);
  }

  const wrapper = document.createElement("div");
  wrapper.append(card, section);
  el.spotMonsterDetail.replaceChildren(wrapper);
}

async function loadSpawnAreas() {
  if (state.spot.mapNumber === null) {
    state.spot.spawnAreas = [];
    renderSpawnAreas();
    return;
  }

  state.loading.spawnAreas = true;
  try {
    const response = await requestJson(API.mapSpawnAreas(state.spot.mapNumber), {
      query: state.spot.discriminator === null ? undefined : { discriminator: state.spot.discriminator }
    });
    state.spot.spawnAreas = normalizeList(response);
  } catch (error) {
    state.spot.spawnAreas = [];
    showToast(`Spawn areas: ${error.message}`, "error");
  } finally {
    state.loading.spawnAreas = false;
    renderSpawnAreas();
  }
}

const SPOT_KIND_LABELS = { normal: "Normal", hot: "Hot", other: "Original" };

function renderSpawnAreas() {
  const all = state.spot.spawnAreas || [];
  const toggles = state.spot.toggles;
  // The list mirrors the map: a hidden spot kind is hidden in both places.
  const areas = all.filter((area) => {
    const kind = classifySpot(area);
    if (kind === "normal") {
      return toggles.spotNormal !== false;
    }
    if (kind === "hot") {
      return toggles.spotHot !== false;
    }
    return toggles.spotOther !== false;
  });

  el.spotExistingCount.textContent = areas.length === all.length
    ? String(all.length)
    : `${areas.length} of ${all.length}`;
  mapViews.spots?.setSpawnAreas(all);

  if (state.loading.spawnAreas && all.length === 0) {
    el.spotExistingList.replaceChildren(makeSkeleton(3, "Loading spawn areas…"));
    return;
  }

  if (all.length === 0) {
    el.spotExistingList.replaceChildren(makeEmptyState("This map has no configured monster spots."));
    return;
  }

  if (areas.length === 0) {
    el.spotExistingList.replaceChildren(makeEmptyState("Every spot kind is hidden. Enable a spot toggle above."));
    return;
  }

  const rows = areas.map((area) => {
    const row = document.createElement("div");
    row.className = "spot-row";

    const info = document.createElement("button");
    info.type = "button";
    info.className = "card-row spot-row-info";
    const trigger = area.spawnTrigger && area.spawnTrigger !== "Automatic" ? ` · ${area.spawnTrigger}` : "";
    const kind = classifySpot(area);
    info.innerHTML = `
      <span class="card-title"><span class="spot-kind is-${kind}">${escapeHtml(SPOT_KIND_LABELS[kind])}</span> ${escapeHtml(`#${area.monsterNumber} ${area.monsterName} · qty ${area.quantity}`)}</span>
      <span class="card-sub">${escapeHtml(`x ${area.x1}-${area.x2}, y ${area.y1}-${area.y2} · Lv ${area.monsterLevel}${trigger}`)}</span>
    `;
    info.addEventListener("mouseenter", () => mapViews.spots.setHighlightedSpawnArea(area.id));
    info.addEventListener("mouseleave", () => mapViews.spots.setHighlightedSpawnArea(null));
    info.addEventListener("focus", () => mapViews.spots.setHighlightedSpawnArea(area.id));
    info.addEventListener("click", () => {
      // Clicking a row loads its center and radius into the form, which makes a nearby spot easy to add.
      const centerX = Math.round((area.x1 + area.x2) / 2);
      const centerY = Math.round((area.y1 + area.y2) / 2);
      el.spotCreateForm.elements.centerX.value = String(centerX);
      el.spotCreateForm.elements.centerY.value = String(centerY);
      onSpotFormChanged();
    });

    const remove = document.createElement("button");
    remove.type = "button";
    remove.className = "ghost-button is-danger";
    remove.textContent = "Delete";
    remove.addEventListener("click", () => openConfirmForSpotDelete(area));

    row.append(info, remove);
    return row;
  });

  el.spotExistingList.replaceChildren(...rows);
}

function buildSpotPayload(dryRun) {
  const form = el.spotCreateForm;
  const monster = state.selectedSpotMonster;
  return {
    mapNumber: state.spot.mapNumber,
    discriminator: state.spot.discriminator,
    monsterNumber: monster ? monster.number : null,
    quantity: clampNumber(form.elements.quantity.value, 1, 50, SPOT_QUANTITIES.normal),
    centerX: optionalTile(form.elements.centerX.value),
    centerY: optionalTile(form.elements.centerY.value),
    radius: clampNumber(form.elements.radius.value, 0, 64, 5),
    direction: form.elements.direction.value || "Undefined",
    dryRun
  };
}

function renderSpotPreview() {
  const payload = buildSpotPayload(true);
  el.spotRequestPreview.textContent = stringifyJson({
    request: payload,
    headers: redactedHeaders(buildMutationHeaders()),
    preview: state.spot.lastPreview
  });

  const ready = Boolean(state.spot.lastPreview);
  setDisabled('[data-command="spot-create"]', !ready);
}

function validateSpotPayload(payload) {
  if (payload.mapNumber === null) {
    return "Select a map first.";
  }
  if (payload.monsterNumber === null) {
    return "Select the monster which the spot should spawn.";
  }
  if (payload.centerX === null || payload.centerY === null) {
    return "Click the map to set the center of the spot.";
  }
  return null;
}

async function runSpotDryRun() {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("create spots"), "warn");
    return;
  }

  const payload = buildSpotPayload(true);
  const validationError = validateSpotPayload(payload);
  if (validationError) {
    showToast(validationError, "warn");
    return;
  }

  const reason = firstNonEmpty(state.reason, "MuControl UI: Create monster spot");
  state.pendingActions += 1;
  renderSummary();
  try {
    const response = await requestJson(API.spawnAreas, {
      method: "POST",
      body: payload,
      headers: buildMutationHeaders(createUuid(), reason)
    });
    state.spot.lastPreview = response;
    const walkable = response?.data?.walkableTileCount;
    const liveSpawn = response?.data?.liveSpawn;
    showToast(
      `Preview valid: ${payload.quantity} mobs in x ${response?.data?.x1}-${response?.data?.x2} / y ${response?.data?.y1}-${response?.data?.y2}, ${walkable} walkable tiles${liveSpawn === false ? " (map not loaded yet, will spawn later)" : ""}.`,
      "success"
    );
  } catch (error) {
    state.spot.lastPreview = null;
    showToast(`Spot preview: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderSpotPreview();
  }
}

async function runSpotCreate() {
  if (!state.spot.lastPreview) {
    showToast("Run the preview before creating the spot.", "warn");
    return;
  }

  const payload = buildSpotPayload(false);
  const validationError = validateSpotPayload(payload);
  if (validationError) {
    showToast(validationError, "warn");
    return;
  }

  const reason = firstNonEmpty(state.reason, "MuControl UI: Create monster spot");
  state.pendingActions += 1;
  renderSummary();
  try {
    const response = await requestJson(API.spawnAreas, {
      method: "POST",
      body: payload,
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const created = response?.data;
    const outcomeWarning = mutationOutcomeWarning(response);
    showToast(
      outcomeWarning
        ? `Create spot: ${outcomeWarning}`
        : `Spot created: ${payload.quantity}x ${created?.monsterName} on ${created?.mapName}${created?.liveSpawn === false ? " (spawns when the map loads)" : ""}.`,
      outcomeWarning ? "warn" : "success"
    );
    state.spot.lastPreview = null;
    if (state.spot.interactionMode === "placing-new") {
      // Stay armed so the user can keep clicking the map to place more spots of the same monster.
      const form = el.spotCreateForm;
      form.elements.centerX.value = "";
      form.elements.centerY.value = "";
      state.spot.pendingSpot = null;
      mapViews.spots.setPendingSpot(null);
    } else {
      disarmSpotPlacement();
    }
    await loadSpawnAreas();
    await loadAudit();
    await refreshMapSnapshot("spot");
  } catch (error) {
    showToast(`Create spot: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderSpotPreview();
  }
}

/**
 * Asks to remove every live monster from the selected map. Typed confirmation is required: it clears
 * the whole map at once, including the monsters that shipped with the game.
 */
async function openConfirmForClearMonsters() {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("clear live mobs"), "warn");
    return;
  }

  if (state.spot.mapNumber === null) {
    showToast("Select a map first.", "warn");
    return;
  }

  const mapName = state.maps.find((entry) => entry.number === state.spot.mapNumber)?.name || `map ${state.spot.mapNumber}`;
  const reason = firstNonEmpty(state.reason, `MuControl spot editor: clear live mobs on ${mapName}`);

  // Preview first, so the dialog can state exactly how many monsters would go.
  let preview = null;
  try {
    preview = await requestJson(API.clearMonsters, {
      method: "POST",
      body: { serverId: state.spot.serverId, mapNumber: state.spot.mapNumber, discriminator: state.spot.discriminator, dryRun: true },
      headers: buildMutationHeaders(createUuid(), reason)
    });
  } catch (error) {
    showToast(`Clear live mobs: ${error.message}`, "error");
    return;
  }

  const count = preview?.data?.removedCount ?? 0;
  if (count === 0) {
    showToast(`${mapName} has no live monsters to remove.`, "warn");
    return;
  }

  state.confirmAction = { type: "clear-monsters", mapName, count, reason };
  el.confirmTitle.textContent = `Clear ${count} live mobs on ${mapName}`;
  el.confirmCopy.textContent = `This removes ${count} monsters from the running map, including the ones that shipped with the game. The spawn areas are kept, so they return when the server restarts. Merchants and guards are not touched. Type the map name to confirm.`;
  el.confirmPreview.textContent = stringifyJson(preview?.data ?? preview);
  el.confirmLabel.textContent = "Type the map name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
}

async function executeClearMonsters(action) {
  state.pendingActions += 1;
  renderSummary();
  try {
    const response = await requestJson(API.clearMonsters, {
      method: "POST",
      body: { serverId: state.spot.serverId, mapNumber: state.spot.mapNumber, discriminator: state.spot.discriminator, dryRun: false },
      headers: buildMutationHeaders(createUuid(), action.reason)
    });
    const removed = response?.data?.removedCount ?? 0;
    const warning = mutationOutcomeWarning(response);
    showToast(
      warning ? `Clear live mobs: ${warning}` : `Removed ${removed} live mobs from ${action.mapName}. They return on the next server restart unless their spots are deleted.`,
      warning ? "warn" : "success"
    );
    await loadAudit();
    await refreshMapSnapshot("spot");
    await refreshMapSnapshot("map");
  } catch (error) {
    showToast(`Clear live mobs: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

function openConfirmForSpotDelete(area) {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("delete spots"), "warn");
    return;
  }

  state.confirmAction = { type: "spot-delete", area };
  el.confirmTitle.textContent = `Delete spawn area of ${area.monsterName}`;
  el.confirmCopy.textContent = `This removes ${area.quantity} monster(s) from the live map and from the configuration. Type the monster name exactly to confirm.`;
  el.confirmPreview.textContent = stringifyJson({
    spawnAreaId: area.id,
    monster: `#${area.monsterNumber} ${area.monsterName}`,
    area: `x ${area.x1}-${area.x2}, y ${area.y1}-${area.y2}`,
    quantity: area.quantity
  });
  el.confirmLabel.textContent = "Type the monster name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
}

async function executeSpotDelete(area) {
  const reason = firstNonEmpty(state.reason, "MuControl UI: Delete monster spot");
  state.pendingActions += 1;
  renderSummary();
  try {
    await requestJson(API.deleteSpawnArea(area.id), {
      method: "POST",
      body: { dryRun: true },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const response = await requestJson(API.deleteSpawnArea(area.id), {
      method: "POST",
      body: { dryRun: false },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const outcomeWarning = mutationOutcomeWarning(response);
    showToast(
      outcomeWarning ? `Delete spot: ${outcomeWarning}` : `Spawn area of ${area.monsterName} deleted.`,
      outcomeWarning ? "warn" : "success"
    );
    await loadSpawnAreas();
    await loadAudit();
    await refreshMapSnapshot("spot");
  } catch (error) {
    showToast(`Delete spot: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

function openConfirmForSpotMove(area, tile, radius) {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("move spots"), "warn");
    return;
  }

  const box = computeSpotBox(tile.x, tile.y, radius);
  state.confirmAction = { type: "spot-move", area, destination: { centerX: tile.x, centerY: tile.y, radius }, box };
  el.confirmTitle.textContent = `Move spawn area of ${area.monsterName}`;
  el.confirmCopy.textContent = `This relocates ${area.quantity} monster(s) from x ${area.x1}-${area.x2}, y ${area.y1}-${area.y2} to x ${box.x1}-${box.x2}, y ${box.y1}-${box.y2}. Type the monster name exactly to confirm.`;
  el.confirmPreview.textContent = stringifyJson({
    spawnAreaId: area.id,
    monster: `#${area.monsterNumber} ${area.monsterName}`,
    from: `x ${area.x1}-${area.x2}, y ${area.y1}-${area.y2}`,
    to: `x ${box.x1}-${box.x2}, y ${box.y1}-${box.y2}`
  });
  el.confirmLabel.textContent = "Type the monster name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
}

async function executeSpotMove(area, destination) {
  const reason = firstNonEmpty(state.reason, "MuControl UI: Move monster spot");
  const payload = { centerX: destination.centerX, centerY: destination.centerY, radius: destination.radius };
  state.pendingActions += 1;
  renderSummary();
  try {
    await requestJson(API.moveSpawnArea(area.id), {
      method: "POST",
      body: { ...payload, dryRun: true },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const response = await requestJson(API.moveSpawnArea(area.id), {
      method: "POST",
      body: { ...payload, dryRun: false },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const outcomeWarning = mutationOutcomeWarning(response);
    showToast(
      outcomeWarning ? `Move spot: ${outcomeWarning}` : `Spawn area of ${area.monsterName} moved.`,
      outcomeWarning ? "warn" : "success"
    );
    disarmSpotMove();
    await loadSpawnAreas();
    await loadAudit();
    await refreshMapSnapshot("spot");
  } catch (error) {
    showToast(`Move spot: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

/**
 * Parses a tile coordinate, treating a blank field as "not set".
 * maybeNumber() cannot be used here because Number("") is 0, which would silently mean tile 0.
 */
function optionalTile(value) {
  const text = String(value ?? "").trim();
  if (!text) {
    return null;
  }
  const numeric = Number(text);
  return Number.isFinite(numeric) ? Math.max(0, Math.min(255, Math.trunc(numeric))) : null;
}

/**
 * Builds an actionable message for a blocked mutation. The usual cause is an API base which does not
 * match the page origin, because the loopback session is only issued for same-origin requests.
 */
function authenticationHint(action) {
  const base = state.apiBase.trim();
  if (base && base !== location.origin) {
    return `Cannot ${action}: the API base "${base}" is not this page's origin (${location.origin}), so the local session cannot be issued. Clear the API base field, or set it to ${location.origin}.`;
  }
  return `Cannot ${action}: no operator authentication. Reload the page to obtain a local session, or set an operator token in Settings.`;
}

// ---------------------------------------------------------------------------
// Right-click context menu on the map: act on exactly what was clicked.
// ---------------------------------------------------------------------------

function closeMapContextMenu() {
  const menu = el.mapContextMenu;
  if (menu) {
    menu.hidden = true;
    menu.replaceChildren();
  }
}

/**
 * Opens the context menu for whatever is under the cursor: a live mob, the spot rectangles covering
 * the tile, or just the tile itself.
 *
 * @param {"map"|"spot"} scope which page the menu was opened from.
 */
function openMapContextMenu(scope, context) {
  const menu = el.mapContextMenu;
  if (!menu) {
    return;
  }

  const items = [];
  const tileLabel = `x ${context.tile.x} / y ${context.tile.y}`;

  if (context.object?.kind === "player") {
    items.push({ label: `Select player ${context.object.name}`, action: () => selectMapObject(scope, context.object) });
  } else if (context.object) {
    const mob = context.object;
    items.push({ label: `${mob.name} (#${mob.monsterNumber}) at ${mob.x}/${mob.y}`, heading: true });
    if (mob.objectKind === "Monster") {
      items.push({ label: `Remove this mob`, danger: true, action: () => runRemoveMonster(scope, mob) });
    } else {
      items.push({ label: `${mob.objectKind} — cannot be removed here`, disabled: true });
    }
  }

  for (const area of context.spots || []) {
    const kind = SPOT_KIND_LABELS[classifySpot(area)];
    items.push({ label: `${kind} spot: ${area.monsterName} · qty ${area.quantity} · x ${area.x1}-${area.x2}, y ${area.y1}-${area.y2}`, heading: true });
    items.push({ label: "Move this spot", action: () => onSpotAreaClick(area) });
    items.push({ label: "Delete this spot", danger: true, action: () => openConfirmForSpotDelete(area) });
  }

  if (items.length === 0) {
    items.push({ label: `Nothing at ${tileLabel}`, disabled: true });
  }

  menu.replaceChildren();
  const title = document.createElement("p");
  title.className = "context-menu-title";
  title.textContent = tileLabel;
  menu.appendChild(title);

  for (const item of items) {
    if (item.heading || item.disabled) {
      const line = document.createElement("p");
      line.className = item.heading ? "context-menu-title" : "context-menu-empty";
      line.textContent = item.label;
      menu.appendChild(line);
      continue;
    }

    const button = document.createElement("button");
    button.type = "button";
    button.className = item.danger ? "is-danger" : "";
    button.textContent = item.label;
    button.addEventListener("click", async () => {
      closeMapContextMenu();
      await item.action();
    });
    menu.appendChild(button);
  }

  // Show first so the size is known, then keep it inside the viewport.
  menu.hidden = false;
  const rect = menu.getBoundingClientRect();
  const left = Math.min(context.clientX, Math.max(0, window.innerWidth - rect.width - 8));
  const top = Math.min(context.clientY, Math.max(0, window.innerHeight - rect.height - 8));
  menu.style.left = `${left}px`;
  menu.style.top = `${top}px`;
}

/** Loads a spot into the create form, so a new one can be placed with the same settings. */
/** Removes one live mob, with a preview so the toast can name what went. */
async function runRemoveMonster(scope, mob) {
  if (!hasOperatorAccess()) {
    showToast(authenticationHint("remove a mob"), "warn");
    return;
  }

  const slice = scope === "map" ? state.map : state.spot;
  const reason = firstNonEmpty(state.reason, `MuControl live map: remove mob ${mob.name}`);
  const body = {
    serverId: slice.serverId,
    mapNumber: slice.mapNumber,
    discriminator: slice.discriminator,
    monsterId: mob.id
  };

  state.pendingActions += 1;
  renderSummary();
  try {
    await requestJson(API.removeMonster, {
      method: "POST",
      body: { ...body, dryRun: true },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const response = await requestJson(API.removeMonster, {
      method: "POST",
      body: { ...body, dryRun: false },
      headers: buildMutationHeaders(createUuid(), reason)
    });
    const removed = response?.data;
    const warning = mutationOutcomeWarning(response);
    showToast(
      warning
        ? `Remove mob: ${warning}`
        : `Removed ${removed?.monsterName} at ${removed?.x}/${removed?.y}. Its spot is untouched, so it returns after a restart.`,
      warning ? "warn" : "success"
    );
    if (slice.selectedObject?.key === mob.key) {
      slice.selectedObject = null;
    }
    await loadAudit();
    await refreshMapSnapshot(scope);
  } catch (error) {
    showToast(`Remove mob: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

function setDisabled(selector, disabled) {
  const button = document.querySelector(selector);
  if (button) {
    button.disabled = Boolean(disabled);
  }
}

async function handleCommand(command, button) {
  switch (command) {
    case "open-palette":
      openPalette();
      break;
    case "close-palette":
      closePalette();
      break;
    case "open-settings":
      setPage("settings");
      break;
    case "goto-world":
      setPage("world");
      break;
    case "goto-players":
      setPage("players");
      break;
    case "goto-audit":
      setPage("audit");
      break;
    case "choose-item":
      setPage("items");
      requestAnimationFrame(() => document.querySelector('#items-search [name="query"]').focus());
      break;
    case "choose-monster":
      setPage("monsters");
      requestAnimationFrame(() => document.querySelector('#monsters-search [name="query"]').focus());
      break;
    case "use-selected-item":
      if (state.selectedItem) {
        openTemplate("drop-item");
      }
      break;
    case "use-selected-monster":
      if (state.selectedMonster) {
        openTemplate("summon-monster");
      }
      break;
    case "refresh-all":
      await refreshAll();
      break;
    case "refresh-players":
      await loadPlayers();
      break;
    case "refresh-accounts":
      await loadAccounts(new FormData(document.getElementById("accounts-search-form")));
      break;
    case "refresh-logs":
      await loadLogs(new FormData(document.getElementById("logs-filter-form")));
      break;
    case "refresh-audit":
      await loadAudit();
      break;
    case "refresh-map":
      await loadMaps();
      await loadMapTerrain("map");
      await refreshMapSnapshot("map", { quiet: false });
      break;
    case "refresh-spots":
      await loadMaps();
      await loadMapTerrain("spot");
      await Promise.all([refreshMapSnapshot("spot", { quiet: false }), loadSpawnAreas()]);
      break;
    case "map-teleport-selected":
      // Opens the manual form for the selected player, for entering exact coordinates.
      // Teleporting to a tile is done by clicking the map directly.
      if (state.map.selectedObject?.kind === "player") {
        prefillTeleportForm({ x: state.map.selectedObject.x, y: state.map.selectedObject.y });
        setPage("world");
        showToast(`Teleport form ready for ${state.map.selectedObject.name}. Or click a tile on the live map to move them there.`, "success");
      }
      break;
    case "spot-dry-run":
      await runSpotDryRun();
      break;
    case "spot-create":
      await runSpotCreate();
      break;
    case "item-editor-dry-run":
      await runItemEditorAdd(true);
      break;
    case "item-editor-add":
      await runItemEditorAdd(false);
      break;
    case "refresh-item-packs":
      await loadItemPacks();
      break;
    case "item-pack-add-draft-entry":
      addDraftEntryFromItemEditor();
      break;
    case "item-pack-dry-run":
      await runItemPackApply(true);
      break;
    case "item-pack-apply":
      await runItemPackApply(false);
      break;
    case "item-pack-delete":
      openConfirmForDeleteItemPack();
      break;
    case "arm-spot-placement":
      toggleSpotPlacement();
      break;
    // The bulk clear is still available through the API, but it is not exposed as a one-click
    // button: removing a single mob is done by right-clicking it on the map.
    case "clear-map-monsters":
      await openConfirmForClearMonsters();
      break;
    case "legacy-reload":
      openLegacyRoute(state.legacy.route, { force: true });
      break;
    case "legacy-reset-base":
      applyLegacyBase(defaultLegacyBase(), { reload: true });
      break;
    case "save-settings":
      saveSettings();
      break;
    case "clear-token":
      state.token = "";
      saveStorage(STORAGE_KEYS.token, "");
      syncStoredFields();
      showToast("Token cleared from sessionStorage.", "warn");
      break;
    case "copy-preview":
      await copyText(el.requestPreview.textContent);
      break;
    case "item-copy-preview":
      await copyText(el.itemRequestPreview.textContent);
      break;
    case "monster-copy-preview":
      await copyText(el.monsterRequestPreview.textContent);
      break;
    case "create-account":
      await runAccountAction("create", false);
      break;
    case "preview-create-account":
      await runAccountAction("create", true);
      break;
    case "update-account":
      await runAccountAction("update", false);
      break;
    case "preview-update-account":
      await runAccountAction("update", true);
      break;
    case "server-start":
      await runServerAction("start");
      break;
    case "server-stop":
      await runServerAction("stop");
      break;
    case "server-restart":
      await runServerAction("restart");
      break;
    case "server-capacity":
      await runServerCapacityAction();
      break;
    case "refresh-servers":
      await loadServers();
      break;
    case "event-launch":
      await runEventLaunch();
      break;
    case "refresh-events":
      await loadEvents();
      break;
    case "event-toggle-enabled":
      await runEventToggleEnabled();
      break;
    case "event-schedule-preview":
      await runEventSchedule(true);
      break;
    case "event-schedule-save":
      await runEventSchedule(false);
      break;
    case "refresh-plugins":
      await loadPlugIns();
      break;
    case "plugin-toggle-enabled":
      await runPlugInToggleEnabled();
      break;
    case "plugin-config-validate":
      await runPlugInConfiguration(true);
      break;
    case "plugin-config-save":
      await runPlugInConfiguration(false);
      break;
    case "launch-experience-boost":
      await runRateBoost("experience");
      break;
    case "launch-drop-boost":
      await runRateBoost("drop");
      break;
    case "execute-world":
      await runWorldAction();
      break;
    case "execute-drop-item":
      await runWorldAction("drop-item", "item-action-form");
      break;
    case "execute-summon-monster":
      await runWorldAction("summon-monster", "monster-action-form");
      break;
    case "accept-confirm":
      await acceptConfirm();
      break;
    case "cancel-confirm":
    case "close-confirm":
      closeConfirm();
      break;
    default:
      break;
  }

  if (button) {
    button.blur();
  }
}

function handleGlobalKeydown(event) {
  if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
    event.preventDefault();
    openPalette();
    return;
  }

  if (event.key === "Escape") {
    if (el.confirmDialog.open) {
      closeConfirm();
      return;
    }
    if (el.paletteDialog.open) {
      closePalette();
      return;
    }
    if (state.spot.interactionMode === "moving-existing") {
      disarmSpotMove();
    }
  }
}

function openPalette() {
  if (!el.paletteDialog.open) {
    el.paletteDialog.showModal();
  }
  requestAnimationFrame(() => el.paletteSearch.focus());
  renderPalette();
}

function closePalette() {
  if (el.paletteDialog.open) {
    el.paletteDialog.close();
  }
}

function openTemplate(templateKey) {
  setTemplate(templateKey);
  setPage("world");
}

function setTemplate(templateKey, { persist = true } = {}) {
  if (!TEMPLATES[templateKey]) {
    return;
  }

  state.activeTemplate = templateKey;
  if (persist) {
    saveStorage(STORAGE_KEYS.activeTemplate, templateKey);
  }

  document.querySelectorAll("[data-template]").forEach((button) => {
    const isActive = button.dataset.template === templateKey;
    button.classList.toggle("is-active", isActive);
    button.setAttribute("aria-pressed", String(isActive));
  });

  const reasonInput = document.querySelector('#world-form [name="reason"]');
  if (reasonInput && !reasonInput.value.trim() && !state.reason) {
    reasonInput.value = `MuControl UI: ${TEMPLATES[templateKey].title}`;
  }

  updateWorldFieldVisibility();
  renderSummary();
  renderWorldPreview();
}

function updateWorldFieldVisibility() {
  const form = document.getElementById("world-form");
  form.querySelectorAll("[data-world-fields]").forEach((field) => {
    const templates = String(field.dataset.worldFields || "").split(/\s+/);
    field.hidden = !(templates.includes("*") || templates.includes(state.activeTemplate));
  });

  form.querySelectorAll(".form-row").forEach((row) => {
    const fields = Array.from(row.children).filter((child) => child.matches("[data-world-fields]"));
    if (!fields.length) {
      return;
    }

    const visibleFields = fields.filter((field) => !field.hidden);
    row.hidden = visibleFields.length === 0;
    row.classList.toggle("is-single", visibleFields.length === 1);
  });
}

function setPage(page, { persist = true } = {}) {
  if (!page) {
    return;
  }

  state.selectedPage = page;
  if (persist) {
    saveStorage(STORAGE_KEYS.selectedPage, page);
  }

  document.querySelectorAll("[data-page]").forEach((section) => {
    section.classList.toggle("is-active", section.dataset.page === page);
  });

  document.querySelectorAll("[data-nav]").forEach((button) => {
    button.classList.toggle("is-active", button.dataset.nav === page);
  });

  el.pageTitle.textContent = PAGE_TITLES[page] || "MuControl";

  // Starts the snapshot timer for a map page and stops it for every other page.
  syncMapPolling();
  if (page === "spots" && (state.spot.spawnAreas || []).length === 0) {
    loadSpawnAreas();
  }
  if (page === "item-packs" && state.itemPacks.packs.length === 0) {
    loadItemPacks();
  }
  if (page === "plugins" && state.plugins.length === 0) {
    loadPlugIns();
  }
  if (page === "legacy") {
    ensureLegacyFrame();
  }
}

function selectPlayer(player) {
  state.selectedPlayer = player.characterName;
  saveStorage(STORAGE_KEYS.selectedPlayer, state.selectedPlayer);
  mirrorSelectedCharacters(true);
  renderPlayers();
  renderPlayerDetail();
  renderWorldPreview();
}

function selectItem(item) {
  state.selectedItem = item;
  saveStorage(STORAGE_KEYS.selectedItem, JSON.stringify(item));
  renderItems();
  renderItemDetail();
  renderSelectedItemActionOptions();
  renderWorldPreview();
  renderCatalogActionPreviews();
  renderSummary();
  renderAccountPreview();
}

function selectMonster(monster) {
  state.selectedMonster = monster;
  saveStorage(STORAGE_KEYS.selectedMonster, JSON.stringify(monster));
  renderMonsters();
  renderMonsterDetail();
  renderWorldPreview();
  renderCatalogActionPreviews();
  renderSummary();
}

function selectAccount(account) {
  state.selectedAccount = account;
  saveStorage(STORAGE_KEYS.selectedAccount, JSON.stringify(account));
  const loginName = accountLoginName(account);
  document.querySelectorAll('#account-create-form [name="loginName"], #account-update-form [name="loginName"]').forEach((input) => {
    input.value = loginName;
  });
  renderAccounts();
  renderAccountDetail();
  renderAccountPreview();
}

function selectServer(server) {
  state.selectedServer = server;
  saveStorage(STORAGE_KEYS.selectedServer, JSON.stringify(server));
  document.querySelector('#server-action-form [name="serverId"]').value = server.serverId;
  document.querySelector('#server-action-form [name="confirmation"]').value = "";
  const maximumPlayersInput = document.querySelector('#server-action-form [name="maximumPlayers"]');
  if (maximumPlayersInput && !maximumPlayersInput.value) {
    const max = Number(server.maximumConnections);
    maximumPlayersInput.value = Number.isFinite(max) && max > 0 && max < 2147483647 ? String(max) : "";
  }
  renderServers();
  renderServerDetail();
  renderServerPreview();
  renderSummary();
}

function selectLog(entry) {
  state.selectedLog = entry;
  saveStorage(STORAGE_KEYS.selectedLog, JSON.stringify(entry));
  renderLogs();
  renderLogDetail();
}

function renderAccountPreview() {
  const createForm = document.getElementById("account-create-form");
  const updateForm = document.getElementById("account-update-form");
  const preview = {
    create: redactAccountRequest(buildCreateAccountRequest(new FormData(createForm), true)),
    update: redactAccountRequest(buildUpdateAccountRequest(new FormData(updateForm), true)),
    headers: redactedHeaders(buildMutationHeaders())
  };
  el.accountPreview.textContent = stringifyJson(preview);
}

function openConfirmForServerAction(kind) {
  const server = state.selectedServer || serverFromForm();
  if (!server) {
    showToast("Select a server first.", "warn");
    return false;
  }

  const typed = document.querySelector('#server-action-form [name="confirmation"]').value.trim();
  if (typed !== server.description) {
    showToast("Typed confirmation must match the server description exactly.", "error");
    return false;
  }

  state.confirmAction = { type: "server", kind, server };
  el.confirmTitle.textContent = `${capitalize(kind)} server ${server.serverId}`;
  el.confirmCopy.textContent = `Type the server description exactly to confirm ${kind}.`;
  el.confirmPreview.textContent = stringifyJson({
    serverId: server.serverId,
    description: server.description,
    dryRun: true
  });
  el.confirmLabel.textContent = "Type the server description";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
  return true;
}

function openConfirmForServerCapacity() {
  const server = state.selectedServer || serverFromForm();
  if (!server) {
    showToast("Select a server first.", "warn");
    return false;
  }

  const maximumPlayersRaw = document.querySelector('#server-action-form [name="maximumPlayers"]').value.trim();
  const maximumPlayers = clampNumber(maximumPlayersRaw, 1, 32767, NaN);
  if (!maximumPlayersRaw || !Number.isFinite(maximumPlayers)) {
    showToast("Enter a live player capacity between 1 and 32767.", "warn");
    return false;
  }

  const typed = document.querySelector('#server-action-form [name="confirmation"]').value.trim();
  if (typed !== server.description) {
    showToast("Typed confirmation must match the server description exactly.", "error");
    return false;
  }

  state.confirmAction = { type: "server-capacity", server, maximumPlayers };
  el.confirmTitle.textContent = `Set capacity of server ${server.serverId} to ${maximumPlayers}`;
  el.confirmCopy.textContent = `Type the server description exactly to confirm. This applies immediately to new connections and is not persisted, so it resets on the next server restart. Currently ${server.currentConnections} players are connected.`;
  el.confirmPreview.textContent = stringifyJson({ serverId: server.serverId, maximumPlayers, dryRun: true });
  el.confirmLabel.textContent = "Type the server description";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
  return true;
}

function openConfirmForEvent() {
  const eventEntry = state.selectedEvent;
  if (!eventEntry) {
    showToast("Select an event first.", "warn");
    return false;
  }

  const serverIdRaw = new FormData(document.getElementById("event-action-form")).get("serverId");
  const serverId = serverIdRaw ? Number(serverIdRaw) : null;

  state.confirmAction = { type: "event", event: eventEntry, serverId };
  el.confirmTitle.textContent = `Launch ${eventEntry.name}`;
  el.confirmCopy.textContent = serverId
    ? `Type the event name exactly to force-start it on server ${serverId}.`
    : `Type the event name exactly to force-start it on every server where it is active (${(eventEntry.activeServerIds || []).join(", ") || "none currently"}).`;
  el.confirmPreview.textContent = stringifyJson({ key: eventEntry.key, serverId, dryRun: true });
  el.confirmLabel.textContent = "Type the event name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
  return true;
}

function openConfirmForRateBoost(kind) {
  const config = RATE_BOOST_CONFIGS[kind];
  const form = document.getElementById(config.formId);
  const data = new FormData(form);

  const percentIncreaseRaw = String(data.get("percentIncrease") || "").trim();
  const percentIncrease = clampFloat(percentIncreaseRaw, 1, 2000, NaN);
  if (!percentIncreaseRaw || !Number.isFinite(percentIncrease)) {
    showToast("Enter a percent increase between 1 and 2000.", "warn");
    return false;
  }

  const durationHoursRaw = String(data.get("durationHours") || "").trim();
  const durationHours = clampFloat(durationHoursRaw, 0.05, 168, NaN);
  if (!durationHoursRaw || !Number.isFinite(durationHours)) {
    showToast("Enter a duration between 0.05 and 168 hours.", "warn");
    return false;
  }

  const eventName = String(data.get("eventName") || "").trim();
  const serverIdRaw = String(data.get("serverId") || "").trim();
  const serverId = serverIdRaw ? clampNumber(serverIdRaw, 0, 999999, null) : null;
  const message = eventName || `${config.label} event: +${percentIncrease}% for ${durationHours}h!`;

  state.confirmAction = { type: "rate-boost", kind, percentIncrease, durationHours, eventName, serverId, message };
  el.confirmTitle.textContent = `Launch ${config.label.toLowerCase()} boost`;
  el.confirmCopy.textContent = `Type the announcement text exactly to confirm: +${percentIncrease}% ${config.label.toLowerCase()} for ${durationHours}h, ${serverId !== null ? `on server ${serverId}` : "on every active server"}.`;
  el.confirmPreview.textContent = stringifyJson({ serverId, percentIncrease, durationHours, eventName: eventName || null, dryRun: true });
  el.confirmLabel.textContent = "Type the announcement text";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
  return true;
}

function updateConfirmState() {
  const acceptButton = el.confirmDialog.querySelector('[data-command="accept-confirm"]');
  const target = expectedConfirmationText(state.confirmAction);
  acceptButton.disabled = !target || el.confirmInput.value.trim() !== target;
}

function expectedConfirmationText(action) {
  switch (action?.type) {
    case "server":
    case "server-capacity":
      return action.server.description;
    case "event":
      return action.event.name;
    case "rate-boost":
      return action.message;
    case "event-enabled":
      return action.event.name;
    case "event-schedule":
      return action.event.name;
    case "plugin-enabled":
      return action.plugin.name;
    case "spot-delete":
    case "spot-move":
      return action.area.monsterName;
    case "clear-monsters":
      return action.mapName;
    case "remove-character-item":
      return state.itemEditor.characterName;
    case "delete-item-pack":
      return action.pack.name;
    default:
      return String(action?.payload?.targetCharacter || "");
  }
}

function closeConfirm() {
  if (el.confirmDialog.open) {
    el.confirmDialog.close();
  }
}

async function acceptConfirm() {
  if (!state.confirmAction) {
    return;
  }

  const action = state.confirmAction;
  const expected = expectedConfirmationText(action);
  if (el.confirmInput.value.trim() !== expected) {
    showToast("Confirmation text does not match.", "error");
    return;
  }

  closeConfirm();

  if (action.type === "server") {
    await executeServerLifecycle(action.kind, action.server);
  } else if (action.type === "server-capacity") {
    await executeServerCapacity(action.server, action.maximumPlayers);
  } else if (action.type === "event") {
    await executeEventLaunch(action.event, action.serverId);
  } else if (action.type === "rate-boost") {
    await executeRateBoost(action);
  } else if (action.type === "event-enabled") {
    await executeEventEnabled(action.event, action.enabled);
  } else if (action.type === "event-schedule") {
    await executeEventSchedule(action.event, action.payload);
  } else if (action.type === "plugin-enabled") {
    await executePlugInEnabled(action.plugin, action.enabled);
  } else if (action.type === "spot-delete") {
    await executeSpotDelete(action.area);
  } else if (action.type === "spot-move") {
    await executeSpotMove(action.area, action.destination);
  } else if (action.type === "clear-monsters") {
    await executeClearMonsters(action);
  } else if (action.type === "remove-character-item") {
    await executeRemoveCharacterItem(action.item);
  } else if (action.type === "delete-item-pack") {
    await executeDeleteItemPack(action.pack);
  } else {
    await executeWorldAction(action.templateKey, action.payload, action.reason);
  }
}

async function runAccountAction(kind, previewOnly) {
  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required for account mutations.", "warn");
    return;
  }

  const form = kind === "create" ? new FormData(document.getElementById("account-create-form")) : new FormData(document.getElementById("account-update-form"));
  const reason = readFormReason(kind === "create" ? "account-create-form" : "account-update-form");
  if (reason.length < 3 || reason.length > 200) {
    showToast("A 3-200 character reason is required for account mutations.", "warn");
    return;
  }
  const request = kind === "create" ? buildCreateAccountRequest(form, true) : buildUpdateAccountRequest(form, true);
  const previewHeaders = buildMutationHeaders(createUuid(), reason);
  const liveHeaders = buildMutationHeaders(createUuid(), reason);
  if (!request.path || !request.body) {
    showToast(request.error || "Complete the account action before previewing or executing.", "warn");
    return;
  }
  const liveRequest = kind === "create" ? buildCreateAccountRequest(form, false) : buildUpdateAccountRequest(form, false);
  const label = kind === "create" ? "Create account" : "Update account";
  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(request.path, {
      method: "POST",
      body: request.body,
      headers: previewHeaders
    });
    renderAccountPreview();
    showToast(`${label} preview validated.`, "success");
    if (!previewOnly) {
      const response = await requestJson(liveRequest.path, {
        method: "POST",
        body: liveRequest.body,
        headers: liveHeaders
      });
      showToast(`${label} executed successfully.`, "success");
      await loadAccounts(new FormData(document.getElementById("accounts-search-form")));
      await loadAudit();
      renderActionResult(label, previewResponse, response, redactAccountRequest(liveRequest).body, liveHeaders);
    }
  } catch (error) {
    showToast(`${label}: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderAccountPreview();
  }
}

async function runServerAction(kind) {
  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required for server lifecycle actions.", "warn");
    return;
  }

  if (!openConfirmForServerAction(kind)) {
    return;
  }
}

async function runServerCapacityAction() {
  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required to change server capacity.", "warn");
    return;
  }

  openConfirmForServerCapacity();
}

async function runEventLaunch() {
  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required to launch events.", "warn");
    return;
  }

  const reason = readFormReason("event-action-form");
  if (reason.length < 3 || reason.length > 200) {
    showToast("A 3-200 character reason is required to launch an event.", "warn");
    return;
  }

  openConfirmForEvent();
}

async function runEventToggleEnabled() {
  const eventEntry = state.selectedEvent;
  if (!eventEntry) {
    showToast("Select an event first.", "warn");
    return;
  }

  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required to enable or disable events.", "warn");
    return;
  }

  const reason = readFormReason("event-action-form");
  if (reason.length < 3 || reason.length > 200) {
    showToast("A 3-200 character reason is required.", "warn");
    return;
  }

  const enabled = !eventEntry.isActive;
  state.confirmAction = { type: "event-enabled", event: eventEntry, enabled };
  el.confirmTitle.textContent = `${enabled ? "Enable" : "Disable"} ${eventEntry.name}`;
  el.confirmCopy.textContent = enabled
    ? `Type the event name exactly to enable it. It will then start on its own schedule: ${formatScheduleSummary(eventEntry)}.`
    : `Type the event name exactly to disable it. It will stop starting on its own until you enable it again.`;
  el.confirmPreview.textContent = stringifyJson({ key: eventEntry.key, enabled, dryRun: true });
  el.confirmLabel.textContent = "Type the event name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
}

async function runEventSchedule(previewOnly) {
  const eventEntry = state.selectedEvent;
  if (!eventEntry) {
    showToast("Select an event first.", "warn");
    return;
  }

  if (!eventEntry.supportsSchedule) {
    showToast(`${eventEntry.name} is started on demand and has no schedule.`, "warn");
    return;
  }

  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required to change a schedule.", "warn");
    return;
  }

  const reason = readFormReason("event-schedule-form");
  if (reason.length < 3 || reason.length > 200) {
    showToast("A 3-200 character reason is required to change a schedule.", "warn");
    return;
  }

  const payload = buildSchedulePayload();
  if (!payload.times || payload.times.length === 0) {
    showToast("Set at least one start time (or a valid interval and first start).", "warn");
    return;
  }

  if (previewOnly) {
    await previewEventSchedule(eventEntry, payload, reason);
    return;
  }

  state.confirmAction = { type: "event-schedule", event: eventEntry, payload };
  el.confirmTitle.textContent = `Update the schedule of ${eventEntry.name}`;
  el.confirmCopy.textContent = `Type the event name exactly to confirm. New schedule: ${payload.daysOfWeek.length ? `${payload.daysOfWeek.map(shortDayName).join(", ")} · ` : ""}${payload.times.join(", ")} UTC.`;
  el.confirmPreview.textContent = stringifyJson({ ...payload, dryRun: true });
  el.confirmLabel.textContent = "Type the event name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
}

async function previewEventSchedule(eventEntry, payload, reason) {
  state.pendingActions += 1;
  renderSummary();
  try {
    const response = await requestJson(API.eventSchedule(eventEntry.key), {
      method: "POST",
      headers: buildMutationHeaders(createUuid(), reason),
      body: { ...payload, dryRun: true }
    });
    el.eventSchedulePreview.textContent = stringifyJson(response);
    showToast("Schedule preview validated.", "success");
  } catch (error) {
    showToast(`Schedule preview: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

async function executeEventEnabled(eventEntry, enabled) {
  const reason = readFormReason("event-action-form");
  await executeEnabledToggle({
    path: API.eventEnabled(eventEntry.key),
    reason,
    enabled,
    label: eventEntry.name,
    action: "set-event-enabled",
    reload: loadEvents
  });
}

async function executePlugInEnabled(plugin, enabled) {
  const reason = readFormReason("plugin-action-form");
  await executeEnabledToggle({
    path: API.plugInEnabled(plugin.typeId),
    reason,
    enabled,
    label: plugin.name,
    action: "set-plugin-enabled",
    reload: loadPlugIns
  });
}

/** Shared preview-then-apply flow for the event and plugin enable/disable toggles. */
async function executeEnabledToggle({ path, reason, enabled, label, action, reload }) {
  if (!reason) {
    showToast("A reason is required.", "warn");
    return;
  }

  const previewHeaders = buildMutationHeaders(createUuid(), reason);
  const liveHeaders = buildMutationHeaders(createUuid(), reason);
  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(path, {
      method: "POST",
      headers: previewHeaders,
      body: { enabled, dryRun: true }
    });
    const response = await requestJson(path, {
      method: "POST",
      headers: liveHeaders,
      body: { enabled, dryRun: false }
    });
    showToast(`${label} is now ${enabled ? "enabled" : "disabled"}.`, "success");
    await reload();
    await loadAudit();
    renderActionResult(action, previewResponse, response, { enabled, dryRun: false }, liveHeaders);
  } catch (error) {
    showToast(`${label}: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

async function executeEventSchedule(eventEntry, payload) {
  const reason = readFormReason("event-schedule-form");
  if (!reason) {
    showToast("A reason is required to change a schedule.", "warn");
    return;
  }

  const previewHeaders = buildMutationHeaders(createUuid(), reason);
  const liveHeaders = buildMutationHeaders(createUuid(), reason);
  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(API.eventSchedule(eventEntry.key), {
      method: "POST",
      headers: previewHeaders,
      body: { ...payload, dryRun: true }
    });
    const response = await requestJson(API.eventSchedule(eventEntry.key), {
      method: "POST",
      headers: liveHeaders,
      body: { ...payload, dryRun: false }
    });
    showToast(`Schedule of ${eventEntry.name} updated.`, "success");
    await loadEvents();
    await loadAudit();
    renderActionResult("set-event-schedule", previewResponse, response, { ...payload, dryRun: false }, liveHeaders);
  } catch (error) {
    showToast(`Schedule: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderEventSchedulePreview();
  }
}

async function runPlugInToggleEnabled() {
  const plugin = state.selectedPlugin;
  if (!plugin) {
    showToast("Select a plugin first.", "warn");
    return;
  }

  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required to enable or disable plugins.", "warn");
    return;
  }

  const reason = readFormReason("plugin-action-form");
  if (reason.length < 3 || reason.length > 200) {
    showToast("A 3-200 character reason is required.", "warn");
    return;
  }

  const enabled = !plugin.isActive;
  state.confirmAction = { type: "plugin-enabled", plugin, enabled };
  el.confirmTitle.textContent = `${enabled ? "Enable" : "Disable"} ${plugin.name}`;
  el.confirmCopy.textContent = `Type the plugin name exactly to confirm. This applies to the running servers immediately.`;
  el.confirmPreview.textContent = stringifyJson({ typeId: plugin.typeId, enabled, dryRun: true });
  el.confirmLabel.textContent = "Type the plugin name";
  el.confirmInput.value = "";
  updateConfirmState();
  el.confirmDialog.showModal();
  requestAnimationFrame(() => el.confirmInput.focus());
}

async function runPlugInConfiguration(previewOnly) {
  const plugin = state.selectedPlugin;
  if (!plugin?.hasCustomConfiguration) {
    showToast("Select a plugin that has a configuration.", "warn");
    return;
  }

  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required to change a plugin configuration.", "warn");
    return;
  }

  const reason = readFormReason("plugin-action-form");
  if (reason.length < 3 || reason.length > 200) {
    showToast("A 3-200 character reason is required.", "warn");
    return;
  }

  const configuration = el.pluginConfigForm.querySelector('[name="configuration"]').value.trim();
  if (!configuration) {
    showToast("The configuration JSON is required.", "warn");
    return;
  }

  // Catch malformed JSON here so the operator gets an instant, precise message.
  try {
    JSON.parse(configuration);
  } catch (error) {
    showToast(`Invalid JSON: ${error.message}`, "error");
    return;
  }

  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(API.plugInConfiguration(plugin.typeId), {
      method: "POST",
      headers: buildMutationHeaders(createUuid(), reason),
      body: { configuration, dryRun: true }
    });
    if (previewOnly) {
      showToast(`${plugin.name}: configuration is valid.`, "success");
      return;
    }

    const response = await requestJson(API.plugInConfiguration(plugin.typeId), {
      method: "POST",
      headers: buildMutationHeaders(createUuid(), reason),
      body: { configuration, dryRun: false }
    });
    showToast(`Configuration of ${plugin.name} saved.`, "success");
    await loadPlugInConfiguration(plugin);
    await loadAudit();
    renderActionResult("set-plugin-configuration", previewResponse, response, { dryRun: false }, buildMutationHeaders(createUuid(), reason));
  } catch (error) {
    showToast(`${plugin.name}: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
  }
}

async function runRateBoost(kind) {
  const config = RATE_BOOST_CONFIGS[kind];
  if (!hasOperatorAccess()) {
    showToast(`Operator authentication is required to launch a ${config.label.toLowerCase()} boost.`, "warn");
    return;
  }

  const reason = readFormReason(config.formId);
  if (reason.length < 3 || reason.length > 200) {
    showToast(`A 3-200 character reason is required to launch a ${config.label.toLowerCase()} boost.`, "warn");
    return;
  }

  openConfirmForRateBoost(kind);
}

async function executeServerLifecycle(kind, server) {
  const reason = readFormReason("server-action-form");
  if (!reason) {
    showToast("A reason is required for server lifecycle actions.", "warn");
    return;
  }

  const actionPath = `${API.servers}/${server.serverId}/${kind}`;
  const previewHeaders = buildMutationHeaders(createUuid(), reason);
  const liveHeaders = buildMutationHeaders(createUuid(), reason);
  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(actionPath, {
      method: "POST",
      query: { dryRun: "true" },
      headers: previewHeaders,
      body: { dryRun: true }
    });
    showToast(`${capitalize(kind)} preview validated. Applying now…`, "success");
    const response = await requestJson(actionPath, {
      method: "POST",
      query: { dryRun: "false" },
      headers: liveHeaders,
      body: { dryRun: false }
    });
    showToast(`${capitalize(kind)} completed.`, "success");
    await loadServers();
    await loadAudit();
    renderActionResult(`server-${kind}`, previewResponse, response, { serverId: server.serverId, dryRun: false }, liveHeaders);
  } catch (error) {
    showToast(`${capitalize(kind)}: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderServerPreview();
  }
}

async function executeServerCapacity(server, maximumPlayers) {
  const reason = readFormReason("server-action-form");
  if (!reason) {
    showToast("A reason is required to change server capacity.", "warn");
    return;
  }

  const actionPath = API.serverCapacity(server.serverId);
  const previewHeaders = buildMutationHeaders(createUuid(), reason);
  const liveHeaders = buildMutationHeaders(createUuid(), reason);
  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(actionPath, {
      method: "POST",
      headers: previewHeaders,
      body: { maximumPlayers, dryRun: true }
    });
    showToast("Capacity preview validated. Applying now…", "success");
    const response = await requestJson(actionPath, {
      method: "POST",
      headers: liveHeaders,
      body: { maximumPlayers, dryRun: false }
    });
    showToast(`Live capacity of server ${server.serverId} set to ${maximumPlayers}.`, "success");
    await loadServers();
    await loadAudit();
    renderActionResult("set-server-capacity", previewResponse, response, { serverId: server.serverId, maximumPlayers, dryRun: false }, liveHeaders);
  } catch (error) {
    showToast(`Set capacity: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderServerPreview();
  }
}

async function executeEventLaunch(eventEntry, serverId) {
  const reason = readFormReason("event-action-form");
  if (!reason) {
    showToast("A reason is required to launch an event.", "warn");
    return;
  }

  const actionPath = API.eventStart(eventEntry.key);
  const previewHeaders = buildMutationHeaders(createUuid(), reason);
  const liveHeaders = buildMutationHeaders(createUuid(), reason);
  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(actionPath, {
      method: "POST",
      headers: previewHeaders,
      body: { serverId, dryRun: true }
    });
    showToast(`${eventEntry.name} preview validated. Applying now…`, "success");
    const response = await requestJson(actionPath, {
      method: "POST",
      headers: liveHeaders,
      body: { serverId, dryRun: false }
    });
    const affected = response?.data?.serverIds || [];
    showToast(`${eventEntry.name} force-started on server${affected.length === 1 ? "" : "s"} ${affected.join(", ") || "?"}.`, "success");
    await loadEvents();
    await loadAudit();
    renderActionResult("start-event", previewResponse, response, { key: eventEntry.key, serverId, dryRun: false }, liveHeaders);
  } catch (error) {
    showToast(`Launch ${eventEntry.name}: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderEventPreview();
  }
}

async function executeRateBoost(action) {
  const config = RATE_BOOST_CONFIGS[action.kind];
  const reason = readFormReason(config.formId);
  if (!reason) {
    showToast(`A reason is required to launch a ${config.label.toLowerCase()} boost.`, "warn");
    return;
  }

  const previewHeaders = buildMutationHeaders(createUuid(), reason);
  const liveHeaders = buildMutationHeaders(createUuid(), reason);
  const basePayload = {
    serverId: action.serverId,
    percentIncrease: action.percentIncrease,
    durationHours: action.durationHours,
    eventName: action.eventName || null
  };
  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(config.path, {
      method: "POST",
      headers: previewHeaders,
      body: { ...basePayload, dryRun: true }
    });
    showToast(`${config.label} boost preview validated. Applying now…`, "success");
    const response = await requestJson(config.path, {
      method: "POST",
      headers: liveHeaders,
      body: { ...basePayload, dryRun: false }
    });
    const affected = response?.data?.serverIds || [];
    showToast(`${config.label} boost (+${action.percentIncrease}% for ${action.durationHours}h) started on server${affected.length === 1 ? "" : "s"} ${affected.join(", ") || "?"}.`, "success");
    await loadAudit();
    renderActionResult(`start-${action.kind}-boost`, previewResponse, response, { ...basePayload, dryRun: false }, liveHeaders);
  } catch (error) {
    showToast(`${config.label} boost: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderRateBoostPreview(action.kind);
  }
}

async function runWorldAction(templateKeyOverride = state.activeTemplate, formId = "world-form") {
  const template = TEMPLATES[templateKeyOverride];
  if (!template) {
    return;
  }

  const payload = buildWorldPayload(templateKeyOverride, formId);
  const reason = readFormReason(formId);
  if (reason.length < 3 || reason.length > 200) {
    showToast("A 3-200 character reason is required for mutations.", "warn");
    return;
  }
  if (!hasOperatorAccess()) {
    showToast("Operator authentication is required for mutations.", "warn");
    return;
  }

  const validationError = validateWorldPayload(templateKeyOverride, payload);
  if (validationError) {
    showToast(validationError, "warn");
    return;
  }

  if (template.confirm) {
    state.confirmAction = { type: "world", templateKey: templateKeyOverride, payload, reason };
    el.confirmTitle.textContent = `${template.title} confirmation`;
    el.confirmCopy.textContent = `Type the target character name exactly to confirm ${template.title.toLowerCase()}.`;
    el.confirmPreview.textContent = stringifyJson(payload);
    el.confirmLabel.textContent = "Type the target character name";
    el.confirmInput.value = "";
    updateConfirmState();
    el.confirmDialog.showModal();
    requestAnimationFrame(() => el.confirmInput.focus());
    return;
  }

  await executeWorldAction(templateKeyOverride, payload, reason);
}

async function executeWorldAction(templateKey, payload, reason) {
  const template = TEMPLATES[templateKey];
  const previewHeaders = buildMutationHeaders(createUuid(), reason);
  const liveHeaders = buildMutationHeaders(createUuid(), reason);
  const previewPayload = { ...payload, dryRun: true };
  const livePayload = { ...payload, dryRun: false };
  state.pendingActions += 1;
  renderSummary();
  try {
    const previewResponse = await requestJson(template.path, {
      method: "POST",
      body: previewPayload,
      headers: previewHeaders
    });
    showToast(`${template.title} preview validated. Applying now…`, "success");
    const response = await requestJson(template.path, {
      method: "POST",
      body: livePayload,
      headers: liveHeaders
    });
    const outcomeWarning = mutationOutcomeWarning(response);
    showToast(
      outcomeWarning ? `${template.title}: ${outcomeWarning}` : `${template.title} executed successfully.`,
      outcomeWarning ? "warn" : "success"
    );
    await loadAudit();
    renderActionResult(templateKey, previewResponse, response, livePayload, liveHeaders);
  } catch (error) {
    showToast(`${template.title}: ${error.message}`, "error");
  } finally {
    state.pendingActions = Math.max(0, state.pendingActions - 1);
    renderSummary();
    renderWorldPreview();
  }
}

function renderActionResult(action, previewResponse, response, payload, headers) {
  showToast(stringifyJson({
    action,
    requestId: response?.requestId || response?.id || response?.auditId || null,
    preview: previewResponse ?? null,
    result: response ?? null,
    payload,
    headers: redactedHeaders(headers)
  }).slice(0, 260), mutationOutcomeWarning(response) ? "warn" : "success");
}

function mutationOutcomeWarning(response) {
  if (response?.applied === null) {
    return "outcome is unknown; inspect Audit and runtime state before retrying.";
  }

  const resultStatus = String(response?.data?.resultStatus || "").toLowerCase();
  const warning = String(response?.data?.warning || response?.warning || "").trim();
  if (resultStatus === "partial" || warning) {
    return warning || "operation completed only partially; inspect Audit before retrying.";
  }

  return "";
}

function serverFromForm() {
  const serverId = clampNumber(document.querySelector('#server-action-form [name="serverId"]').value, 0, 999999, 0);
  return state.servers.find((server) => server.serverId === serverId) || null;
}

/**
 * Returns the admin panel base URL to use when the operator has not configured one in the UI.
 * A loopback URL coming from the server follows the host the console itself was opened with, so
 * the admin panel keeps its cookies inside the frame; any other host is used verbatim, because
 * that is the one the server allowed through the frame-src of the CSP.
 */
function defaultLegacyBase() {
  const hostname = window.location.hostname || "127.0.0.1";
  const configured = String(state.capabilities?.legacyAdminUrl || "").trim();
  let port = LEGACY_DEFAULT_PORT;
  if (configured) {
    try {
      const url = new URL(configured);
      if (!["localhost", "127.0.0.1", "[::1]"].includes(url.hostname)) {
        return `${url.origin}${url.pathname}`.replace(/\/+$/, "");
      }

      port = url.port || port;
    } catch {
      // Falls back to the loopback default below.
    }
  }

  return `${window.location.protocol}//${hostname}:${port}`;
}

function legacyBaseUrl() {
  return state.legacy.base || defaultLegacyBase();
}

function legacyUrlFor(path) {
  const base = legacyBaseUrl().replace(/\/+$/, "");
  const suffix = String(path || "").replace(/^\/+/, "");
  return suffix ? `${base}/${suffix}` : `${base}/`;
}

function findLegacyEntry(path) {
  const target = String(path || "");
  for (const section of LEGACY_ROUTES) {
    const match = section.entries.find((entry) => entry.path === target);
    if (match) {
      return match;
    }
  }

  return null;
}

function applyLegacyBase(value, { reload = false } = {}) {
  const raw = String(value || "").trim();
  let normalized = "";
  if (raw) {
    let url;
    try {
      url = new URL(raw);
    } catch {
      showToast(`Panel viejo: "${raw}" is not a valid URL.`, "error");
      return;
    }

    if (url.protocol !== "http:" && url.protocol !== "https:") {
      showToast("Panel viejo: only http and https URLs are supported.", "error");
      return;
    }

    normalized = `${url.origin}${url.pathname}`.replace(/\/+$/, "");
  }

  state.legacy.base = normalized;
  saveStorage(STORAGE_KEYS.legacyBase, normalized);
  syncLegacyFields();
  if (reload) {
    openLegacyRoute(state.legacy.route, { force: true });
    showToast(`Panel viejo pointing at ${legacyBaseUrl()}.`, "success");
  }
}

function openLegacyRoute(path, { force = false } = {}) {
  const entry = findLegacyEntry(path);
  const target = entry ? entry.path : String(path || "");
  const url = legacyUrlFor(target);
  const changed = state.legacy.currentUrl !== url;

  state.legacy.route = target;
  state.legacy.currentUrl = url;
  saveStorage(STORAGE_KEYS.legacyRoute, target);

  if (force) {
    // Re-assigning the same src is a no-op, so the frame is blanked first to force the reload.
    el.legacyFrame.setAttribute("src", "about:blank");
    window.setTimeout(() => el.legacyFrame.setAttribute("src", url), 0);
  } else if (changed || !state.legacy.loaded) {
    el.legacyFrame.setAttribute("src", url);
  }

  state.legacy.loaded = true;
  el.legacyCurrent.textContent = entry ? entry.label : "Custom route";
  el.legacyCurrentPath.textContent = `/${target}`;
  el.legacyOpenTab.href = url;
  renderLegacyLinks();
}

function ensureLegacyFrame() {
  if (!state.legacy.loaded) {
    openLegacyRoute(state.legacy.route);
  }
}

function syncLegacyFields() {
  el.legacyBase.value = state.legacy.base || "";
  el.legacyBase.placeholder = defaultLegacyBase();
  el.legacyBaseBadge.textContent = state.legacy.base ? "Custom" : "Default";
  el.legacySettingsLink.href = legacyUrlFor("");

  const url = legacyUrlFor(state.legacy.route);
  el.legacyOpenTab.href = url;
  renderLegacyLinks();

  // The capabilities document can change the default base after the frame already loaded.
  if (state.legacy.loaded && state.legacy.currentUrl !== url) {
    openLegacyRoute(state.legacy.route, { force: true });
  }
}

function renderLegacyLinks() {
  const nodes = [];
  for (const section of LEGACY_ROUTES) {
    const heading = document.createElement("p");
    heading.className = "legacy-group";
    heading.textContent = section.group;
    nodes.push(heading);
    nodes.push(...section.entries.map((entry) => buildLegacyRow(entry)));
  }

  el.legacyLinks.replaceChildren(...nodes);
}

function buildLegacyRow(entry) {
  const row = document.createElement("button");
  row.type = "button";
  row.className = `card-row${state.legacy.route === entry.path ? " is-selected" : ""}`;
  row.innerHTML = `
    <div class="card-row-head">
      <span class="card-title">${escapeHtml(entry.label)}</span>
    </div>
    <span class="card-sub">${escapeHtml(entry.hint)}</span>
  `;
  row.addEventListener("click", () => openLegacyRoute(entry.path));
  return row;
}

function saveSettings() {
  const apiBase = el.settingsApiBase.value.trim();
  try {
    validateApiBase(apiBase);
  } catch (error) {
    showToast(`Settings: ${error.message}`, "error");
    return;
  }

  state.token = el.settingsToken.value.trim();
  state.reason = el.operatorReason.value.trim();
  saveStorage(STORAGE_KEYS.token, state.token);
  saveStorage(STORAGE_KEYS.reason, state.reason);

  // Also re-establishes the loopback session, which is tied to the API base.
  applyApiBase(apiBase);
  renderRequestPreviews();
  showToast("Settings saved to sessionStorage.", "success");
}

function updateApiBaseFromSettings(event) {
  applyApiBase(event.currentTarget.value);
}

/**
 * Stores a new API base and re-establishes the loopback session for it.
 *
 * The session is only issued for a same-origin request, so it depends on the API base. Without the
 * re-establish below, correcting a bad API base left the UI unauthenticated until a full page
 * reload, which reads as "Operator authentication is required" with no obvious cause.
 */
function applyApiBase(value) {
  state.apiBase = String(value ?? "").trim();
  saveStorage(STORAGE_KEYS.apiBase, state.apiBase);
  syncStoredFields();

  establishLocalSession()
    .then(() => {
      renderSpotPreview();
      renderRequestPreviews();
    })
    .catch(() => {
      // establishLocalSession already swallows transport errors; nothing else to do here.
    });
}

function updateToken(event) {
  state.token = event.currentTarget.value.trim();
  saveStorage(STORAGE_KEYS.token, state.token);
  updateConnectionBadges();
  renderRequestPreviews();
}

function updateReason(event) {
  state.reason = event.currentTarget.value.trim();
  saveStorage(STORAGE_KEYS.reason, state.reason);
  renderRequestPreviews();
}

function renderRequestPreviews() {
  renderWorldPreview();
  renderCatalogActionPreviews();
  renderAccountPreview();
  renderServerPreview();
}

function buildMutationHeaders(idempotencyKey = createUuid(), reason = state.reason) {
  const headers = {
    "Content-Type": "application/json",
    "Idempotency-Key": idempotencyKey,
    "X-MuControl-Reason": reason || ""
  };
  if (state.token) {
    headers.Authorization = `Bearer ${state.token}`;
  }
  return headers;
}

function redactedHeaders(headers) {
  const redacted = { ...headers };
  if (redacted.Authorization) {
    redacted.Authorization = "Bearer ••••••••";
  } else if (state.localSession) {
    redacted.Cookie = "MuControl local session (HttpOnly)";
  }
  return redacted;
}

async function requestJson(path, { method = "GET", query, body, headers = {}, auth = false, allowSessionRetry = true } = {}) {
  const url = resolveUrl(path, query);
  const requestHeaders = new Headers(headers);
  if (auth && state.token && !requestHeaders.has("Authorization")) {
    requestHeaders.set("Authorization", `Bearer ${state.token}`);
  }
  if (body !== undefined && body !== null && !requestHeaders.has("Content-Type")) {
    requestHeaders.set("Content-Type", "application/json");
  }

  const response = await fetch(url, {
    method,
    headers: requestHeaders,
    credentials: "same-origin",
    body: body !== undefined && body !== null ? JSON.stringify(body) : undefined
  });

  // A restarted MuControl generates a new session secret, which silently invalidates the cookie this
  // page holds. Re-establish it once and replay the request instead of surfacing a bare 401: the
  // Idempotency-Key is reused on purpose, and the rejected attempt never reached the runtime.
  if (response.status === 401 && allowSessionRetry && !state.token) {
    await establishLocalSession();
    if (state.localSession) {
      return requestJson(path, { method, query, body, headers, auth, allowSessionRetry: false });
    }
  }

  const rawText = await response.text();
  const parsed = parseJson(rawText);
  if (!response.ok) {
    throw new Error(extractErrorMessage(parsed, response.status, response.statusText));
  }

  return parsed;
}

function resolveUrl(path, query) {
  const base = state.apiBase.trim();
  validateApiBase(base);
  const url = base ? new URL(path, base).toString() : path;
  if (!query) {
    return url;
  }
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query)) {
    if (value !== undefined && value !== null && value !== "") {
      params.set(key, String(value));
    }
  }
  const queryString = params.toString();
  return queryString ? `${url}?${queryString}` : url;
}

function validateApiBase(base) {
  if (!base) {
    return;
  }

  let parsed;
  try {
    parsed = new URL(base);
  } catch {
    throw new Error("API base must be an absolute URL.");
  }

  const hostname = parsed.hostname.toLowerCase();
  const isLoopback = hostname === "localhost"
    || hostname.endsWith(".localhost")
    || hostname.startsWith("127.")
    || hostname === "::1"
    || hostname === "[::1]";
  if (!["http:", "https:"].includes(parsed.protocol) || !isLoopback || parsed.username || parsed.password) {
    throw new Error("API base must be a credential-free HTTP(S) loopback URL.");
  }
}

function extractErrorMessage(parsed, status, statusText) {
  if (parsed && typeof parsed === "object") {
    const nestedError = parsed.error && typeof parsed.error === "object" ? parsed.error : null;
    if (nestedError?.message) {
      return nestedError.code ? `${nestedError.code}: ${nestedError.message}` : nestedError.message;
    }
    return parsed.message
      || (typeof parsed.error === "string" ? parsed.error : "")
      || parsed.title
      || parsed.detail
      || `${status} ${statusText}`.trim();
  }
  if (typeof parsed === "string" && parsed.trim()) {
    return parsed;
  }
  return `${status} ${statusText}`.trim();
}

function parseJson(text) {
  if (!text) {
    return null;
  }
  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

function normalizeList(response) {
  if (Array.isArray(response)) {
    return response;
  }
  if (response && typeof response === "object") {
    return response.items || response.data || response.results || response.value || response.entries || [];
  }
  return [];
}

function normalizeHealth(response) {
  if (!response || typeof response !== "object") {
    return null;
  }
  return {
    status: response.status || response.state || "ok",
    detail: response.message || response.detail || response.dataPath || response.checkedAtUtc || stringifyJson(response)
  };
}

function hasCapabilityRoute(route) {
  const capabilities = state.capabilities;
  if (!capabilities || typeof capabilities !== "object") {
    return false;
  }
  const readEndpoints = Array.isArray(capabilities.readEndpoints) ? capabilities.readEndpoints : [];
  const mutationEndpoints = Array.isArray(capabilities.mutationEndpoints) ? capabilities.mutationEndpoints : [];
  return [...readEndpoints, ...mutationEndpoints].some((entry) => String(entry).toLowerCase().includes(route.toLowerCase()));
}

function firstNonEmpty(...values) {
  for (const value of values) {
    if (value !== undefined && value !== null && String(value).trim()) {
      return String(value).trim();
    }
  }
  return "";
}

function maybeNumber(value) {
  const numeric = Number(value);
  return Number.isFinite(numeric) ? numeric : null;
}

function clampNumber(value, min, max, fallback) {
  const numeric = Number(value);
  if (!Number.isFinite(numeric)) {
    return fallback;
  }
  return Math.max(min, Math.min(max, Math.trunc(numeric)));
}

/** Like clampNumber, but keeps the fractional part (for percentages, hours, etc.). */
function clampFloat(value, min, max, fallback) {
  const numeric = Number(value);
  if (!Number.isFinite(numeric)) {
    return fallback;
  }
  return Math.max(min, Math.min(max, numeric));
}

function parseCanonicalZen(value) {
  const text = String(value ?? "");
  if (!/^(0|[1-9][0-9]{0,19})$/.test(text)) {
    return null;
  }

  try {
    const result = BigInt(text);
    return result <= 18446744073709551615n ? result : null;
  } catch {
    return null;
  }
}

function readFormReason(formId) {
  const form = document.getElementById(formId);
  if (!form) {
    return state.reason;
  }
  return firstNonEmpty(new FormData(form).get("reason"), state.reason);
}

function mirrorSelectedCharacters(force = false) {
  const inputs = document.querySelectorAll('input[name="targetCharacter"]');
  inputs.forEach((input) => {
    if ((force || !input.value) && state.selectedPlayer) {
      input.value = state.selectedPlayer;
    }
  });
}

function findSelectedPlayer() {
  return state.players.find((player) => isSamePlayer(player, state.selectedPlayer)) || null;
}

/**
 * Current position of the selected player, used as the default target of the teleport form.
 *
 * buildWorldPayload has always called this, but it was never defined, so every teleport payload
 * build threw a ReferenceError and the teleport template could not be used at all.
 *
 * @returns {{mapId: number, x: number, y: number}|null} the position, or null without a selection.
 */
function playerCoordinates() {
  const player = findSelectedPlayer() || state.map.snapshot?.players?.find((entry) => isSamePlayer({ characterName: entry.name }, state.selectedPlayer));
  if (!player) {
    return null;
  }

  return {
    mapId: maybeNumber(player.mapId ?? state.map.mapNumber) ?? 0,
    x: maybeNumber(player.x) ?? 0,
    y: maybeNumber(player.y) ?? 0
  };
}

function isSamePlayer(player, selected) {
  if (!selected) {
    return false;
  }
  return String(player.characterName || "").toLowerCase() === String(selected).toLowerCase();
}

function isSameEntity(a, b) {
  if (!a || !b) {
    return false;
  }

  if (a.definitionId && b.definitionId) {
    return String(a.definitionId).toLowerCase() === String(b.definitionId).toLowerCase();
  }

  if (a.group != null && b.group != null && a.number != null && b.number != null) {
    return Number(a.group) === Number(b.group) && Number(a.number) === Number(b.number);
  }

  if (a.number != null && b.number != null) {
    return Number(a.number) === Number(b.number);
  }

  return Boolean(a.name && b.name)
    && String(a.name).toLowerCase() === String(b.name).toLowerCase();
}

function isSameAccount(a, b) {
  if (!a || !b) {
    return false;
  }
  const left = accountLoginName(a).toLowerCase();
  const right = accountLoginName(b).toLowerCase();
  return left && right && left === right;
}

function isSameServer(a, b) {
  if (!a || !b) {
    return false;
  }
  return Number(a.serverId) === Number(b.serverId);
}

function isSameLog(a, b) {
  if (!a || !b) {
    return false;
  }
  const left = String(a.requestId || a.id || a.timestamp || a.time || "");
  const right = String(b.requestId || b.id || b.timestamp || b.time || "");
  return left && right && left === right;
}

function accountLoginName(account) {
  return String(account.loginName || account.name || account.accountName || account.id || "");
}

function accountLabel(account) {
  return accountLoginName(account) || "Account";
}

function accountSubline(account) {
  const characterNames = Array.isArray(account.characterNames) ? account.characterNames : [];
  const parts = [
    account.locked === true ? "Locked" : account.locked === false ? "Unlocked" : "",
    characterNames.length ? `${characterNames.length} characters` : "",
    account.email || "",
    account.securityCode ? "Security code present" : ""
  ].filter(Boolean);
  return parts.length ? parts.join(" · ") : "No structured metadata returned.";
}

function formatServerTitle(server) {
  return `${server.description} (#${server.serverId})`;
}

function formatServerSubline(server) {
  return [server.state, `${server.currentConnections}/${server.maximumConnections} connections`].filter(Boolean).join(" · ");
}

function formatPlayerTitle(player) {
  return player.characterName;
}

function formatPlayerSubline(player) {
  return [player.accountName, player.characterClass, player.mapName, `Map ${player.mapId}`, `X ${player.x}`, `Y ${player.y}`].filter(Boolean).join(" · ");
}

function formatEntityTitle(entity) {
  return entity.name || entity.definitionId || "Unnamed";
}

function formatEntitySubline(entity) {
  const parts = [
    entity.definitionId,
    entity.group,
    entity.number,
    entity.maximumItemLevel,
    entity.baseDurability,
    entity.objectKind,
    entity.level
  ].filter((value) => value !== undefined && value !== null && value !== "");
  return parts.length ? parts.map(String).join(" · ") : "No structured metadata returned.";
}

function formatLogTitle(entry) {
  return String(entry.line || entry.message || entry.text || entry.detail || entry.summary || "Log entry");
}

function formatLogSubline(entry) {
  const parts = [
    entry.timestamp || entry.time || "",
    entry.severity || entry.level || "",
    entry.component || entry.source || "",
    entry.requestId || ""
  ].filter(Boolean);
  return parts.length ? parts.join(" · ") : "Log entry";
}

function formatAuditTitle(entry) {
  return String(entry.action || entry.intent || entry.message || entry.requestId || "Audit entry");
}

function formatAuditSubline(entry) {
  const parts = [entry.target, entry.result, entry.completedAtUtc || entry.startedAtUtc || entry.completedAt || entry.startedAt || entry.timestamp || entry.time].filter(Boolean);
  return parts.length ? parts.join(" · ") : "Audit entry";
}

function makeSkeleton(count, label) {
  const wrapper = document.createElement("div");
  wrapper.className = "stacked-list";
  for (let index = 0; index < count; index += 1) {
    const row = document.createElement("div");
    row.className = "loader skeleton";
    row.style.minHeight = "4rem";
    if (index === 0) {
      row.textContent = label;
    }
    wrapper.appendChild(row);
  }
  return wrapper;
}

function makeEmptyState(text) {
  const empty = document.createElement("div");
  empty.className = "empty-state";
  empty.textContent = text;
  return empty;
}

function cardRow(selected, title, subline, onClick) {
  const row = document.createElement("button");
  row.type = "button";
  row.className = `card-row${selected ? " is-selected" : ""}`;
  row.innerHTML = `
    <span class="card-title">${escapeHtml(title)}</span>
    <span class="card-sub">${escapeHtml(subline)}</span>
  `;
  row.addEventListener("click", onClick);
  return row;
}

function renderKeyValueCard(entity, pairs) {
  const detail = document.createElement("div");
  detail.className = "detail-kv";
  detail.innerHTML = pairs.map(([label, value]) => `
    <div class="detail-line">
      <span>${escapeHtml(label)}</span>
      <span>${escapeHtml(formatValue(value))}</span>
    </div>
  `).join("");
  return detail;
}

function renderGenericObject(entity, preferredKeys) {
  const pairs = [];
  const used = new Set();
  for (const key of preferredKeys) {
    if (entity && Object.prototype.hasOwnProperty.call(entity, key)) {
      pairs.push([prettyLabel(key), entity[key]]);
      used.add(key);
    }
  }
  for (const [key, value] of Object.entries(entity || {})) {
    if (used.has(key) || typeof value === "object" && value !== null) {
      continue;
    }
    pairs.push([prettyLabel(key), value]);
    if (pairs.length >= 12) {
      break;
    }
  }
  return renderKeyValueCard(entity, pairs.length ? pairs : [["Value", "No structured fields returned."]]);
}

function prettyLabel(key) {
  return key.replace(/([a-z])([A-Z])/g, "$1 $2").replace(/[_-]/g, " ").replace(/\b\w/g, (match) => match.toUpperCase());
}

function formatValue(value) {
  if (value === null || value === undefined || value === "") {
    return "—";
  }
  if (typeof value === "boolean") {
    return value ? "Yes" : "No";
  }
  if (Array.isArray(value) || typeof value === "object") {
    return stringifyJson(value);
  }
  return String(value);
}

function stringifyJson(value) {
  if (typeof value === "string") {
    return value;
  }
  return JSON.stringify(value, null, 2);
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;")
    .replaceAll("'", "&#39;");
}

function quickToTemplate(quick) {
  switch (quick) {
    case "summon":
      return "summon-monster";
    case "drop-item":
      return "drop-item";
    case "teleport":
      return "teleport";
    case "disconnect":
      return "disconnect";
    default:
      return "broadcast";
  }
}

function openTemplateIfNeeded(templateKey) {
  setTemplate(templateKey);
  setPage("world");
}

function readStorage(key) {
  try {
    return sessionStorage.getItem(key);
  } catch {
    return null;
  }
}

function saveStorage(key, value) {
  try {
    if (value === undefined || value === null || value === "") {
      sessionStorage.removeItem(key);
    } else {
      sessionStorage.setItem(key, String(value));
    }
  } catch {
    // Ignore storage failures.
  }
}

function safeJson(value) {
  if (!value) {
    return null;
  }
  try {
    return JSON.parse(value);
  } catch {
    return null;
  }
}

function createUuid() {
  if (crypto?.randomUUID) {
    return crypto.randomUUID();
  }
  return "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx".replace(/[xy]/g, (char) => {
    const random = Math.random() * 16 | 0;
    const value = char === "x" ? random : (random & 0x3 | 0x8);
    return value.toString(16);
  });
}

async function copyText(value) {
  if (!value) {
    showToast("Nothing to copy.", "warn");
    return;
  }
  try {
    await navigator.clipboard.writeText(value);
    showToast("Copied to clipboard.", "success");
  } catch {
    showToast("Clipboard access failed.", "error");
  }
}

function showToast(message, kind = "success") {
  const toast = document.createElement("div");
  toast.className = `toast is-${kind}`;
  toast.textContent = message;
  el.toastRegion.appendChild(toast);
  window.setTimeout(() => toast.remove(), 3600);
}

function capitalize(value) {
  const text = String(value || "");
  return text.charAt(0).toUpperCase() + text.slice(1);
}
