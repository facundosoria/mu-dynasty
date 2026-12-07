import { ViewportScroller } from '@angular/common';
import {
  Component,
  DOCUMENT,
  type ElementRef,
  Injector,
  ViewEncapsulation,
  afterNextRender,
  computed,
  inject,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Title } from '@angular/platform-browser';
import { NavigationEnd, Router, RouterOutlet } from '@angular/router';
import { PreferencesStore } from '@core';
import { BackToTop } from '@shared/ui/back-to-top/back-to-top';
import { injectAnnouncement } from '@shared/ui/toast/announcer';
import { fetchOnFirstAct } from '@shared/ui/toast/player-acts';
import { ToastOutlet } from '@shared/ui/toast/toast-outlet';
import { ToastService } from '@shared/ui/toast/toast.service';
import { filter } from 'rxjs';
import { AnnouncementBar } from '../announcement-bar/announcement-bar';
import { BottomBar } from '../bottom-bar/bottom-bar';
import { Footer } from '../footer/footer';
import { Header } from '../header/header';
import { injectCurrentUrl, pathOf } from '../navigation';

const MAIN_ID = 'contenido';

/** The frame of every page: what surrounds `<main>`, and what happens on each navigation. */
@Component({
  selector: 'mu-shell',
  imports: [AnnouncementBar, BackToTop, BottomBar, Footer, Header, RouterOutlet, ToastOutlet],
  templateUrl: './shell.html',
  styleUrl: './shell.css',
  // Some rules are about the document itself, which scrolls under the header and the bar.
  encapsulation: ViewEncapsulation.None,
})
export class Shell {
  private readonly main = viewChild.required<ElementRef<HTMLElement>>('main');
  private readonly router = inject(Router);
  private readonly title = inject(Title);
  private readonly injector = inject(Injector);
  private readonly url = injectCurrentUrl();
  private readonly announce = injectAnnouncement();
  protected readonly toasts = inject(ToastService);
  protected readonly preferences = inject(PreferencesStore);

  /** With `<base href="/">` a bare fragment would lead to the home page. */
  protected readonly skipHref = computed(() => `${this.url()}#${MAIN_ID}`);

  /** The page on screen, or null before the first navigation ends. */
  private path = this.router.navigated ? pathOf(this.router.url) : null;

  constructor() {
    const document = inject(DOCUMENT);
    afterNextRender(() => {
      // Not with `prefetch` of its deferred block, which reports a cancelled fetch as an error.
      fetchOnFirstAct(document, () => import('@shared/ui/toast/toast-outlet'));
    });
    // A link to a part of a page must not leave it under the sticky header.
    inject(ViewportScroller).setOffset(() => [0, this.headerHeight()]);
    this.router.events
      .pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((event) => {
        const next = pathOf(event.urlAfterRedirects);
        // The first page keeps the focus where the browser puts it; filters, which only
        // change the query, keep it where the player is.
        if (this.path !== null && this.path !== next) this.presentPage();
        this.path = next;
      });
  }

  protected skip(event: Event): void {
    event.preventDefault();
    this.main().nativeElement.focus();
  }

  /** Moves the focus to the heading of the new page and says its title. */
  private presentPage(): void {
    // In the last phase: a menu that closes on this navigation has given the focus back.
    afterNextRender(
      {
        read: () => {
          const main = this.main().nativeElement;
          const heading = main.querySelector('h1');
          heading?.setAttribute('tabindex', '-1');
          (heading ?? main).focus({ preventScroll: true });
          // Asked for here: on the server it would leave its element in the page.
          void this.announce(this.title.getTitle());
        },
      },
      { injector: this.injector },
    );
  }

  private headerHeight(): number {
    return this.main().nativeElement.ownerDocument.querySelector('mu-header')?.clientHeight ?? 0;
  }
}
