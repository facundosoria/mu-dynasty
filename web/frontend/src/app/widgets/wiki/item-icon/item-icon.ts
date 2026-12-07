import {
  Component,
  type ElementRef,
  afterNextRender,
  computed,
  input,
  linkedSignal,
  viewChild,
} from '@angular/core';

export type IconSize = 'sm' | 'md' | 'lg';

/** The inventory cells an item takes. */
export interface IconCells {
  readonly width: number;
  readonly height: number;
}

/** The size in pixels of the PNG of an item (docs/wiki/item-icons.md). */
export function iconCanvas({ width, height }: IconCells): IconCells {
  return { width: 80 + 40 * width, height: 84 + 42 * height };
}

/**
 * The icon of an item. The `width` and `height` of the image reserve the proportion of its
 * canvas before it loads; if it fails, a neutral mark takes its place.
 */
@Component({
  selector: 'mu-item-icon',
  templateUrl: './item-icon.html',
  styleUrl: './item-icon.css',
  host: {
    '[attr.data-size]': 'size()',
    '[class.is-broken]': 'broken()',
    '[attr.role]': "broken() && alt() ? 'img' : null",
    '[attr.aria-label]': 'broken() && alt() ? alt() : null',
  },
})
export class ItemIcon {
  readonly src = input.required<string>();
  readonly alt = input.required<string>();
  readonly cells = input.required<IconCells>();
  readonly size = input<IconSize>('md');

  protected readonly canvas = computed(() => iconCanvas(this.cells()));
  /** Another source gets another chance. */
  protected readonly broken = linkedSignal({ source: this.src, computation: () => false });
  private readonly image = viewChild<ElementRef<HTMLImageElement>>('image');

  constructor() {
    // An image of the server HTML may have failed before anybody listened to it.
    afterNextRender(() => {
      const image = this.image()?.nativeElement;
      if (image?.complete && image.naturalWidth === 0 && image.getAttribute('loading') !== 'lazy') {
        this.broken.set(true);
      }
    });
  }
}
