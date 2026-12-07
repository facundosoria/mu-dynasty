import { HttpErrorResponse } from '@angular/common/http';
import {
  Injectable,
  PendingTasks,
  computed,
  effect,
  inject,
  signal,
  untracked,
} from '@angular/core';
import { ConnectivityService, LoggerService, parseProblem, problemMessage } from '@core';
import { isReady, type Problem, type ViewState } from '@shared/util';
import type { WikiData, WikiItem } from './wiki-data';
import { parseWikiData } from './wiki-data.guard';
import { WIKI_DATA_LOADER, WikiDataResponseError } from './wiki-data.loader';

/**
 * The same problem, with the same texts, that a failed request of the API gives. `fetch`
 * rejects with a `TypeError` when there is no response; any other failure means that what
 * arrived is not the data.
 */
function problemOf(error: unknown): Problem {
  const noResponse = error instanceof TypeError ? 0 : 200;
  const status = error instanceof WikiDataResponseError ? error.status : noResponse;
  const problem = parseProblem(new HttpErrorResponse({ status }));
  const { title, action } = problemMessage(problem);
  return { ...problem, title, detail: action };
}

/** The data of the wiki, loaded once, when a screen first asks for it. */
@Injectable({ providedIn: 'root' })
export class WikiDataStore {
  private readonly loader = inject(WIKI_DATA_LOADER);
  private readonly logger = inject(LoggerService);
  private readonly pendingTasks = inject(PendingTasks);
  private readonly online = inject(ConnectivityService).online;
  private readonly state = signal<ViewState<WikiData>>({ status: 'loading' });
  private request: Promise<void> | null = null;

  readonly viewState = this.state.asReadonly();
  readonly data = computed(() => {
    const state = this.state();
    return isReady(state) ? state.value : null;
  });
  readonly ready = computed(() => this.data() !== null);
  readonly itemsById = computed(
    (): ReadonlyMap<string, WikiItem> => new Map(this.data()?.items.map((item) => [item.id, item])),
  );

  constructor() {
    // As the resources do (`toViewState`), a failed load is tried again once back online.
    let wasOnline = untracked(this.online);
    effect(() => {
      const online = this.online();
      const { status } = untracked(this.state);
      if (online && !wasOnline && (status === 'error' || status === 'offline')) {
        untracked(() => void this.ensureLoaded());
      }
      wasOnline = online;
    });
  }

  /**
   * Loads the data unless it is loaded or loading. It never rejects: a failure shows in
   * `viewState`, and the next call tries again. The server render waits for it.
   */
  ensureLoaded(): Promise<void> {
    this.request ??= this.load();
    return this.request;
  }

  private async load(): Promise<void> {
    const done = this.pendingTasks.add();
    this.state.set({ status: 'loading' });
    try {
      const value = parseWikiData(await this.loader.load());
      this.state.set({ status: 'ready', value, refreshing: false });
    } catch (error) {
      this.request = null;
      this.logger.error('The wiki data could not be loaded', { error });
      const problem = problemOf(error);
      const offline = !this.online() || problem.kind === 'network';
      this.state.set(offline ? { status: 'offline' } : { status: 'error', problem });
    } finally {
      done();
    }
  }
}
