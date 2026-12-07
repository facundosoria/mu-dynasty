import { Component, input, output } from '@angular/core';
import { Field, Slider } from '@shared/ui';
import { MAX_LEVEL } from '../../domain';

/** The slider of the level of an item, from +0 to +15, with its value in sight. */
@Component({
  selector: 'mu-level-slider',
  imports: [Field, Slider],
  template: `<mu-field [label]="label()">
    <div class="row">
      <input
        #slider
        muSlider
        type="range"
        min="0"
        [max]="maximum"
        step="1"
        [value]="level()"
        [attr.aria-valuetext]="'+' + level()"
        (input)="levelChange.emit(slider.valueAsNumber)"
      />
      <span class="value mu-display" aria-hidden="true">+{{ level() }}</span>
    </div>
  </mu-field>`,
  styleUrl: './level-slider.css',
})
export class LevelSlider {
  readonly level = input.required<number>();
  readonly label = input.required<string>();
  readonly levelChange = output<number>();

  protected readonly maximum = MAX_LEVEL;
}
