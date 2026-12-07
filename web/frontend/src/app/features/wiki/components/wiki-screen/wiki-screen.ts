import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  ElementRef,
  Injectable,
  type TemplateRef,
  afterNextRender,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { WikiDataStore } from '@data-access/wiki';
import { AsyncView, ErrorState, LoadingTemplate, ReadyTemplate } from '@shared/ui';
import { WikiSkeleton, type WikiShape } from '../wiki-skeleton/wiki-skeleton';

const ERROR_TITLE = $localize`No pudimos cargar la wiki`;

/** Whether the content of a screen is running, and so shows a failed load by itself. */
@Injectable()
class WikiContentState {
  readonly running = signal(false);
}

/**
 * The frame of a screen of the wiki, around its deferred content. A prerendered page stays
 * on screen as plain HTML until the data arrives: if it never does, the notice is here.
 */
@Component({
  selector: 'mu-wiki-screen',
  imports: [ErrorState],
  providers: [WikiContentState],
  host: { class: 'mu-container mu-stack' },
  template: `@if (failure(); as status) {
      <mu-error-state [title]="title" [offline]="status === 'offline'" (retry)="retry()" />
    }
    <ng-content />`,
  styleUrl: './wiki-screen.css',
})
export class WikiScreen {
  private readonly wiki = inject(WikiDataStore);
  private readonly content = inject(WikiContentState);
  protected readonly title = ERROR_TITLE;

  protected readonly failure = computed(() => {
    const { status } = this.wiki.viewState();
    const failed = status === 'error' || status === 'offline';
    return failed && !this.content.running() ? status : null;
  });

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    let plain: readonly Element[] = [];
    // A failure shows before the application is stable, which is when the events seen until
    // then, the error of an image among them, are replayed.
    effect(() => {
      if (this.failure()) {
        plain = [...plain, ...leavePlain(host)];
      } else if (this.content.running()) {
        // Hydrated after all: the mark of what is not goes too.
        for (const element of plain) element.removeAttribute('ngb');
        plain = [];
      }
    });
  }

  protected retry(): void {
    void this.wiki.ensureLoaded();
  }
}

/**
 * Takes the replay of events away from what is not hydrated, and returns those elements. Any
 * event on one would hydrate its block even with no data, and the card would be replaced by
 * the error of its content; without it the HTML stays, and its links are followed by the
 * browser. The listeners are attached as usual when the data arrives and the block hydrates.
 */
function leavePlain(screen: HTMLElement): Element[] {
  const elements = [...screen.querySelectorAll('[ngb][jsaction]')];
  for (const element of elements) element.removeAttribute('jsaction');
  return elements;
}

/** The content of a screen: its template once the data is there, and the other states. */
@Component({
  selector: 'mu-wiki-gate',
  imports: [AsyncView, LoadingTemplate, NgTemplateOutlet, ReadyTemplate, WikiSkeleton],
  template: `<mu-async-view [state]="wiki.viewState()" [errorTitle]="title" (retry)="retry()">
    <ng-template muReady>
      <ng-container [ngTemplateOutlet]="content()" />
    </ng-template>
    <ng-template muLoading><mu-wiki-skeleton [shape]="skeleton()" /></ng-template>
  </mu-async-view>`,
})
export class WikiGate {
  readonly skeleton = input<WikiShape>('grid');
  /**
   * An input, not a content query: a query inside a deferred block is written while the
   * block is inserted, which Angular forbids once the chunk is already loaded.
   */
  readonly content = input.required<TemplateRef<unknown>>();
  protected readonly wiki = inject(WikiDataStore);
  protected readonly title = ERROR_TITLE;

  constructor() {
    const screen = inject(WikiContentState, { optional: true });
    // Not here: the gate is created while the screen is rendering, which forbids writes.
    afterNextRender(() => {
      screen?.running.set(true);
    });
  }

  protected retry(): void {
    void this.wiki.ensureLoaded();
  }
}
