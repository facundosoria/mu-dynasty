import { Component, input } from '@angular/core';
import type { CharacterClass } from '@data-access/models';
import { ClassIcon } from './class-icon';

/** The icon of the family and the name of the evolution. */
@Component({
  selector: 'mu-class-badge',
  imports: [ClassIcon],
  template: `<mu-class-icon [family]="characterClass().family" />
    <span [class.mu-sr-only]="display() === 'icon'">{{ characterClass().name }}</span>`,
  styleUrl: './class-badge.css',
})
export class ClassBadge {
  readonly characterClass = input.required<CharacterClass>();
  /** `icon` shows the icon alone, and keeps the name as its accessible text. */
  readonly display = input<'full' | 'icon'>('full');
}
