import { Component, input } from '@angular/core';
import type { CharacterRankEntry } from '@data-access/models';
import { Card } from '@shared/ui';
import { ClassIcon, GuildTag, levelText } from '@widgets/ranking';

/** The first three places as cards, the first one larger and, where there is room, in the middle. */
@Component({
  selector: 'mu-ranking-podium',
  imports: [Card, ClassIcon, GuildTag],
  templateUrl: './ranking-podium.html',
  styleUrl: './ranking-podium.css',
})
export class RankingPodium {
  readonly entries = input.required<readonly CharacterRankEntry[]>();
  /** The name of the place to point at. */
  readonly highlight = input<string | null>(null);

  protected readonly levelText = levelText;

  protected eyebrow(rank: number): string {
    return $localize`Puesto ${rank}:rank:`;
  }
}
