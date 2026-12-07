import {
  Component,
  afterNextRender,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { toViewState } from '@core';
import { LaunchStore } from '@data-access/launch';
import type { Fact, ServerFacts as ServerFactsData, SitePhase } from '@data-access/models';
import { ServerStatusStore, getServerFactsResource } from '@data-access/server';
import { SiteStore } from '@data-access/site';
import { Ambient, MotionService, ParallaxScene } from '@shared/motion';
import {
  AsyncView,
  EmptyTemplate,
  ErrorTemplate,
  LoadingTemplate,
  OfflineTemplate,
  ReadyTemplate,
} from '@shared/ui/async-view';
import { injectAnnouncement } from '@shared/ui/toast/announcer';
import { formatNumber } from '@shared/util';
import { ServerFacts, ServerFactsSkeleton } from '@widgets/server';
import { CommunityBand } from './components/community-band/community-band';
import { Hero } from './components/hero/hero';
import { HeroScene } from './components/hero-scene/hero-scene';
import { HomeFaq } from './components/home-faq/home-faq';
import { HomeNews } from './components/home-news/home-news';
import { HomeNextEvent } from './components/home-next-event/home-next-event';
import { HomeRanking } from './components/home-ranking/home-ranking';
import { SpecialFeatures } from './components/special-features/special-features';
import { HOME_BLOCKS } from './home-blocks';
import { claimEntrance } from './home-entrance.state';

/** The home page: the hero, the key facts, what is special, the blocks of the phase and the community. */
@Component({
  selector: 'mu-home-page',
  imports: [
    Ambient,
    AsyncView,
    CommunityBand,
    EmptyTemplate,
    ErrorTemplate,
    Hero,
    HeroScene,
    HomeFaq,
    HomeNews,
    HomeNextEvent,
    HomeRanking,
    LoadingTemplate,
    OfflineTemplate,
    ParallaxScene,
    ReadyTemplate,
    ServerFacts,
    ServerFactsSkeleton,
    SpecialFeatures,
  ],
  templateUrl: './home.page.html',
  styleUrl: './home.page.css',
})
export class HomePage {
  protected readonly site = inject(SiteStore);
  private readonly launch = inject(LaunchStore);
  private readonly server = inject(ServerStatusStore);

  protected readonly entering = claimEntrance();

  private readonly motion = inject(MotionService);
  /** The phase the blocks are drawn for: it follows the store, and lags it only to change. */
  private readonly drawnPhase = signal<SitePhase>(untracked(this.launch.phase));
  protected readonly visibleBlocks = computed(() => HOME_BLOCKS[this.drawnPhase()]);

  protected readonly factsResource = getServerFactsResource();
  protected readonly facts = toViewState(this.factsResource);

  /** Once the site is live, the players online join the facts while the server is up. */
  private readonly playersFact = computed<Fact | null>(() =>
    this.launch.phase() === 'live' && this.server.isOnline()
      ? {
          key: 'players-online',
          label: $localize`En línea`,
          value: formatNumber(this.server.playersOnline()),
        }
      : null,
  );

  constructor() {
    this.followPhase();
  }

  protected shownFacts({ facts }: ServerFactsData): readonly Fact[] {
    const players = this.playersFact();
    return players ? [...facts, players] : facts;
  }

  /** An opening that happens on screen changes the blocks in a view transition, and is told. */
  private followPhase(): void {
    const announce = injectAnnouncement();
    let drawn = false;
    afterNextRender(() => {
      drawn = true;
    });
    let answered: SitePhase | null = null;
    effect(() => {
      const phase = this.launch.phase();
      const opened = drawn && answered === 'pre-launch' && phase === 'live';
      // Until the launch has answered, the phase is only an assumption.
      if (this.launch.opensAt() !== null) answered = phase;
      untracked(() => {
        if (!opened) {
          this.drawnPhase.set(phase);
          return;
        }
        this.motion.transition(() => {
          this.drawnPhase.set(phase);
        });
        void announce($localize`El servidor ya está abierto`);
      });
    });
  }
}
