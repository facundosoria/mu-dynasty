import { Component, input, output } from '@angular/core';
import type { ClassFamily } from '@data-access/models';
import { Chip } from '@shared/ui';
import { ClassIcon } from '@widgets/ranking';

export interface ChipOption<T extends string> {
  readonly value: T;
  readonly label: string;
  /** Draws the icon of a class family before the label. */
  readonly family?: ClassFamily;
}

/** A group of chips of which exactly one is on. */
@Component({
  selector: 'mu-ranking-chips',
  imports: [Chip, ClassIcon],
  template: `@for (option of options(); track option.value) {
    <button
      mu-chip
      #chip
      [selected]="option.value === selected()"
      (selectedChange)="press(option.value, chip)"
    >
      @if (option.family; as family) {
        <mu-class-icon [family]="family" />
      }
      {{ option.label }}
    </button>
  }`,
  styleUrl: './ranking-chips.css',
  host: { role: 'group', '[attr.aria-label]': 'label()' },
})
export class RankingChips<T extends string> {
  readonly label = input.required<string>();
  readonly options = input.required<readonly ChipOption<T>[]>();
  readonly selected = input.required<NoInfer<T>>();
  readonly choose = output<T>();

  protected press(value: T, chip: Chip): void {
    // A chip switches itself off when pressed again; this group always keeps one on.
    chip.selected.set(true);
    if (value !== this.selected()) this.choose.emit(value);
  }
}
