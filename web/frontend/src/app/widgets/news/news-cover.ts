import { Component, booleanAttribute, input } from '@angular/core';
import type { Image } from '@data-access/models';
import { Ornament } from '@shared/ui';

/**
 * The cover of a note, in its 16:9 frame. Without a cover the frame keeps its size and shows
 * an ornament, so cards with and without one line up.
 *
 * `mu-picture` does not fit here: it builds the addresses of the art of the site, in several
 * widths and formats, and a cover arrives from the API as one file.
 */
@Component({
  selector: 'mu-news-cover',
  imports: [Ornament],
  templateUrl: './news-cover.html',
  styleUrl: './news-cover.css',
})
export class NewsCover {
  readonly cover = input.required<Image | null>();
  /** For the image that makes the largest paint: fetched first and never lazily. */
  readonly priority = input(false, { transform: booleanAttribute });
}
