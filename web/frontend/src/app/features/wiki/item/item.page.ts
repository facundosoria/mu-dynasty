import { Component, inject } from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { WikiGate, WikiScreen } from '../components/wiki-screen/wiki-screen';
import { WikiSkeleton } from '../components/wiki-skeleton/wiki-skeleton';
import { ItemSimulatorStore } from './item-simulator.store';
import { ItemView } from './item-view';

@Component({
  selector: 'mu-wiki-item-page',
  imports: [ItemView, WikiGate, WikiScreen, WikiSkeleton],
  providers: [ItemSimulatorStore],
  template: `<mu-wiki-screen>
    @defer (on immediate; hydrate when wiki.ready()) {
      <mu-wiki-gate skeleton="detail" [content]="view" />
      <ng-template #view><mu-item-view /></ng-template>
    } @placeholder {
      <mu-wiki-skeleton shape="detail" />
    }
  </mu-wiki-screen>`,
})
export class ItemPage {
  protected readonly wiki = inject(WikiDataStore);
}
