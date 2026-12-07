import type { Routes } from '@angular/router';
import { AncientPage } from './ancient/ancient.page';
import { CatalogPage } from './catalog/catalog.page';
import { itemIdFromSlug } from './domain';
import { ItemPage } from './item/item.page';
import { RefinementPage } from './refinement/refinement.page';
import { chosenSet } from './sets/set-comparator.store';
import { SetsPage } from './sets/sets.page';
import { loadWikiData, titleFromData } from './shared/wiki-resolvers';
import { WikiShortcuts } from './shared/wiki-shortcuts';
import { WikiLayout } from './wiki.layout';

const itemTitle = titleFromData(
  (slug, wiki) => wiki.itemsById().get(itemIdFromSlug(slug) ?? '')?.name ?? null,
);

const setTitle = titleFromData((slug, wiki) => {
  const set = chosenSet(wiki.data()?.sets ?? [], slug);
  return set ? $localize`Set ${set.name}` : null;
});

export default [
  {
    path: '',
    component: WikiLayout,
    providers: [WikiShortcuts],
    resolve: { wikiData: loadWikiData },
    children: [
      {
        path: '',
        component: CatalogPage,
        title: $localize`Wiki de items`,
        data: {
          description: $localize`Todos los items del servidor, con sus stats de +0 a +15.`,
        },
      },
      {
        path: 'items/:slug',
        component: ItemPage,
        title: itemTitle,
        // A change of the query resets the title, so it is asked for again.
        runGuardsAndResolvers: 'paramsOrQueryParamsChange',
      },
      {
        path: 'sets',
        component: SetsPage,
        children: [
          {
            path: '',
            children: [],
            title: $localize`Comparador de sets`,
            data: {
              description: $localize`Compará la defensa de las piezas sueltas con el set completo.`,
            },
          },
          {
            path: ':slug',
            children: [],
            title: setTitle,
            runGuardsAndResolvers: 'paramsOrQueryParamsChange',
          },
        ],
      },
      {
        path: 'ancient',
        component: AncientPage,
        title: $localize`Ancient sets`,
        data: { description: $localize`Los sets ancient, sus piezas y sus opciones.` },
      },
      {
        path: 'refinamiento',
        component: RefinementPage,
        title: $localize`Curva de refinamiento`,
        data: { description: $localize`El rise de cada tier de +0 a +15 y el factor excellent.` },
      },
    ],
  },
] satisfies Routes;
