// What the frame of the site needs of this widget: it goes in the first download, so it
// cannot come through `index.ts`, which brings along the countdown and the date of the pages.
export { announcementParts, type TextPart } from './announcement-text';
export { isSameDay } from './opening-date';
