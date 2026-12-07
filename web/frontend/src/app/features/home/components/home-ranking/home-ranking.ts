import { Component, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { keepServerValue, toViewState } from '@core';
import type {
  CharacterRankingPage,
  GuildRankingPage,
  ListCharacterRankingParams,
  ListGuildRankingParams,
} from '@data-access/models';
import { listCharacterRankingResource, listGuildRankingResource } from '@data-access/ranking';
import { AsyncView, EmptyTemplate, LoadingTemplate, ReadyTemplate } from '@shared/ui/async-view';
import { Link, PreloadOnIntent } from '@shared/ui/link';
import { Panel } from '@shared/ui/panel';
import { SectionHeader } from '@shared/ui/section-header';
import { RankingList, RankingListSkeleton } from '@widgets/ranking';

export const HOME_CHARACTERS_COUNT = 5;
export const HOME_GUILDS_COUNT = 3;

/** The top of the ranking, once the server is live. Each column asks and fails on its own. */
@Component({
  selector: 'mu-home-ranking',
  imports: [
    AsyncView,
    EmptyTemplate,
    Link,
    LoadingTemplate,
    Panel,
    PreloadOnIntent,
    RankingList,
    RankingListSkeleton,
    ReadyTemplate,
    RouterLink,
    SectionHeader,
  ],
  templateUrl: './home-ranking.html',
  styleUrls: ['../home-block.css', './home-ranking.css'],
})
export class HomeRanking {
  protected readonly charactersCount = HOME_CHARACTERS_COUNT;
  protected readonly guildsCount = HOME_GUILDS_COUNT;

  private readonly characterParams = signal<ListCharacterRankingParams>({
    page: 1,
    size: HOME_CHARACTERS_COUNT,
  });
  private readonly guildParams = signal<ListGuildRankingParams>({
    page: 1,
    size: HOME_GUILDS_COUNT,
  });

  protected readonly characters = keepServerValue<CharacterRankingPage>(
    'mu-home-characters',
    (defaultValue) =>
      listCharacterRankingResource(
        this.characterParams,
        defaultValue ? { defaultValue } : undefined,
      ),
  );
  protected readonly guilds = keepServerValue<GuildRankingPage>('mu-home-guilds', (defaultValue) =>
    listGuildRankingResource(this.guildParams, defaultValue ? { defaultValue } : undefined),
  );
  protected readonly characterState = toViewState(this.characters, {
    isEmpty: (page) => page.items.length === 0,
  });
  protected readonly guildState = toViewState(this.guilds, {
    isEmpty: (page) => page.items.length === 0,
  });

  protected readonly errorTitle = $localize`No pudimos cargar el ranking`;
}
