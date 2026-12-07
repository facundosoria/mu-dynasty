import { Component, inject } from '@angular/core';
import { Button, Chip } from '@shared/ui';
import { CLASS_KEYS, type CatalogFlag } from '../domain';
import { CLASS_NAMES } from '../shared/texts';
import { CATALOG_FLAGS, CatalogStore } from './catalog.store';

export const FLAG_NAMES: Readonly<Record<CatalogFlag, string>> = {
  level380: $localize`Nivel 380`,
  master: $localize`Solo master`,
  sockets: $localize`Con sockets`,
  noDrop: $localize`Sin drop`,
};

/** The chips that narrow the catalog. */
@Component({
  selector: 'mu-catalog-filters',
  imports: [Button, Chip],
  templateUrl: './catalog-filters.html',
  styleUrl: './catalog-filters.css',
})
export class CatalogFiltersPanel {
  protected readonly store = inject(CatalogStore);
  protected readonly classKeys = CLASS_KEYS;
  protected readonly classNames = CLASS_NAMES;
  protected readonly flags = CATALOG_FLAGS;
  protected readonly flagNames = FLAG_NAMES;
}
