const GUILD_LOGO_PATTERN = /^[0-9a-f]{64}$/;

/** The 64 palette indices of a crest, row by row; null when the text is not a crest. */
export function parseGuildLogo(logo: string): readonly number[] | null {
  if (!GUILD_LOGO_PATTERN.test(logo)) return null;
  return Array.from(logo, (digit) => Number.parseInt(digit, 16));
}
