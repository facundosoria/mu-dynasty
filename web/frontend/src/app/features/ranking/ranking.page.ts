import { Component, inject } from '@angular/core';
import { Tab, Tabs } from '@shared/ui';
import { CharactersTab } from './components/characters-tab/characters-tab';
import { GuildsTab } from './components/guilds-tab/guilds-tab';
import { PkTab } from './components/pk-tab/pk-tab';
import { RankingSkeleton } from './components/ranking-skeleton/ranking-skeleton';
import { RankingQuery } from './ranking-query';

/** `/ranking`: characters, guilds and PK. Only the tab on screen asks for its data. */
@Component({
  selector: 'mu-ranking-page',
  imports: [CharactersTab, GuildsTab, PkTab, RankingSkeleton, Tab, Tabs],
  providers: [RankingQuery],
  templateUrl: './ranking.page.html',
  styleUrl: './ranking.page.css',
  host: { class: 'mu-container mu-section mu-stack' },
})
export class RankingPage {
  protected readonly query = inject(RankingQuery);
}
