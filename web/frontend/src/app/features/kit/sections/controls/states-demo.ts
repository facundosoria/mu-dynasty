import { Component, signal } from '@angular/core';
import {
  Checkbox,
  Field,
  Input,
  PasswordInput,
  SearchInput,
  Select,
  Slider,
  StrengthMeter,
  type StrengthScore,
  Toggle,
} from '@shared/ui';
import { Specimen } from './specimen';

/** The form controls held still in each state that applies to them. */
@Component({
  selector: 'mu-states-demo',
  imports: [
    Checkbox,
    Field,
    Input,
    PasswordInput,
    SearchInput,
    Select,
    Slider,
    Specimen,
    StrengthMeter,
    Toggle,
  ],
  templateUrl: './states-demo.html',
  styleUrl: './demo.css',
})
export class StatesDemo {
  protected readonly query = signal('Dragon');
  protected readonly searched = signal('');
  protected readonly level = signal(9);
  protected readonly scores: readonly StrengthScore[] = [1, 2, 3, 4];
  protected readonly areaDetail = $localize`área de texto`;
  protected readonly buttonDetail = $localize`botón`;

  protected scoreLabel(score: number): string {
    return $localize`Nivel ${score}:score: de 4`;
  }
}
