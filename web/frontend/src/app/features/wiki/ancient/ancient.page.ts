import { Component, inject } from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { WikiGate, WikiScreen } from '../components/wiki-screen/wiki-screen';
import { WikiSkeleton } from '../components/wiki-skeleton/wiki-skeleton';
import { AncientView } from './ancient-view';

@Component({
  selector: 'mu-wiki-ancient-page',
  imports: [AncientView, WikiGate, WikiScreen, WikiSkeleton],
  template: `<mu-wiki-screen>
    @defer (on immediate; hydrate when wiki.ready()) {
      <mu-wiki-gate skeleton="grid" [content]="view" />
      <ng-template #view><mu-ancient-view /></ng-template>
    } @placeholder {
      <mu-wiki-skeleton shape="grid" />
    }
  </mu-wiki-screen>`,
})
export class AncientPage {
  protected readonly wiki = inject(WikiDataStore);
}
