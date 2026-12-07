import { Component, inject } from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { WikiGate, WikiScreen } from '../components/wiki-screen/wiki-screen';
import { WikiSkeleton } from '../components/wiki-skeleton/wiki-skeleton';
import { CatalogView } from './catalog-view';
import { CatalogStore } from './catalog.store';

@Component({
  selector: 'mu-wiki-catalog-page',
  imports: [CatalogView, WikiGate, WikiScreen, WikiSkeleton],
  providers: [CatalogStore],
  template: `<mu-wiki-screen>
    @defer (on immediate; hydrate when wiki.ready()) {
      <mu-wiki-gate skeleton="grid" [content]="view" />
      <ng-template #view><mu-catalog-view /></ng-template>
    } @placeholder {
      <mu-wiki-skeleton shape="grid" />
    }
  </mu-wiki-screen>`,
})
export class CatalogPage {
  protected readonly wiki = inject(WikiDataStore);
}
