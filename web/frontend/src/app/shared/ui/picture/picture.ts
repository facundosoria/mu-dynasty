import { Component, booleanAttribute, computed, input, numberAttribute } from '@angular/core';

const WIDTHS = [640, 1280, 1920, 2560] as const;
/** The width of `src`, for the browsers that ignore `srcset`. */
const FALLBACK_WIDTH = 1280;

/** An image of the site in AVIF and WebP, in every width it is published in. */
@Component({
  selector: 'mu-picture',
  templateUrl: './picture.html',
  styleUrl: './picture.css',
})
export class Picture {
  /** Base name of the files under `/img/`. */
  readonly name = input.required<string>();
  readonly alt = input.required<string>();
  readonly sizes = input.required<string>();
  /** For the image that makes the largest paint: fetched first and never lazily. */
  readonly priority = input(false, { transform: booleanAttribute });
  readonly width = input.required({ transform: numberAttribute });
  readonly height = input.required({ transform: numberAttribute });

  protected readonly avif = computed(() => this.srcset('avif'));
  protected readonly webp = computed(() => this.srcset('webp'));
  protected readonly fallback = computed(
    () => `/img/${this.name()}-${String(FALLBACK_WIDTH)}.webp`,
  );

  private srcset(format: 'avif' | 'webp'): string {
    return WIDTHS.map(
      (width) => `/img/${this.name()}-${String(width)}.${format} ${String(width)}w`,
    ).join(', ');
  }
}
