import { Component, inject, model } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationStart, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { SEARCH_LAUNCHER } from '@core';
import { SiteStore } from '@data-access/site';
import { Button } from '@shared/ui/button';
import { Drawer } from '@shared/ui/drawer/drawer';
import { Icon } from '@shared/ui/icon';
import { Link, PRELOAD_ON_CONTACT_ONLY, PreloadOnIntent } from '@shared/ui/link';
import { CommunityLinks } from '@widgets/community';
import { filter } from 'rxjs';
import { MAIN_NAVIGATION } from '../navigation';

/** The menu of narrow screens. It closes as soon as the player goes somewhere. */
@Component({
  selector: 'mu-mobile-drawer',
  providers: [PRELOAD_ON_CONTACT_ONLY],
  imports: [
    Button,
    CommunityLinks,
    Drawer,
    Icon,
    Link,
    PreloadOnIntent,
    RouterLink,
    RouterLinkActive,
  ],
  templateUrl: './mobile-drawer.html',
  styleUrl: './mobile-drawer.css',
})
export class MobileDrawer {
  readonly open = model(false);

  private readonly search = inject(SEARCH_LAUNCHER);
  protected readonly site = inject(SiteStore);
  protected readonly items = MAIN_NAVIGATION;

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationStart),
        takeUntilDestroyed(),
      )
      .subscribe(() => {
        this.close();
      });
  }

  /** Also for a link to the current page, which starts no navigation. */
  protected close(): void {
    this.open.set(false);
  }

  protected openSearch(): void {
    this.close();
    this.search.open();
  }
}
