import { Component, input, linkedSignal } from '@angular/core';

interface Faces {
  readonly current: string;
  /** What the digit showed before, or null while it has never changed. */
  readonly previous: string | null;
}

/** One digit of a countdown: a new value slides in from below. */
@Component({
  selector: 'mu-rolling-digit',
  templateUrl: './rolling-digit.html',
  styleUrl: './rolling-digit.css',
})
export class RollingDigit {
  readonly value = input.required<string>();

  protected readonly faces = linkedSignal<string, Faces>({
    source: this.value,
    computation: (current, last) => ({ current, previous: last?.source ?? null }),
  });
}
