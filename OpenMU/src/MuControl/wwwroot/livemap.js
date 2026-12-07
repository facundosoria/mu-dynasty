// Reusable 2D canvas renderer for the live map and the spot editor.
//
// The legacy Blazor live map (OpenMU/src/Web/Map) pushed every object through the Blazor circuit
// into a three.js scene. MuControl cannot consume that transport, and its CSP forbids CDN scripts,
// so this module renders the same picture from plain REST snapshots onto a 2D canvas.
//
// Coordinate system, the part that is easy to get wrong:
// GameMapTerrain indexes WalkMap[gameX, gameY], and its ToImage() writes bitmap[x, y] while reading
// WalkMap[y, x]. The rendered PNG is therefore transposed relative to the game coordinates:
//
//     horizontal pixel axis == game Y      vertical pixel axis == game X
//
// That matches the legacy three.js mapping (position.y = 128 - gameX, position.x = gameY - 128).
// Everything goes through gameToPixel/pixelToGame below so the rule lives in exactly one place.

const TERRAIN_SIDE = 256;

// The palette of the legacy live map, kept identical so both panels look the same.
const COLORS = {
  player: "#BE88E0",
  playerSelected: "#FFFFFF",
  monster: "#C85050",
  passive: "#5050C8",
  invasion: "#FFD700",
  otherNpc: "#C8C850",
  // Spot rectangles, one colour per kind so normal, hot and the game's original areas are
  // distinguishable at a glance.
  spotNormal: "#4DA3FF",
  spotHot: "#FF7A45",
  spotOther: "#8A8FA3",
  spawnAreaHighlight: "#7FD1FF",
  spawnAreaArmed: "#F1BF63",
  pendingSpot: "#3FD68C",
  pendingMove: "#F1BF63",
  label: "#F4F6FB",
  labelBackdrop: "rgba(9, 12, 20, 0.72)"
};

const DEFAULT_TOGGLES = {
  players: true,
  mobs: true,
  invasionMobs: true,
  npcs: true,
  names: false,
  spotNormal: true,
  spotHot: true,
  spotOther: true
};

/** Monster quantity of each spot kind, mirroring the server-side constants. */
const NORMAL_SPOT_QUANTITY = 5;
const HOT_SPOT_QUANTITY = 7;

/**
 * Classifies a spawn area by its monster quantity: the spot editor creates 5 for a normal spot and
 * 7 for a hot spot, and everything else is an area that shipped with the game.
 */
export function classifySpot(area) {
  if (area?.quantity === NORMAL_SPOT_QUANTITY) {
    return "normal";
  }
  if (area?.quantity === HOT_SPOT_QUANTITY) {
    return "hot";
  }
  return "other";
}

/**
 * Creates a map view bound to a canvas element.
 *
 * The view is transport agnostic: the page fetches snapshots and hands them over via setSnapshot.
 *
 * @param {HTMLCanvasElement} canvas the canvas to draw on.
 * @param {object} [options] optional callbacks: onTerrainClick({x, y}), onObjectClick(object), onHoverChange(object|null).
 */
