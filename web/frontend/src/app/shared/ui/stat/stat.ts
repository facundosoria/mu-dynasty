import { Component, input } from '@angular/core';

/** A fact: what it is, and its figure. */
@Component({
  selector: 'mu-stat',
  templateUrl: './stat.html',
  styleUrl: './stat.css',
})
export class Stat {
  readonly label = input.required<string>();
  readonly value = input.required<string>();
}
