import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { SEARCH_LAUNCHER } from '@core';
import { Button } from '@shared/ui/button';
import { Icon } from '@shared/ui/icon';
import { Link, PRELOAD_ON_CONTACT_ONLY, PreloadOnIntent } from '@shared/ui/link';
import { Logo } from '@shared/ui/logo';
import { MobileDrawer } from '../mobile-drawer/mobile-drawer';
import { MAIN_NAVIGATION, injectCurrentUrl, pathOf } from '../navigation';

/** The sticky header: the logo, the menu and the account, or a drawer on narrow screens. */
@Component({
  selector: 'mu-header',
  providers: [PRELOAD_ON_CONTACT_ONLY],
  imports: [Button, Icon, Link, Logo, MobileDrawer, PreloadOnIntent, RouterLink, RouterLinkActive],
  templateUrl: './header.html',
  styleUrl: './header.css',
})
export class Header {
  private readonly search = inject(SEARCH_LAUNCHER);
  private readonly url = injectCurrentUrl();

  protected readonly items = MAIN_NAVIGATION;
  /** The home page names the site in its hero: there the header only carries the emblem. */
  protected readonly isHome = computed(() => pathOf(this.url()) === '/');
  protected readonly menuOpen = signal(false);

  protected openMenu(toggle: HTMLButtonElement): void {
    // The drawer gives the focus back to whoever had it, and Safari does not focus a
    // button that is clicked.
    toggle.focus();
    this.menuOpen.set(true);
  }

  protected openSearch(button: HTMLButtonElement): void {
    // As with the menu: the palette gives the focus back to whoever had it.
    button.focus();
    this.search.open();
  }
}
