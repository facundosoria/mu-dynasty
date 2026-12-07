import { Component, ViewEncapsulation, inject } from '@angular/core';
import { Button, Toggle } from '@shared/ui';
import { LevelSlider } from '../components/level-slider/level-slider';
import { useShortcuts } from '../shared/wiki-shortcuts';
import { ItemSimulatorStore } from './item-simulator.store';

/** The level and the options of the item. The arrows of the keyboard change the level. */
@Component({
  selector: 'mu-simulator-controls',
  imports: [Button, LevelSlider, Toggle],
  template: `<div class="panel" role="group" aria-label="Simulador" i18n-aria-label>
    <mu-level-slider
      i18n-label
      label="Nivel del item"
      [level]="store.config().level"
      (levelChange)="store.setLevel($event)"
    />
    <div class="options">
      <button
        mu-toggle
        class="excellent"
        [pressed]="store.config().excellent"
        (pressedChange)="store.toggleExcellent()"
        i18n
      >
        Excellent
      </button>
      <button
        mu-toggle
        class="ancient"
        [pressed]="store.config().ancient"
        (pressedChange)="store.toggleAncient()"
        i18n
      >
        Ancient
      </button>
      <button mu-button variant="quiet" size="sm" type="button" (click)="store.nextOption()" i18n>
        Opción +{{ store.config().option }}
      </button>
    </div>
  </div>`,
  styleUrl: './simulator-controls.css',
  // Its sheet also raises, for the whole document, what floats over the bottom of the screen.
  encapsulation: ViewEncapsulation.None,
})
export class SimulatorControls {
  protected readonly store = inject(ItemSimulatorStore);

  constructor() {
    useShortcuts({
      ArrowLeft: () => {
        this.store.stepLevel(-1);
      },
      ArrowRight: () => {
        this.store.stepLevel(1);
      },
    });
  }
}
