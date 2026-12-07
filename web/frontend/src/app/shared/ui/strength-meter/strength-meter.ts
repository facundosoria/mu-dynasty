import { Component, input } from '@angular/core';

export type StrengthScore = 0 | 1 | 2 | 3 | 4;

/** Four segments and a text, so the strength never depends on color alone. */
@Component({
  selector: 'mu-strength-meter',
  templateUrl: './strength-meter.html',
  styleUrl: './strength-meter.css',
  host: { '[attr.data-score]': 'score()' },
})
export class StrengthMeter {
  readonly score = input.required<StrengthScore>();
  readonly label = input.required<string>();

  protected readonly segments = [1, 2, 3, 4] as const;
}
