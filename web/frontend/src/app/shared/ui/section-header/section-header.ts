import { Component, input } from '@angular/core';

export type SectionLevel = 2 | 3;

/** The heading of a section, with room for the link that leads further. */
@Component({
  selector: 'mu-section-header',
  templateUrl: './section-header.html',
  styleUrl: './section-header.css',
  // A static `title` attribute would also show up as a tooltip over the whole block.
  host: { '[attr.title]': 'null' },
})
export class SectionHeader {
  readonly title = input.required<string>();
  readonly level = input<SectionLevel>(2);
}
