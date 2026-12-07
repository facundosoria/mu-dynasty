import { _IdGenerator } from '@angular/cdk/a11y';
import {
  Component,
  type ElementRef,
  ViewEncapsulation,
  afterRenderEffect,
  computed,
  inject,
  viewChild,
} from '@angular/core';
import { Router } from '@angular/router';
import {
  AsyncView,
  Button,
  DIALOG_DATA,
  DialogRef,
  Icon,
  Input,
  LoadingTemplate,
  ReadyTemplate,
  Skeleton,
  type IconName,
} from '@shared/ui';
import { ItemIcon } from '@widgets/wiki';
import { highlight, queryTerms } from './highlight';
import type { SearchType } from './search-documents';
import type { SearchHit } from './search-index.service';
import { SearchStore } from './search.store';

const TYPE_ICONS: Readonly<Record<SearchType, IconName>> = {
  item: 'sword',
  set: 'shield',
  ancient: 'crown',
  news: 'scroll',
  page: 'info',
};

/** What the palette is opened with. */
export interface SearchPaletteData {
  readonly initialQuery: string;
}

/**
 * The search of the site: a combobox whose list never takes the focus (ARIA Authoring
 * Practices, combobox with listbox popup).
 */
@Component({
  selector: 'mu-search-palette',
  imports: [AsyncView, Button, Icon, Input, ItemIcon, LoadingTemplate, ReadyTemplate, Skeleton],
  providers: [SearchStore],
  templateUrl: './search-palette.html',
  styleUrl: './search-palette.css',
  // The style sheet also places the panel of the dialog, which is outside this component.
  encapsulation: ViewEncapsulation.None,
})
export class SearchPalette {
  protected readonly store = inject(SearchStore);
  private readonly ref = inject<DialogRef>(DialogRef);
  private readonly router = inject(Router);
  protected readonly listId = inject(_IdGenerator).getId('mu-search-');
  private readonly list = viewChild.required<ElementRef<HTMLElement>>('list');

  protected readonly expanded = computed(() => this.store.options().length > 0);
  protected readonly activeId = computed(() =>
    this.expanded() ? this.optionId(this.store.activeIndex()) : null,
  );

  /** The groups with each title cut where it matches. */
  protected readonly groups = computed(() => {
    const typed = queryTerms(this.store.searched());
    return this.store.groups().map((group) => ({
      ...group,
      options: group.options.map(({ hit, position }) => ({
        hit,
        position,
        icon: TYPE_ICONS[hit.type],
        title: highlight(hit.title, typed.length > 0 ? [...typed, ...hit.terms] : []),
      })),
    }));
  });

  protected readonly announcement = computed(() => {
    const count = this.store.resultCount();
    if (count === null) return '';
    return count === 1 ? $localize`1 resultado` : $localize`${count}:count: resultados`;
  });

  protected readonly nothingFound = computed(() => this.store.resultCount() === 0);

  constructor() {
    const initialQuery = inject<SearchPaletteData>(DIALOG_DATA).initialQuery;
    if (initialQuery) this.store.setQuery(initialQuery);

    afterRenderEffect(() => {
      const id = this.activeId();
      if (!id) return;
      this.list().nativeElement.querySelector(`[id="${id}"]`)?.scrollIntoView({ block: 'nearest' });
    });
  }

  protected optionId(position: number): string {
    return `${this.listId}-${String(position)}`;
  }

  protected key(event: KeyboardEvent): void {
    // The keys of a composition belong to the input method.
    if (event.isComposing) return;
    const actions: Partial<Record<string, () => void>> = {
      ArrowDown: () => {
        this.store.move(1);
      },
      ArrowUp: () => {
        this.store.move(-1);
      },
      Home: () => {
        this.store.first();
      },
      End: () => {
        this.store.last();
      },
      Enter: () => {
        this.choose();
      },
    };
    const action = actions[event.key];
    if (!action || event.shiftKey || event.ctrlKey || event.metaKey || event.altKey) return;
    event.preventDefault();
    action();
  }

  protected pick(position: number): void {
    this.store.activate(position);
    this.choose();
  }

  protected close(): void {
    this.ref.close();
  }

  private choose(): void {
    const hit: SearchHit | null = this.store.select();
    if (!hit) return;
    // Closed first: the focus goes back, and the page that arrives takes it from there.
    this.close();
    void this.router.navigateByUrl(hit.url);
  }
}
