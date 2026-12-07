import {
  type AnimationCallbackEvent,
  Component,
  computed,
  inject,
  linkedSignal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { PreferencesStore } from '@core';
import { LaunchStore } from '@data-access/launch';
import type { Announcement, Link as ApiLink } from '@data-access/models';
import { SiteStore } from '@data-access/site';
import { MotionService } from '@shared/motion';
import { Icon } from '@shared/ui/icon';
import { Link, PRELOAD_ON_CONTACT_ONLY, PreloadOnIntent } from '@shared/ui/link';
import { type TextPart, announcementParts, isSameDay } from '@widgets/launch/initial';
import { injectCurrentUrl } from '../navigation';
import { liftAway } from './lift-away';

interface Notice {
  readonly id: string;
  readonly parts: readonly TextPart[];
  readonly link: ApiLink | null;
  /** Whether the link stays inside the site. */
  readonly internal: boolean;
}

interface Drawn extends Notice {
  /** It has nothing left to say, and is only keeping its room. */
  readonly spent: boolean;
}

/**
 * The strip above the header. Closing it is remembered for that notice only. When it goes on
 * its own, as the server opens, it does not make the page under it jump.
 */
@Component({
  selector: 'mu-announcement-bar',
  providers: [PRELOAD_ON_CONTACT_ONLY],
  imports: [Icon, Link, PreloadOnIntent, RouterLink],
  templateUrl: './announcement-bar.html',
  styleUrl: './announcement-bar.css',
})
export class AnnouncementBar {
  private readonly site = inject(SiteStore);
  private readonly launch = inject(LaunchStore);
  private readonly preferences = inject(PreferencesStore);
  private readonly motion = inject(MotionService);
  private readonly url = injectCurrentUrl();

  /**
   * Whole days to the opening. The clock ticks every second; the bar is only drawn again
   * when this number, or another thing it says, changes.
   */
  private readonly daysLeft = computed(() => {
    const opensAt = this.launch.opensAt();
    const { days } = this.launch.remaining();
    if (days > 0 || opensAt === null) return days;
    // Less than a day left reads «es hoy» only if it is the same day on the server.
    return isSameDay(new Date(this.launch.now()).toISOString(), opensAt) ? 0 : 1;
  });

  protected readonly notice = computed<Notice | null>(() => {
    const announcement = this.site.announcement();
    if (!announcement || announcement.id === this.preferences.dismissedAnnouncementId()) {
      return null;
    }
    const parts = this.parts(announcement);
    if (!parts) return null;
    const { id, link } = announcement;
    return { id, parts, link, internal: link?.href.startsWith('/') ?? false };
  });

  /**
   * What is on screen. With reduced motion nothing can be carried away, so a notice that ends
   * by itself keeps its room, empty, until the player goes to another page.
   */
  protected readonly drawn = linkedSignal<
    { readonly notice: Notice | null; readonly url: string },
    Drawn | null
  >({
    source: () => ({ notice: this.notice(), url: this.url() }),
    computation: ({ notice, url }, previous) => {
      if (notice) return { ...notice, spent: false };
      const last = previous?.value;
      if (!last || previous.source.url !== url || !this.motion.reduced()) return null;
      // Closed by the player: the page answers to that at once.
      if (this.preferences.dismissedAnnouncementId() === last.id) return null;
      return { ...last, spent: true };
    },
  });

  protected close(id: string): void {
    this.preferences.dismissAnnouncement(id);
  }

  protected leave({ target, animationComplete }: AnimationCallbackEvent): void {
    const done = (): void => {
      animationComplete();
    };
    if (this.motion.reduced()) done();
    else liftAway(target as HTMLElement, done);
  }

  private parts(announcement: Announcement): readonly TextPart[] | null {
    if (announcement.kind !== 'launch') return announcementParts(announcement, '', 0, false);
    const opensAt = this.launch.opensAt();
    // The countdown to the opening says nothing before the date is known, nor after it.
    if (opensAt === null || this.launch.phase() === 'live') return null;
    return announcementParts(announcement, opensAt, this.daysLeft(), this.launch.confirmed());
  }
}
