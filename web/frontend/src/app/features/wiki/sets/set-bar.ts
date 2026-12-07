import { Component, computed, input } from '@angular/core';
import { formatNumber } from '@shared/util';

/** A total of defense and its length against the largest one. The width is an SVG attribute. */
@Component({
  selector: 'mu-set-bar',
  template: `<p class="head">
      <span>{{ label() }}</span> <strong>{{ text() }}</strong>
    </p>
    <svg viewBox="0 0 100 4" preserveAspectRatio="none" aria-hidden="true">
      <rect class="track" width="100" height="4" />
      <rect class="fill" [attr.width]="share()" height="4" />
    </svg>`,
  styles: `
    @layer components {
      :host {
        display: block;
      }

      .head {
        display: flex;
        gap: var(--mu-space-4);
        justify-content: space-between;
      }

      svg {
        inline-size: 100%;
        block-size: var(--mu-space-3);
      }

      .track {
        fill: var(--mu-color-border-subtle);
      }

      .fill {
        fill: var(--mu-color-text-muted);
      }

      :host([data-tone='accent']) .fill {
        fill: var(--mu-color-border-active);
      }
    }
  `,
})
export class SetBar {
  readonly label = input.required<string>();
  readonly value = input.required<number>();
  readonly maximum = input.required<number>();

  protected readonly text = computed(() => formatNumber(this.value()));
  protected readonly share = computed(() => (this.value() / (this.maximum() || 1)) * 100);
}
