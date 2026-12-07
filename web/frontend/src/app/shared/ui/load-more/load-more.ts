import {
  Component,
  type ElementRef,
  afterRenderEffect,
  input,
  linkedSignal,
  output,
  untracked,
  viewChild,
} from '@angular/core';
import { formatNumber } from '@shared/util';
import { QuietButtonStyles } from '../toggle/quiet-button-styles';

@Component({
  selector: 'mu-load-more',
  templateUrl: './load-more.html',
  styleUrl: './load-more.css',
})
export class LoadMore {
  readonly loading = input(false);
  readonly hasMore = input.required<boolean>();
  /** Items on screen; when it grows, the difference is announced. */
  readonly count = input<number | null>(null);
  /** Replaces the text of the button, for a list that names what it loads. */
  readonly buttonLabel = input<string | null>(null);
  /** Replaces the announcement of what arrived; it gets how many and how many there are now. */
  readonly announce = input<((added: number, total: number) => string) | null>(null);
  readonly more = output();

  protected readonly announcement = linkedSignal<number | null, string>({
    source: this.count,
    computation: (count, previous) => {
      const before = previous?.source ?? null;
      if (count === null || before === null || count <= before) return '';
      const own = untracked(this.announce);
      if (own) return own(count - before, count);
      const added = formatNumber(count - before);
      return $localize`Se cargaron ${added}:added: más. Ya hay ${formatNumber(count)}:total:.`;
    },
  });

  private readonly button = viewChild<ElementRef<HTMLButtonElement>>('button');
  private readonly status = viewChild.required<ElementRef<HTMLElement>>('status');
  private requested = false;

  constructor() {
    QuietButtonStyles.load();
    // Read on every change, or a count that nobody renders would lose its history.
    afterRenderEffect(() => {
      this.announcement();
      const gone = !this.button();
      // The button vanishes after the last page: the focus must not fall back to the body.
      untracked(() => {
        if (!gone || !this.requested) return;
        this.requested = false;
        this.status().nativeElement.focus();
      });
    });
  }

  protected request(): void {
    if (this.loading()) return;
    this.requested = true;
    this.more.emit();
  }
}
