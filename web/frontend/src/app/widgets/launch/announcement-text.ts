import type { Announcement } from '@data-access/models';
import { dayAndTime } from './opening-date';

export interface TextPart {
  readonly text: string;
  /** The approved design draws the date and the days left in a heavier weight. */
  readonly strong: boolean;
}

const plain = (text: string): TextPart => ({ text, strong: false });
const strong = (text: string): TextPart => ({ text, strong: true });

function countParts(daysLeft: number): readonly TextPart[] {
  if (daysLeft <= 0) return [strong($localize`es hoy`)];
  if (daysLeft === 1) return [plain($localize`falta `), strong($localize`1 día`)];
  return [plain($localize`faltan `), strong($localize`${daysLeft}:count: días`)];
}

/** The text of a notice, in pieces, so the screen can weigh some of them. */
export function announcementParts(
  announcement: Announcement,
  opensAt: string,
  daysLeft: number,
  confirmed: boolean,
): readonly TextPart[] {
  if (announcement.kind !== 'launch') return [plain(announcement.text ?? '')];
  const lead = plain($localize`Gran apertura: `);
  if (!confirmed) return [lead, plain($localize`fecha a confirmar`)];
  const when = strong($localize`${dayAndTime(opensAt)}:date: (ARG)`);
  return [lead, when, plain(' · '), ...countParts(daysLeft)];
}

/** The text of a notice: a `launch` one is built from the date, the others bring their own. */
export function announcementText(
  announcement: Announcement,
  opensAt: string,
  daysLeft: number,
  confirmed: boolean,
): string {
  return announcementParts(announcement, opensAt, daysLeft, confirmed)
    .map((part) => part.text)
    .join('');
}
