/*
 * The lightning of the approved design (Apertura.dc.html), on a drawing of 1440 × 800. The
 * paths are copied as they are. `scripts/build-hero-fire.ts` turns the timings into CSS.
 */

/** Seconds of the flash of the whole sky, and of one way of the drift of the fog. */
export const SKY = { flash: 11, drift: 20 } as const;

export interface BoltPath {
  readonly d: string;
  readonly stroke: string;
  readonly width: number;
  /** The blurred halo around the bolt. */
  readonly glow: boolean;
}

export interface Bolt {
  /** Seconds between two strikes, and before the first one. */
  readonly duration: number;
  readonly delay: number;
  readonly paths: readonly BoltPath[];
  /** The light where it hits the ground. */
  readonly impact: {
    readonly cx: number;
    readonly cy: number;
    readonly rx: number;
    readonly ry: number;
  };
}

/** A glint on a spear or a helmet of the crowd, lit by the closest bolt. */
export interface Glint {
  readonly cx: number;
  readonly cy: number;
  readonly r: number;
  readonly duration: number;
  readonly delay: number;
}

export const BOLTS: readonly Bolt[] = [
  {
    duration: 7,
    delay: 1,
    paths: [
      {
        d: 'M1188 96 L1172 160 L1194 176 L1166 250 L1186 262 L1150 352 L1170 366 L1142 470',
        stroke: '#b79bff',
        width: 10,
        glow: true,
      },
      {
        d: 'M1188 96 L1172 160 L1194 176 L1166 250 L1186 262 L1150 352 L1170 366 L1142 470',
        stroke: '#f6f2ff',
        width: 2.4,
        glow: false,
      },
      { d: 'M1186 262 L1222 300 L1214 330 L1246 372', stroke: '#e1d6ff', width: 1.4, glow: false },
    ],
    impact: { cx: 1142, cy: 472, rx: 90, ry: 26 },
  },
  {
    duration: 9,
    delay: 3.5,
    paths: [
      {
        d: 'M1300 180 L1286 236 L1306 248 L1278 318 L1296 330 L1268 430',
        stroke: '#b79bff',
        width: 9,
        glow: true,
      },
      {
        d: 'M1300 180 L1286 236 L1306 248 L1278 318 L1296 330 L1268 430',
        stroke: '#f6f2ff',
        width: 2,
        glow: false,
      },
      { d: 'M1296 330 L1330 368 L1322 400', stroke: '#e1d6ff', width: 1.2, glow: false },
    ],
    impact: { cx: 1268, cy: 432, rx: 80, ry: 22 },
  },
  {
    duration: 6,
    delay: 2.2,
    paths: [
      {
        d: 'M1395 250 L1384 300 L1400 310 L1380 380 L1392 388 L1376 440',
        stroke: '#b79bff',
        width: 7,
        glow: true,
      },
      {
        d: 'M1395 250 L1384 300 L1400 310 L1380 380 L1392 388 L1376 440',
        stroke: '#f6f2ff',
        width: 1.5,
        glow: false,
      },
    ],
    impact: { cx: 1376, cy: 442, rx: 60, ry: 16 },
  },
  {
    duration: 11,
    delay: 6,
    paths: [
      {
        d: 'M1068 140 L1056 200 L1074 212 L1050 290 L1066 300 L1046 380',
        stroke: '#b79bff',
        width: 8,
        glow: true,
      },
      {
        d: 'M1068 140 L1056 200 L1074 212 L1050 290 L1066 300 L1046 380',
        stroke: '#f6f2ff',
        width: 1.8,
        glow: false,
      },
    ],
    impact: { cx: 1046, cy: 384, rx: 70, ry: 18 },
  },
];

export const GLINTS: readonly Glint[] = [
  { cx: 1180, cy: 520, r: 1.8, duration: 7, delay: 1.1 },
  { cx: 1100, cy: 560, r: 1.5, duration: 7, delay: 1.15 },
  { cx: 1220, cy: 600, r: 2, duration: 7, delay: 1.2 },
  { cx: 1300, cy: 500, r: 1.6, duration: 9, delay: 3.6 },
  { cx: 1360, cy: 560, r: 1.8, duration: 9, delay: 3.65 },
  { cx: 1260, cy: 660, r: 2.2, duration: 9, delay: 3.7 },
  { cx: 1400, cy: 500, r: 1.4, duration: 6, delay: 2.3 },
  { cx: 1010, cy: 470, r: 1.5, duration: 11, delay: 6.1 },
  { cx: 920, cy: 520, r: 1.6, duration: 11, delay: 6.15 },
  { cx: 780, cy: 560, r: 1.6, duration: 11, delay: 6.2 },
  { cx: 640, cy: 600, r: 1.8, duration: 7, delay: 1.25 },
  { cx: 980, cy: 640, r: 2, duration: 9, delay: 3.75 },
];