export function createMapView(canvas, options = {}) {
  const context = canvas.getContext("2d");
  const state = {
    terrainImage: null,
    objects: new Map(),
    spawnAreas: [],
    highlightedSpawnAreaId: null,
    armedSpawnAreaId: null,
    pendingSpot: null,
    pendingMove: null,
    selectedObjectId: null,
    highlightedName: "",
    toggles: { ...DEFAULT_TOGGLES },
    hovered: null,
    terrainOnlyClicks: false,
    // Spot drag-and-drop (Spot Editor only, see onMouseDown/onMouseMove/onMouseUp below).
    dragCandidate: null,
    isDragging: false,
    dragCursorPx: 0,
    dragCursorPy: 0,
    suppressNextClick: false,
    // Snapshot timing, used to interpolate movement between polls instead of snapping.
    lastSnapshotAt: 0,
    interpolationMs: 1000,
    destroyed: false,
    frameHandle: 0
  };

  function scale() {
    // The canvas is kept square by CSS; use the smaller side so a stray non-square size still fits.
    return Math.min(canvas.width, canvas.height) / TERRAIN_SIDE;
  }

  function gameToPixel(gameX, gameY) {
    const unit = scale();
    return { px: gameY * unit, py: gameX * unit };
  }

  function pixelToGame(px, py) {
    const unit = scale();
    return {
      x: clampTile(Math.floor(py / unit)),
      y: clampTile(Math.floor(px / unit))
    };
  }

  function clampTile(value) {
    if (!Number.isFinite(value)) {
      return 0;
    }
    return Math.min(TERRAIN_SIDE - 1, Math.max(0, value));
  }

  function setTerrain(pngBase64) {
    if (!pngBase64) {
      state.terrainImage = null;
      requestDraw();
      return;
    }

    const image = new Image();
    image.decoding = "sync";
    image.onload = () => {
      state.terrainImage = terrainToEdges(image);
      requestDraw();
    };
    image.onerror = () => {
      state.terrainImage = null;
      requestDraw();
    };
    image.src = pngBase64.startsWith("data:") ? pngBase64 : `data:image/png;base64,${pngBase64}`;
  }

  /**
   * Reproduces the legacy live map's terrain shader (TerrainShader.ts) on a plain canvas.
   *
   * The server's terrain PNG is a flat per-tile mosaic of exactly 3 colors (black = blocked,
   * gray = safezone, green = walkable), one pixel per tile, no lines. The legacy shader compares
   * every pixel against its 8 neighbours: a tile whose neighbourhood is uniform gets darkened to
   * near-black, a tile on a boundary (any neighbour differs) keeps its original color at full
   * brightness. That is what turns the solid color mosaic into thin colored line art. This runs
   * once per terrain load (not per frame), on the native 256x256 image, so it is cheap.
   */
  function terrainToEdges(image) {
    const side = image.width;
    const source = document.createElement("canvas");
    source.width = side;
    source.height = side;
    const sourceContext = source.getContext("2d");
    sourceContext.imageSmoothingEnabled = false;
    sourceContext.drawImage(image, 0, 0);

    const { data } = sourceContext.getImageData(0, 0, side, side);
    const output = sourceContext.createImageData(side, side);
    const out = output.data;

    const at = (x, y) => {
      const cx = Math.min(side - 1, Math.max(0, x));
      const cy = Math.min(side - 1, Math.max(0, y));
      return ((cy * side) + cx) * 4;
    };

    for (let y = 0; y < side; y++) {
      for (let x = 0; x < side; x++) {
        const i = at(x, y);
        const r = data[i];
        const g = data[i + 1];
        const b = data[i + 2];

        let isEdge = false;
        for (let dy = -1; dy <= 1 && !isEdge; dy++) {
          for (let dx = -1; dx <= 1; dx++) {
            if (dx === 0 && dy === 0) {
              continue;
            }
            const n = at(x + dx, y + dy);
            if (data[n] !== r || data[n + 1] !== g || data[n + 2] !== b) {
              isEdge = true;
              break;
            }
          }
        }

        out[i] = isEdge ? r : 0;
        out[i + 1] = isEdge ? g : 0;
        out[i + 2] = isEdge ? b : 0;
        out[i + 3] = 255;
      }
    }

    sourceContext.putImageData(output, 0, 0);
    return source;
  }

  /**
   * Applies a new object snapshot. Positions of already known objects are interpolated from where
   * they were drawn last, so movement looks continuous at any poll interval.
   */
  function setSnapshot(snapshot, { interpolationMs } = {}) {
    if (typeof interpolationMs === "number" && interpolationMs > 0) {
      state.interpolationMs = interpolationMs;
    }

    const players = snapshot?.players || [];
    const npcs = snapshot?.npcs || [];
    const next = new Map();

    for (const player of players) {
      next.set(`p${player.id}`, mergeObject(`p${player.id}`, {
        kind: "player",
        id: player.id,
        name: player.name,
        x: player.x,
        y: player.y,
        direction: player.direction,
        level: player.level,
        characterClass: player.characterClass,
        currentHealth: player.currentHealth,
        maximumHealth: player.maximumHealth
      }));
    }

    for (const npc of npcs) {
      next.set(`n${npc.id}`, mergeObject(`n${npc.id}`, {
        kind: "npc",
        id: npc.id,
        monsterNumber: npc.monsterNumber,
        name: npc.name,
        x: npc.x,
        y: npc.y,
        direction: npc.direction,
        objectKind: npc.objectKind,
        isInvasion: npc.isInvasion,
        currentHealth: npc.currentHealth,
        maximumHealth: npc.maximumHealth
      }));
    }

    state.objects = next;
    state.lastSnapshotAt = performance.now();
    requestDraw();
  }

  function mergeObject(key, incoming) {
    const previous = state.objects.get(key);
    if (!previous) {
      return { ...incoming, drawX: incoming.x, drawY: incoming.y, fromX: incoming.x, fromY: incoming.y };
    }

    return {
      ...previous,
      ...incoming,
      // Interpolate from where the object was last drawn, not from the previous snapshot position,
      // so a snapshot arriving mid-tween does not cause a visible jump backwards.
      fromX: previous.drawX ?? previous.x,
      fromY: previous.drawY ?? previous.y
    };
  }

  function setSpawnAreas(areas) {
    state.spawnAreas = Array.isArray(areas) ? areas : [];
    requestDraw();
  }

  function setHighlightedSpawnArea(spawnAreaId) {
    state.highlightedSpawnAreaId = spawnAreaId || null;
    requestDraw();
  }

  /**
   * Sets the preview box of the spot which is about to be created.
   *
   * @param {{x1: number, x2: number, y1: number, y2: number, centerX: number, centerY: number}|null} box
   */
  function setPendingSpot(box) {
    state.pendingSpot = box;
    requestDraw();
  }

  function setToggles(toggles) {
    state.toggles = { ...state.toggles, ...(toggles || {}) };
    requestDraw();
  }

  function setSelectedObject(objectKey) {
    state.selectedObjectId = objectKey || null;
    requestDraw();
  }

  /** Highlights every player whose name contains the given text. */
  function setHighlightedName(name) {
    state.highlightedName = (name || "").trim().toLowerCase();
    requestDraw();
  }

  function isVisible(object) {
    if (object.kind === "player") {
      return state.toggles.players;
    }
    if (object.isInvasion) {
      return state.toggles.invasionMobs;
    }
    if (object.objectKind === "Monster") {
      return state.toggles.mobs;
    }
    return state.toggles.npcs;
  }

  function colorOf(object) {
    if (object.kind === "player") {
      const key = `p${object.id}`;
      const highlighted = state.selectedObjectId === key
        || (state.highlightedName && (object.name || "").toLowerCase().includes(state.highlightedName));
      return highlighted ? COLORS.playerSelected : COLORS.player;
    }
    if (object.isInvasion) {
      return COLORS.invasion;
    }
    if (object.objectKind === "Monster") {
      return COLORS.monster;
    }
    if (object.objectKind === "PassiveNpc" || object.objectKind === "Guard") {
      return COLORS.passive;
    }
    return COLORS.otherNpc;
  }

  function sizeOf(object) {
    const unit = scale();
    const base = Math.max(3, unit * 4);
    if (object.kind === "player") {
      const key = `p${object.id}`;
      const highlighted = state.selectedObjectId === key
        || (state.highlightedName && (object.name || "").toLowerCase().includes(state.highlightedName));
      return highlighted ? base * 1.5 : base;
    }
    return base;
  }

  function requestDraw() {
    if (state.destroyed || state.frameHandle) {
      return;
    }
    state.frameHandle = requestAnimationFrame(frame);
  }

  function frame() {
    state.frameHandle = 0;
    if (state.destroyed) {
      return;
    }

    const progress = state.interpolationMs > 0
      ? Math.min(1, (performance.now() - state.lastSnapshotAt) / state.interpolationMs)
      : 1;

    let moving = false;
    for (const object of state.objects.values()) {
      const fromX = object.fromX ?? object.x;
      const fromY = object.fromY ?? object.y;
      object.drawX = fromX + ((object.x - fromX) * progress);
      object.drawY = fromY + ((object.y - fromY) * progress);
      if (progress < 1 && (fromX !== object.x || fromY !== object.y)) {
        moving = true;
      }
    }

    draw();

    if (moving) {
      state.frameHandle = requestAnimationFrame(frame);
    }
  }

  function draw() {
    const width = canvas.width;
    const height = canvas.height;
    context.clearRect(0, 0, width, height);

    const unit = scale();
    const side = TERRAIN_SIDE * unit;

    if (state.terrainImage) {
      context.imageSmoothingEnabled = false;
      context.drawImage(state.terrainImage, 0, 0, side, side);
    } else {
      context.fillStyle = "#0b0e15";
      context.fillRect(0, 0, side, side);
    }

    drawSpawnAreas(unit);
    drawPendingSpot(unit);
    drawPendingMove(unit);
    drawDragGhost(unit);
    drawObjects();
  }

  const SPOT_STYLES = {
    normal: { stroke: COLORS.spotNormal, fill: "rgba(77, 163, 255, 0.12)" },
    hot: { stroke: COLORS.spotHot, fill: "rgba(255, 122, 69, 0.16)" },
    other: { stroke: COLORS.spotOther, fill: "rgba(138, 143, 163, 0.08)" }
  };

  function isSpotVisible(kind) {
    if (kind === "normal") {
      return state.toggles.spotNormal;
    }
    if (kind === "hot") {
      return state.toggles.spotHot;
    }
    return state.toggles.spotOther;
  }

  /** A bit bigger than a mob dot (unit*4, see sizeOf()), so a radius-0 spot is still easy to see and click. */
  function minSpotIconPx(unit) {
    return Math.max(3, unit * 4) + 6;
  }

  /**
   * The tile box used for both drawing and hit-testing a spot: the raw area, widened around its
   * center for a normal/hot spot whose real size would render/hit-test smaller than minSpotIconPx.
   * Sharing this between drawSpawnAreas and findSpotsAtTile keeps the drawn icon and the clickable
   * area in sync - otherwise a visually bigger icon with a tiny real hit box reads as broken clicks.
   */
  function spotHitTileBox(area, unit) {
    let x1 = Math.min(area.x1, area.x2);
    let x2 = Math.max(area.x1, area.x2);
    let y1 = Math.min(area.y1, area.y2);
    let y2 = Math.max(area.y1, area.y2);
    if (classifySpot(area) === "other") {
      return { x1, x2, y1, y2 };
    }

    const minPx = minSpotIconPx(unit);
    const minTiles = minPx / unit;
    // x spans the vertical/py pixel axis, y spans the horizontal/px pixel axis (see the coordinate
    // system note at the top of this file), but both are widened the same way in tile units.
    if ((x2 - x1 + 1) * unit < minPx) {
      const extra = (minTiles - (x2 - x1 + 1)) / 2;
      x1 -= extra;
      x2 += extra;
    }
    if ((y2 - y1 + 1) * unit < minPx) {
      const extra = (minTiles - (y2 - y1 + 1)) / 2;
      y1 -= extra;
      y2 += extra;
    }
    return { x1, x2, y1, y2 };
  }

  function drawSpawnAreas(unit) {
    if (state.spawnAreas.length === 0) {
      return;
    }

    for (const area of state.spawnAreas) {
      const kind = classifySpot(area);
      if (!isSpotVisible(kind)) {
        continue;
      }

      if (state.isDragging && state.armedSpawnAreaId === area.id) {
        // Drawn as a ghost stuck to the cursor instead (drawDragGhost), so it doesn't also sit at its
        // old spot while being dragged.
        continue;
      }

      const rect = areaToRect(spotHitTileBox(area, unit), unit);
      const armed = state.armedSpawnAreaId === area.id;
      const highlighted = !armed && state.highlightedSpawnAreaId === area.id;
      const style = SPOT_STYLES[kind];
      if (armed) {
        context.save();
        context.setLineDash([4, 3]);
        context.strokeStyle = COLORS.spawnAreaArmed;
        context.fillStyle = "rgba(241, 191, 99, 0.22)";
        context.lineWidth = 2;
        context.fillRect(rect.left, rect.top, rect.width, rect.height);
        context.strokeRect(rect.left, rect.top, rect.width, rect.height);
        context.restore();
        continue;
      }
      context.strokeStyle = highlighted ? COLORS.spawnAreaHighlight : style.stroke;
      context.fillStyle = highlighted ? "rgba(127, 209, 255, 0.22)" : style.fill;
      context.lineWidth = highlighted ? 2 : 1;
      context.fillRect(rect.left, rect.top, rect.width, rect.height);
      context.strokeRect(rect.left, rect.top, rect.width, rect.height);
    }
  }

  function drawPendingMove(unit) {
    if (!state.pendingMove) {
      return;
    }

    const rect = areaToRect(state.pendingMove, unit);
    context.save();
    context.setLineDash([4, 3]);
    context.lineWidth = 2;
    context.strokeStyle = COLORS.pendingMove;
    context.fillStyle = "rgba(241, 191, 99, 0.18)";
    context.fillRect(rect.left, rect.top, rect.width, rect.height);
    context.strokeRect(rect.left, rect.top, rect.width, rect.height);
    context.restore();

    if (Number.isFinite(state.pendingMove.centerX) && Number.isFinite(state.pendingMove.centerY)) {
      const center = gameToPixel(state.pendingMove.centerX, state.pendingMove.centerY);
      context.fillStyle = COLORS.pendingMove;
      const dot = Math.max(3, unit * 3);
      context.fillRect(center.px - (dot / 2), center.py - (dot / 2), dot, dot);
    }
  }

  /** While actively dragging a spot, draws it stuck to the raw cursor pixel instead of the tile grid. */
  function drawDragGhost(unit) {
    if (!state.isDragging || !state.dragCandidate) {
      return;
    }

    const box = spotHitTileBox(state.dragCandidate.area, unit);
    const size = areaToRect(box, unit);
    const left = state.dragCursorPx - (size.width / 2);
    const top = state.dragCursorPy - (size.height / 2);

    context.save();
    context.globalAlpha = 0.85;
    context.setLineDash([4, 3]);
    context.lineWidth = 2;
    context.strokeStyle = COLORS.pendingMove;
    context.fillStyle = "rgba(241, 191, 99, 0.32)";
    context.fillRect(left, top, size.width, size.height);
    context.strokeRect(left, top, size.width, size.height);
    context.restore();
  }

  function drawPendingSpot(unit) {
    if (!state.pendingSpot) {
      return;
    }

    const rect = areaToRect(state.pendingSpot, unit);
    context.save();
    context.setLineDash([4, 3]);
    context.lineWidth = 2;
    context.strokeStyle = COLORS.pendingSpot;
    context.fillStyle = "rgba(63, 214, 140, 0.18)";
    context.fillRect(rect.left, rect.top, rect.width, rect.height);
    context.strokeRect(rect.left, rect.top, rect.width, rect.height);
    context.restore();

    if (Number.isFinite(state.pendingSpot.centerX) && Number.isFinite(state.pendingSpot.centerY)) {
      const center = gameToPixel(state.pendingSpot.centerX, state.pendingSpot.centerY);
      context.fillStyle = COLORS.pendingSpot;
      const dot = Math.max(3, unit * 3);
      context.fillRect(center.px - (dot / 2), center.py - (dot / 2), dot, dot);
    }
  }

  // The rectangle spans whole tiles, so the upper bound gets one extra tile of width.
  function areaToRect(area, unit) {
    const topLeft = gameToPixel(Math.min(area.x1, area.x2), Math.min(area.y1, area.y2));
    const spanX = Math.abs(area.x2 - area.x1) + 1;
    const spanY = Math.abs(area.y2 - area.y1) + 1;
    return {
      left: topLeft.px,
      top: topLeft.py,
      width: spanY * unit,
      height: spanX * unit
    };
  }

  function drawObjects() {
    const labels = [];
    for (const [key, object] of state.objects) {
      if (!isVisible(object)) {
        continue;
      }

      const { px, py } = gameToPixel(object.drawX ?? object.x, object.drawY ?? object.y);
      const size = sizeOf(object);
      context.fillStyle = colorOf(object);
      context.beginPath();
      context.arc(px, py, size / 2, 0, Math.PI * 2);
      context.fill();

      if (state.hovered === key) {
        context.strokeStyle = "#FFFFFF";
        context.lineWidth = 1;
        context.beginPath();
        context.arc(px, py, (size / 2) + 1.5, 0, Math.PI * 2);
        context.stroke();
      }

      if (state.toggles.names && object.name) {
        labels.push({ text: object.name, px, py: py - size });
      }
    }

    // Labels are drawn last so no object square can cover them.
    if (labels.length > 0) {
      drawLabels(labels);
    }
  }

  function drawLabels(labels) {
    context.font = "10px ui-monospace, SFMono-Regular, Menlo, monospace";
    context.textAlign = "center";
    context.textBaseline = "bottom";
    for (const label of labels) {
      const width = context.measureText(label.text).width + 6;
      context.fillStyle = COLORS.labelBackdrop;
      context.fillRect(label.px - (width / 2), label.py - 12, width, 12);
      context.fillStyle = COLORS.label;
      context.fillText(label.text, label.px, label.py);
    }
  }

  function canvasPointFromEvent(event) {
    const bounds = canvas.getBoundingClientRect();
    // The CSS size and the backing-store size differ on high-DPI displays.
    const scaleX = canvas.width / bounds.width;
    const scaleY = canvas.height / bounds.height;
    return {
      px: (event.clientX - bounds.left) * scaleX,
      py: (event.clientY - bounds.top) * scaleY
    };
  }

  function findObjectAt(px, py) {
    let best = null;
    let bestDistance = Number.POSITIVE_INFINITY;
    const threshold = Math.max(6, scale() * 5);

    for (const [key, object] of state.objects) {
      if (!isVisible(object)) {
        continue;
      }
      const position = gameToPixel(object.drawX ?? object.x, object.drawY ?? object.y);
      const distance = Math.hypot(position.px - px, position.py - py);
      if (distance <= threshold && distance < bestDistance) {
        best = { key, object };
        bestDistance = distance;
      }
    }

    return best;
  }

  function onClick(event) {
    // A real drag still fires a click on mouseup (same element for mousedown/mouseup), which would
    // otherwise re-arm or re-trigger something right after the drop already handled it.
    if (state.suppressNextClick) {
      state.suppressNextClick = false;
      return;
    }

    const { px, py } = canvasPointFromEvent(event);
    const tile = pixelToGame(px, py);

    // On the Spot Editor (the only caller which passes onSpotClick), a spot under the click wins over
    // a live mob standing on the same tile - clicking to arm/place a spot is the point of that page,
    // so a mob there shouldn't be able to steal the click.
    if (!state.terrainOnlyClicks && typeof options.onSpotClick === "function") {
      const spots = findSpotsAtTile(tile);
      if (spots.length > 0) {
        options.onSpotClick(spots[0], tile);
        return;
      }
    }

    // In terrain-only mode every click is a tile click. Without it, clicking a tile that happens to
    // have a mob on it selects the mob instead, which makes some tiles impossible to target.
    const hit = state.terrainOnlyClicks ? null : findObjectAt(px, py);
    if (hit && typeof options.onObjectClick === "function") {
      options.onObjectClick({ key: hit.key, ...hit.object });
      return;
    }

    if (typeof options.onTerrainClick === "function") {
      options.onTerrainClick(tile);
    }
  }

  /**
   * When enabled, clicks always report the tile and never pick an object.
   * Hover and right-click keep identifying objects, so inspection still works.
   */
  function setTerrainOnlyClicks(enabled) {
    state.terrainOnlyClicks = Boolean(enabled);
    canvas.style.cursor = "crosshair";
  }

  const DRAG_THRESHOLD_PX = 4;

  /** Picks up an existing spot for a real drag, on the Spot Editor only (mirrors onClick's spot gate). */
  function onMouseDown(event) {
    if (state.terrainOnlyClicks || typeof options.onSpotDragStart !== "function" || event.button !== 0) {
      return;
    }
    const { px, py } = canvasPointFromEvent(event);
    const tile = pixelToGame(px, py);
    const spots = findSpotsAtTile(tile);
    if (spots.length > 0) {
      state.dragCandidate = { area: spots[0], startPx: px, startPy: py };
    }
  }

  function onMouseMove(event) {
    const { px, py } = canvasPointFromEvent(event);

    if (state.dragCandidate && !state.isDragging) {
      const moved = Math.hypot(px - state.dragCandidate.startPx, py - state.dragCandidate.startPy);
      if (moved >= DRAG_THRESHOLD_PX) {
        state.isDragging = true;
        canvas.style.cursor = "grabbing";
        window.addEventListener("mouseup", onWindowMouseUp);
        options.onSpotDragStart(state.dragCandidate.area);
      }
    }

    if (state.isDragging) {
      // Follow the raw cursor pixel, not the tile grid, so the icon reads as actually stuck to the
      // mouse instead of hopping tile-to-tile. The tile only matters again once it's dropped.
      state.dragCursorPx = px;
      state.dragCursorPy = py;
      requestDraw();
      return;
    }

    const hit = findObjectAt(px, py);
    const key = hit?.key ?? null;
    const tile = pixelToGame(px, py);

    if (key !== state.hovered) {
      state.hovered = key;
      canvas.style.cursor = key && !state.terrainOnlyClicks ? "pointer" : "crosshair";
      requestDraw();
    }

    if (typeof options.onHoverChange === "function") {
      options.onHoverChange(hit ? { key: hit.key, ...hit.object, tile } : { tile });
    }
  }

  /** Ends a drag from a mouseup anywhere in the window, not just over the canvas (dropping past its edge). */
  function onWindowMouseUp(event) {
    window.removeEventListener("mouseup", onWindowMouseUp);
    if (!state.isDragging) {
      state.dragCandidate = null;
      return;
    }

    const { px, py } = canvasPointFromEvent(event);
    const tile = pixelToGame(px, py);
    if (typeof options.onSpotDragEnd === "function") {
      options.onSpotDragEnd(state.dragCandidate.area, tile);
    }

    state.isDragging = false;
    state.dragCandidate = null;
    state.suppressNextClick = true;
    canvas.style.cursor = "crosshair";
    requestDraw();
  }

  /** Spot rectangles containing a tile, smallest first so the most specific one is offered first. */
  function findSpotsAtTile(tile) {
    const unit = scale();
    return state.spawnAreas
      .filter((area) => isSpotVisible(classifySpot(area)))
      .filter((area) => {
        const box = spotHitTileBox(area, unit);
        return tile.x >= box.x1 && tile.x <= box.x2 && tile.y >= box.y1 && tile.y <= box.y2;
      })
      .sort((a, b) => spotTileCount(a) - spotTileCount(b));
  }

  function spotTileCount(area) {
    return (Math.abs(area.x2 - area.x1) + 1) * (Math.abs(area.y2 - area.y1) + 1);
  }

  function onContextMenu(event) {
    if (typeof options.onContextMenu !== "function") {
      return;
    }

    event.preventDefault();
    const { px, py } = canvasPointFromEvent(event);
    const hit = findObjectAt(px, py);
    const tile = pixelToGame(px, py);
    options.onContextMenu({
      tile,
      object: hit ? { key: hit.key, ...hit.object } : null,
      spots: findSpotsAtTile(tile),
      clientX: event.clientX,
      clientY: event.clientY
    });
  }

  function onMouseLeave() {
    if (state.hovered !== null) {
      state.hovered = null;
      requestDraw();
    }
    if (typeof options.onHoverChange === "function") {
      options.onHoverChange(null);
    }
  }

  canvas.addEventListener("click", onClick);
  canvas.addEventListener("mousedown", onMouseDown);
  canvas.addEventListener("mousemove", onMouseMove);
  canvas.addEventListener("mouseleave", onMouseLeave);
  canvas.addEventListener("contextmenu", onContextMenu);

  function destroy() {
    state.destroyed = true;
    if (state.frameHandle) {
      cancelAnimationFrame(state.frameHandle);
      state.frameHandle = 0;
    }
    canvas.removeEventListener("click", onClick);
    canvas.removeEventListener("mousedown", onMouseDown);
    canvas.removeEventListener("mousemove", onMouseMove);
    canvas.removeEventListener("mouseleave", onMouseLeave);
    canvas.removeEventListener("contextmenu", onContextMenu);
    window.removeEventListener("mouseup", onWindowMouseUp);
  }

  function clear() {
    state.objects = new Map();
    state.spawnAreas = [];
    state.pendingSpot = null;
    state.armedSpawnAreaId = null;
    state.pendingMove = null;
    requestDraw();
  }

  function setArmedSpawnArea(spawnAreaId) {
    state.armedSpawnAreaId = spawnAreaId || null;
    requestDraw();
  }

  function setPendingMove(box) {
    state.pendingMove = box || null;
    requestDraw();
  }

  requestDraw();

  return {
    setTerrain,
    setSnapshot,
    setSpawnAreas,
    setHighlightedSpawnArea,
    setArmedSpawnArea,
    setPendingSpot,
    setPendingMove,
    setToggles,
    setSelectedObject,
    setHighlightedName,
    setTerrainOnlyClicks,
    clear,
    destroy,
    redraw: requestDraw
  };
}

/**
 * Computes the tile box of a spot from its center and radius, clamped to the terrain bounds.
 * Mirrors the server-side computation so the preview matches what will be created.
 */
export function computeSpotBox(centerX, centerY, radius) {
  const clamp = (value) => Math.min(TERRAIN_SIDE - 1, Math.max(0, value));
  return {
    centerX,
    centerY,
    x1: clamp(centerX - radius),
    x2: clamp(centerX + radius),
    y1: clamp(centerY - radius),
    y2: clamp(centerY + radius)
  };
}

export const MAP_COLORS = COLORS;
export const MAP_TERRAIN_SIDE = TERRAIN_SIDE;
