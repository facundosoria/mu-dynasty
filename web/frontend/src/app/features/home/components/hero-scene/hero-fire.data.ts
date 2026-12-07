/*
 * The fire of the wings, taken once from the approved design (Apertura.dc.html), which draws
 * it on a layer of 670 × 660 units. `scripts/build-hero-fire.ts` turns it into CSS.
 */

export interface FireTongue {
  /** Position of its centre, in per cent of the layer of the wings. */
  readonly left: number;
  readonly top: number;
  /** Seconds. */
  readonly duration: number;
  readonly delay: number;
}

export interface FireEmber extends FireTongue {
  /** Diameter, in per cent of the width of the layer. */
  readonly size: number;
  /** How far it drifts sideways as it rises, in per cent of the width of the layer. */
  readonly drift: number;
}

export const FIRE_TONGUES: readonly FireTongue[] = [
  { left: 78.955, top: 3.939, duration: 2.6, delay: 0 },
  { left: 83.582, top: 9.091, duration: 3.05, delay: 2.68 },
  { left: 83.433, top: 15.152, duration: 3.5, delay: 2.76 },
  { left: 80.149, top: 18.03, duration: 3.95, delay: 2.84 },
  { left: 81.791, top: 20.152, duration: 2.6, delay: 1.12 },
  { left: 88.06, top: 22.424, duration: 3.05, delay: 1.2 },
  { left: 91.642, top: 16.061, duration: 3.5, delay: 1.28 },
  { left: 6.567, top: 7.879, duration: 3.95, delay: 1.36 },
  { left: 6.716, top: 20.455, duration: 2.6, delay: 2.24 },
  { left: 9.851, top: 24.091, duration: 3.05, delay: 2.77 },
  { left: 13.582, top: 21.364, duration: 3.5, delay: 3.3 },
  { left: 15.522, top: 19.697, duration: 3.95, delay: 3.83 },
  { left: 12.836, top: 14.545, duration: 2.6, delay: 0.76 },
  { left: 17.015, top: 6.97, duration: 3.05, delay: 1.29 },
];

export const FIRE_EMBERS: readonly FireEmber[] = [
  { left: 78.955, top: 3.939, size: 0.537, duration: 5.47, delay: -0.4, drift: -0.299 },
  { left: 80, top: 3.939, size: 0.328, duration: 3.43, delay: -1.74, drift: 0.597 },
  { left: 82.239, top: 9.091, size: 0.328, duration: 3.41, delay: -0.31, drift: -0.149 },
  { left: 84.03, top: 9.091, size: 0.358, duration: 3.34, delay: -0.75, drift: 0.597 },
  { left: 84.925, top: 15.152, size: 0.537, duration: 4.6, delay: -1.82, drift: -1.94 },
  { left: 82.985, top: 15.152, size: 0.358, duration: 3.31, delay: -1.39, drift: 1.94 },
  { left: 81.194, top: 18.03, size: 0.507, duration: 3.48, delay: -2.38, drift: -0.746 },
  { left: 79.104, top: 18.03, size: 0.358, duration: 4.6, delay: -0.45, drift: 0.896 },
  { left: 80.597, top: 20.152, size: 0.388, duration: 4.55, delay: -3.1, drift: 0.746 },
  { left: 82.239, top: 20.152, size: 0.537, duration: 5.07, delay: -2.3, drift: 0 },
  { left: 87.91, top: 22.424, size: 0.567, duration: 3.8, delay: -0.93, drift: -1.343 },
  { left: 89.254, top: 22.424, size: 0.627, duration: 3.92, delay: -2.86, drift: 0.149 },
  { left: 91.493, top: 16.061, size: 0.358, duration: 4.66, delay: -1.95, drift: -1.791 },
  { left: 91.642, top: 16.061, size: 0.448, duration: 3.56, delay: -3.43, drift: 0.149 },
  { left: 5.373, top: 7.879, size: 0.597, duration: 5.03, delay: -4.12, drift: 0.597 },
  { left: 6.567, top: 7.879, size: 0.478, duration: 4.87, delay: -3.88, drift: 0.746 },
  { left: 5.522, top: 20.455, size: 0.478, duration: 5.22, delay: -3.46, drift: -0.896 },
  { left: 5.373, top: 20.455, size: 0.537, duration: 4.95, delay: -4.92, drift: -0.746 },
  { left: 10.448, top: 24.091, size: 0.657, duration: 3.88, delay: -1.35, drift: -0.299 },
  { left: 10.448, top: 24.091, size: 0.358, duration: 4.05, delay: -0.24, drift: 0.746 },
  { left: 13.433, top: 21.364, size: 0.448, duration: 3.51, delay: -3.22, drift: -1.045 },
  { left: 14.328, top: 21.364, size: 0.448, duration: 3.39, delay: -0.94, drift: 0 },
  { left: 14.627, top: 19.697, size: 0.507, duration: 5.17, delay: -3.65, drift: 1.94 },
  { left: 15.672, top: 19.697, size: 0.657, duration: 4.84, delay: -0.73, drift: -0.299 },
  { left: 12.09, top: 14.545, size: 0.388, duration: 3.56, delay: -1.73, drift: 1.045 },
  { left: 14.03, top: 14.545, size: 0.299, duration: 3.64, delay: -1.52, drift: -0.746 },
  { left: 17.164, top: 6.97, size: 0.657, duration: 4.66, delay: -3.22, drift: -0.597 },
  { left: 17.91, top: 6.97, size: 0.567, duration: 5.48, delay: -0.3, drift: 0.896 },
];
