/** The optional layers of the art. With all of them off the hero is still complete. */
export interface HeroArt {
  /** Texture of the wings, their aura and the fire. */
  readonly wings: boolean;
  /** Lightning, glints and the flash of the sky. */
  readonly bolts: boolean;
  readonly fog: boolean;
}

export const HERO_ART: HeroArt = { wings: true, bolts: true, fog: true } as const;
