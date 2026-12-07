import { ErrorHandler, type Injector } from '@angular/core';

/**
 * Opens the search palette. This file is all of the search that goes in the first download:
 * the palette, MiniSearch and the index are asked for here.
 */
export function openSearch(injector: Injector, initialQuery?: string): void {
  void import('./search-dialog')
    .then(({ SearchDialog }) => {
      injector.get(SearchDialog).open(initialQuery);
    })
    // Without a connection the code itself may not arrive.
    .catch((error: unknown) => {
      injector.get(ErrorHandler).handleError(error);
    });
}
