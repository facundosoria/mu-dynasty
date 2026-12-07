import { Component, booleanAttribute, input } from '@angular/core';
import { Skeleton } from '@shared/ui';

/** The shape of a ranking that is on its way: the podium, if it has one, and ten rows. */
@Component({
  selector: 'mu-ranking-skeleton',
  imports: [Skeleton],
  template: `<span class="mu-sr-only" role="status" i18n>Cargando el ranking</span>
    @if (podium()) {
      <div class="podium">
        @for (place of places; track place) {
          <mu-skeleton shape="block" />
        }
      </div>
    }
    <div class="rows">
      @for (row of rows; track row) {
        <div class="row"><mu-skeleton /></div>
      }
    </div>`,
  styleUrl: './ranking-skeleton.css',
})
export class RankingSkeleton {
  readonly podium = input(false, { transform: booleanAttribute });

  protected readonly places = [1, 2, 3];
  protected readonly rows = Array.from({ length: 10 }, (_, row) => row);
}
