export interface IconCircle {
  readonly cx: number;
  readonly cy: number;
  readonly r: number;
  /** Painted with the current colour instead of outlined only. */
  readonly filled?: boolean;
}

export interface IconShape {
  readonly paths: readonly string[];
  readonly circles?: readonly IconCircle[];
}

const EYE = 'M2.5 12S6 5.5 12 5.5 21.5 12 21.5 12 18 18.5 12 18.5 2.5 12 2.5 12z';

/**
 * Every icon of the site, drawn on a 24 × 24 grid with a 1.8 stroke. `download`, `discord`
 * and `whatsapp` are the strokes of the approved design; the others follow their style.
 */
export const ICONS = {
  download: { paths: ['M12 3v12M7 10l5 5 5-5M4 19h16'] },
  discord: {
    paths: [
      'M7 7c3-1.4 7-1.4 10 0 1.6 2.6 2.4 5.6 2.2 9-1.4 1.1-2.8 1.8-4.2 2.2l-1-1.8M7 7C5.4 9.6 4.6 12.6 4.8 16c1.4 1.1 2.8 1.8 4.2 2.2l1-1.8M8 15.5c2.6 1.2 5.4 1.2 8 0',
    ],
    circles: [
      { cx: 9.5, cy: 12, r: 0.9, filled: true },
      { cx: 14.5, cy: 12, r: 0.9, filled: true },
    ],
  },
  whatsapp: {
    paths: [
      'M4 20l1.3-4A8 8 0 1 1 8 18.7L4 20z',
      'M9 9.5c0 3 2.5 5.5 5.5 5.5l1.2-1.4-1.9-1-1 .8a4 4 0 0 1-2.2-2.2l.8-1-1-1.9L9 9.5z',
    ],
  },
  calendar: { paths: ['M4 6h16v14H4z', 'M4 10.5h16M8.5 3.5v5M15.5 3.5v5'] },
  close: { paths: ['M6 6l12 12M18 6L6 18'] },
  menu: { paths: ['M4 7h16M4 12h16M4 17h16'] },
  search: { paths: ['M15.5 15.5L20 20'], circles: [{ cx: 11, cy: 11, r: 6.5 }] },
  'chevron-down': { paths: ['M6 9l6 6 6-6'] },
  'chevron-right': { paths: ['M9 6l6 6-6 6'] },
  'arrow-up': { paths: ['M12 20V4M6 10l6-6 6 6'] },
  copy: { paths: ['M9 9h11v11H9z', 'M5 15H4V4h11v1'] },
  check: { paths: ['M5 12.5l4.5 4.5L19 7.5'] },
  external: { paths: ['M14 4h6v6M20 4l-9 9', 'M18 14v6H4V6h6'] },
  alert: { paths: ['M12 4l9 16H3z', 'M12 10v4M12 17h.01'] },
  info: { paths: ['M12 11v6M12 7.5h.01'], circles: [{ cx: 12, cy: 12, r: 9 }] },
  clock: { paths: ['M12 7v5l3.5 2'], circles: [{ cx: 12, cy: 12, r: 9 }] },
  scroll: {
    paths: [
      'M7 4h11a2 2 0 0 1 2 2v2h-4',
      'M16 6v12a2 2 0 0 1-4 0v-1H4v1a2 2 0 0 0 2 2h8',
      'M7 4a2 2 0 0 0-2 2v11M9 9h4M9 13h4',
    ],
  },
  shield: { paths: ['M12 3l8 3v6c0 5-3.5 8-8 9-4.5-1-8-4-8-9V6z'] },
  sword: { paths: ['M20 4v4L10 18l-4-4L16 4z', 'M5 13l6 6M7 17l-3 3'] },
  crown: { paths: ['M4 20h16', 'M4 16L3 7l5 4 4-6 4 6 5-4-1 9z'] },
  users: {
    paths: [
      'M3 20c0-3.5 2.5-6 6-6s6 2.5 6 6',
      'M16 5a3.5 3.5 0 0 1 0 6.5M18 14.5c2 .8 3 2.8 3 5.5',
    ],
    circles: [{ cx: 9, cy: 8, r: 3.5 }],
  },
  offline: {
    paths: [
      'M3 3l18 18',
      'M4 9.5a12 12 0 0 1 4-2.6M12.5 6a12 12 0 0 1 7.5 3.5',
      'M7.5 13a7 7 0 0 1 3-1.7M16.5 13a7 7 0 0 0-1-.8M12 18h.01',
    ],
  },
  refresh: { paths: ['M20 12a8 8 0 1 1-2.3-5.6', 'M20 4v5h-5'] },
  eye: { paths: [EYE], circles: [{ cx: 12, cy: 12, r: 3 }] },
  'eye-off': { paths: [EYE, 'M4 4l16 16'], circles: [{ cx: 12, cy: 12, r: 3 }] },
  filter: { paths: ['M4 5h16l-6 7v6l-4 2v-8z'] },
  share: {
    paths: ['M8.2 10.8l7.6-4.4M8.2 13.2l7.6 4.4'],
    circles: [
      { cx: 18, cy: 5, r: 2.5 },
      { cx: 6, cy: 12, r: 2.5 },
      { cx: 18, cy: 19, r: 2.5 },
    ],
  },
  heart: {
    paths: ['M12 20s-8-4.8-8-11a4.5 4.5 0 0 1 8-2.8A4.5 4.5 0 0 1 20 9c0 6.2-8 11-8 11z'],
  },
} satisfies Record<string, IconShape>;

export type IconName = keyof typeof ICONS;
