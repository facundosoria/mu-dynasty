import { Component, computed, input, numberAttribute } from '@angular/core';
import { Skeleton } from '@shared/ui/skeleton';
import { StatStrip } from '@shared/ui/stat-strip';

/** The shape of the strip of facts while they are on their way. */
@Component({
  selector: 'mu-server-facts-skeleton',
  imports: [Skeleton, StatStrip],
  template: `<mu-stat-strip label="Datos clave del servidor" i18n-label>
    @for (item of items(); track item) {
      <div class="fact">
        <mu-skeleton class="label" />
        <mu-skeleton class="value" />
      </div>
    }
  </mu-stat-strip>`,
  styleUrl: './server-facts-skeleton.css',
})
export class ServerFactsSkeleton {
  readonly count = input(5, { transform: numberAttribute });

  protected readonly items = computed(() => Array.from({ length: this.count() }, (_, i) => i));
}
