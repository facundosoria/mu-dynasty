import { Component, inject } from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { WikiGate, WikiScreen } from '../components/wiki-screen/wiki-screen';
import { WikiSkeleton } from '../components/wiki-skeleton/wiki-skeleton';
import { SetComparatorStore } from './set-comparator.store';
import { SetView } from './set-view';

/** The comparator, with or without a set in the address: it stays while the set changes. */
@Component({
  selector: 'mu-wiki-sets-page',
  imports: [SetView, WikiGate, WikiScreen, WikiSkeleton],
  providers: [SetComparatorStore],
  template: `<mu-wiki-screen>
    @defer (on immediate; hydrate when wiki.ready()) {
      <mu-wiki-gate skeleton="detail" [content]="view" />
      <ng-template #view><mu-set-view /></ng-template>
    } @placeholder {
      <mu-wiki-skeleton shape="detail" />
    }
  </mu-wiki-screen>`,
})
export class SetsPage {
  protected readonly wiki = inject(WikiDataStore);
}
