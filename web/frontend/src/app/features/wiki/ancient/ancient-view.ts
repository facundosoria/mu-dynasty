import { Component, computed, inject } from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { Breadcrumbs, Card, type Breadcrumb } from '@shared/ui';
import { formatNumber } from '@shared/util';
import { ItemLink } from '@widgets/wiki';
import { ancientSlug, resolveAncientPieces } from '../domain';
import { WIKI_PATH } from '../shared/wiki-paths';

/** The first options of an ancient set, which the old wiki pointed out. */
const KEY_OPTIONS = 3;
/** An option is on from two pieces equipped, and each next one with one more. */
const FIRST_PIECES = 2;

@Component({
  selector: 'mu-ancient-view',
  imports: [Breadcrumbs, Card, ItemLink],
  host: { class: 'mu-stack' },
  templateUrl: './ancient-view.html',
  styleUrl: './ancient-view.css',
})
export class AncientView {
  private readonly wiki = inject(WikiDataStore);

  protected readonly crumbs: readonly Breadcrumb[] = [
    { label: $localize`Wiki`, href: WIKI_PATH },
    { label: $localize`Ancient`, href: null },
  ];

  protected readonly count = computed(() =>
    formatNumber(this.wiki.data()?.ancientSets.length ?? 0),
  );

  protected readonly sets = computed(() => {
    const items = this.wiki.itemsById();
    return (this.wiki.data()?.ancientSets ?? []).map((set) => ({
      name: set.name,
      slug: ancientSlug(set),
      pieces: resolveAncientPieces(set, items),
      options: set.options.map((text, index) => ({
        text,
        pieces: index + FIRST_PIECES,
        key: index < KEY_OPTIONS,
      })),
    }));
  });
}
