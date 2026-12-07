import {
  Component,
  computed,
  effect,
  input,
  linkedSignal,
  output,
  signal,
  untracked,
} from '@angular/core';
import { toViewState } from '@core';
import type { CharacterRankEntry, ClassFamily, GetCharacterRankParams } from '@data-access/models';
import { getCharacterRankResource } from '@data-access/ranking';
import { Button, SearchInput } from '@shared/ui';

/** The longest name of a character in the contract. */
const LONGEST_NAME = 10;

interface Asked {
  readonly name: string;
  readonly family: ClassFamily | undefined;
}

/** A name the API could know. A longer one, or a dot segment of a path, is never asked. */
function canExist(name: string): boolean {
  return name.length <= LONGEST_NAME && name !== '.' && name !== '..';
}

/**
 * «Ir al puesto»: finds the place of a character within the class on screen. The name stays
 * out of the URL.
 */
@Component({
  selector: 'mu-character-search',
  imports: [Button, SearchInput],
  templateUrl: './character-search.html',
  styleUrl: './character-search.css',
})
export class CharacterSearch {
  readonly family = input<ClassFamily | undefined>(undefined);
  readonly found = output<CharacterRankEntry>();

  protected readonly text = signal('');
  /** The last search; a change of class forgets it. */
  private readonly asked = linkedSignal<ClassFamily | undefined, Asked | null>({
    source: this.family,
    computation: () => null,
  });
  private readonly path = computed(() => {
    const asked = this.asked();
    return asked && canExist(asked.name) ? encodeURIComponent(asked.name) : undefined;
  });
  private readonly params = computed((): GetCharacterRankParams => {
    const family = this.asked()?.family;
    return family ? { class: family } : {};
  });
  private readonly lookup = getCharacterRankResource(this.path, this.params);
  private readonly state = toViewState(this.lookup);
  /** Whether a search waits for its answer. */
  private waiting = false;

  /** What went wrong with the name that is still written. */
  protected readonly message = computed(() => {
    const asked = this.asked();
    if (asked?.name !== this.text().trim()) return null;
    const missing = $localize`No encontramos a ese personaje en el ranking`;
    if (!canExist(asked.name)) return missing;
    const state = this.state();
    if (state.status === 'offline') return $localize`Sin conexión. Probá cuando vuelva.`;
    if (state.status !== 'error') return null;
    return state.problem.kind === 'not-found'
      ? missing
      : $localize`No pudimos buscar. Probá de nuevo.`;
  });

  constructor() {
    effect(() => {
      // Both are read before anything else, or the effect would not follow them.
      const loading = this.lookup.isLoading();
      const entry = this.lookup.hasValue() ? this.lookup.value() : undefined;
      if (!this.waiting || loading || !entry) return;
      this.waiting = false;
      untracked(() => {
        this.found.emit(entry);
      });
    });
  }

  protected submit(): void {
    const name = this.text().trim();
    if (!name) return;
    const family = this.family();
    const asked = this.asked();
    this.waiting = true;
    // The same search again asks again: the resource does not see a change.
    if (asked?.name === name && asked.family === family) this.lookup.reload();
    else this.asked.set({ name, family });
  }
}
