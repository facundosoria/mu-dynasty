import {
  Component,
  booleanAttribute,
  computed,
  effect,
  inject,
  input,
  signal,
  untracked,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { APP_ENV, FileDownloadService } from '@core';
import { LaunchStore } from '@data-access/launch';
import type { SitePhase } from '@data-access/models';
import { ServerStatusStore } from '@data-access/server';
import { SiteStore } from '@data-access/site';
import { Button } from '@shared/ui/button';
import { Icon } from '@shared/ui/icon';
import { PreloadOnIntent } from '@shared/ui/link';
import { Logo } from '@shared/ui/logo';
import { Skeleton } from '@shared/ui/skeleton';
import { buildIcs } from '@shared/util';
import { CommunityLinks } from '@widgets/community';
import { LaunchCountdown, LaunchDate } from '@widgets/launch';
import { ServerStatusPill } from '@widgets/server';
import { PreloadOnContact } from './preload-on-contact';

export const CALENDAR_FILE = 'mu-dynasty-apertura.ics';
const OPENING_MINUTES = 60;

/** The calendar file of the opening. */
export function openingEvent(startsAt: string, url: string): string {
  return buildIcs({
    uid: 'gran-apertura@mu-dynasty',
    title: $localize`Gran apertura de MU Dynasty · Reforge`,
    description: $localize`Se abre el servidor de MU Online Season 6 Ep. 3.`,
    startsAt,
    durationMinutes: OPENING_MINUTES,
    url,
  });
}

/** What the hero says and offers, before the opening and once the server is live. */
@Component({
  selector: 'mu-hero',
  imports: [
    Button,
    CommunityLinks,
    Icon,
    LaunchCountdown,
    LaunchDate,
    Logo,
    PreloadOnContact,
    PreloadOnIntent,
    RouterLink,
    ServerStatusPill,
    Skeleton,
  ],
  templateUrl: './hero.html',
  styleUrl: './hero.css',
  host: { class: 'mu-container' },
})
export class Hero {
  /** Whether the content makes its entrance. */
  readonly entering = input(false, { transform: booleanAttribute });

  protected readonly launch = inject(LaunchStore);
  protected readonly site = inject(SiteStore);
  protected readonly server = inject(ServerStatusStore);
  private readonly env = inject(APP_ENV);
  private readonly files = inject(FileDownloadService);

  protected readonly opening = computed(() => {
    const opensAt = this.launch.opensAt();
    const timeZone = this.launch.timeZone();
    return opensAt === null || timeZone === null ? null : { opensAt, timeZone };
  });

  /** The phase changed while the page was on screen. */
  protected readonly switched = signal(false);

  constructor() {
    let shown: SitePhase | null = null;
    effect(() => {
      const phase = this.launch.phase();
      if (shown !== null && shown !== phase) {
        this.switched.set(true);
        // The state of the game server is polled: it is asked for as the site opens.
        untracked(() => {
          this.server.reload();
        });
      }
      // Until the answer arrives the phase is only an assumption.
      if (this.launch.opensAt() !== null) shown = phase;
    });
  }

  protected addToCalendar(opensAt: string): void {
    this.files.download(
      CALENDAR_FILE,
      'text/calendar;charset=utf-8',
      openingEvent(opensAt, this.env.siteOrigin),
    );
  }
}
