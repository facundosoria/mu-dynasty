import { Component, type ElementRef, input, model, output, viewChild } from '@angular/core';
import { outputFromObservable, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import type { FormValueControl } from '@angular/forms/signals';
import { Subject, map, of, switchMap, timer } from 'rxjs';
import { leftElement } from '../field/focus';
import { Input } from '../input/input';
import { Icon } from '../icon/icon';

interface Request {
  readonly query: string;
  readonly delay: number;
}

@Component({
  selector: 'mu-search-input',
  imports: [Icon, Input],
  templateUrl: './search-input.html',
  styleUrl: './search-input.css',
  host: { '(focusout)': 'leave($event)' },
})
export class SearchInput implements FormValueControl<string> {
  readonly value = model('');
  readonly label = input.required<string>();
  readonly placeholder = input('');
  /** Milliseconds without typing before `search` is emitted. */
  readonly debounce = input(300);
  readonly disabled = input(false);
  readonly invalid = input(false);
  readonly touched = input(true);
  readonly name = input('');
  readonly touch = output();

  private readonly requests = new Subject<Request>();
  readonly search = outputFromObservable(
    // A newer request, immediate or not, replaces the one that is waiting.
    this.requests.pipe(
      switchMap(({ query, delay }) =>
        delay > 0 ? timer(delay).pipe(map(() => query)) : of(query),
      ),
      takeUntilDestroyed(),
    ),
  );

  private readonly box = viewChild.required<ElementRef<HTMLInputElement>>('box');

  focus(options?: FocusOptions): void {
    this.box().nativeElement.focus(options);
  }

  protected type(query: string): void {
    this.value.set(query);
    this.requests.next({ query, delay: this.debounce() });
  }

  protected submit(event: Event): void {
    event.preventDefault();
    this.requests.next({ query: this.value(), delay: 0 });
  }

  protected clear(): void {
    this.value.set('');
    this.requests.next({ query: '', delay: 0 });
    this.focus();
  }

  protected leave(event: FocusEvent): void {
    if (leftElement(event)) this.touch.emit();
  }
}
