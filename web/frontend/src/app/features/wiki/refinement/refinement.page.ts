import { Component, inject } from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { WikiGate, WikiScreen } from '../components/wiki-screen/wiki-screen';
import { WikiSkeleton } from '../components/wiki-skeleton/wiki-skeleton';
import { RefinementView } from './refinement-view';

@Component({
  selector: 'mu-wiki-refinement-page',
  imports: [RefinementView, WikiGate, WikiScreen, WikiSkeleton],
  template: `<mu-wiki-screen>
    @defer (on immediate; hydrate when wiki.ready()) {
      <mu-wiki-gate skeleton="table" [content]="view" />
      <ng-template #view><mu-refinement-view /></ng-template>
    } @placeholder {
      <mu-wiki-skeleton shape="table" />
    }
  </mu-wiki-screen>`,
})
export class RefinementPage {
  protected readonly wiki = inject(WikiDataStore);
}
