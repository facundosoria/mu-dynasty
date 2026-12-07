import { Injectable, Injector, afterNextRender, inject } from '@angular/core';
import { MuDialog } from '@shared/ui';
import { SearchPalette, type SearchPaletteData } from './search-palette';

/** Keeps a single palette open. */
@Injectable({ providedIn: 'root' })
export class SearchDialog {
  private readonly dialogs = inject(MuDialog);
  private readonly injector = inject(Injector);
  private opened = false;

  open(initialQuery = ''): void {
    if (this.opened) return;
    this.opened = true;
    // In the last phase: a menu that asked for the search has closed and given the focus
    // back, so that is where the palette will return it.
    afterNextRender(
      {
        read: () => {
          const data: SearchPaletteData = { initialQuery };
          const ref = this.dialogs.open(SearchPalette, {
            label: $localize`Buscar en el sitio`,
            data,
          });
          ref.closed.subscribe(() => {
            this.opened = false;
          });
        },
      },
      { injector: this.injector },
    );
  }
}
