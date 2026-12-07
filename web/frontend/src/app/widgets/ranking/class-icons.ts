import type { ClassFamily } from '@data-access/models';

/**
 * One drawing per family, on the 24 × 24 grid and with the 1.8 stroke of `mu-icon`. They are
 * our own: no sprite of the game is copied.
 */
export const CLASS_ICONS: Readonly<Record<ClassFamily, readonly string[]>> = {
  // Staff with an orb.
  dw: ['M5 21l9.5-11', 'M13.5 6.5a3.5 3.5 0 1 0 7 0 3.5 3.5 0 1 0-7 0z'],
  // Sword.
  dk: ['M20 4v4L10 18l-4-4L16 4z', 'M4 13l7 7M7.5 16.5L4 20'],
  // Bow with an arrow.
  elf: ['M6 3c9 1 14 6 15 15', 'M6 3l15 15', 'M3 21L14 10M9 10h5v5M3 17v4h4'],
  // Sword with a rune.
  mg: ['M20 4v4l-9 9-3-3 9-10z', 'M5 14l5 5M7 17l-3 3', 'M6.5 3L9 6.5 6.5 10 4 6.5z'],
  // Scepter with a crown.
  dl: ['M12 11v10M9 21h6', 'M6.5 4L9 7l3-4 3 4 2.5-3-1.5 7H8z'],
  // Open book.
  sum: [
    'M12 6.5C10 5 7 4.5 4 5v13c3-.5 6 0 8 1.5 2-1.5 5-2 8-1.5V5c-3-.5-6 0-8 1.5z',
    'M12 6.5v13',
  ],
  // Gauntlet.
  rf: [
    'M7 21v-4l-2.5-3V8.5a1.5 1.5 0 0 1 3 0V6a1.5 1.5 0 0 1 3 0V5a1.5 1.5 0 0 1 3 0v1a1.5 1.5 0 0 1 3 0v8L15 17v4z',
    'M7.5 8.5V12M10.5 6v6M13.5 6v6M7 18h8',
  ],
};
