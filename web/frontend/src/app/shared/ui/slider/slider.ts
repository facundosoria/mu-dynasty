import { _CdkPrivateStyleLoader } from '@angular/cdk/private';
import {
  Component,
  Directive,
  ElementRef,
  ViewEncapsulation,
  afterEveryRender,
  inject,
  signal,
} from '@angular/core';
import { injectFieldControl } from '../field/field-control';

@Component({
  selector: 'mu-slider-styles',
  template: '',
  styleUrl: './slider.css',
  encapsulation: ViewEncapsulation.None,
})
class SliderStyles {}

/** The filled part of the track, from 0 to 100. */
export function sliderFill(value: number, min: number, max: number): number {
  if (!(max > min)) return 0;
  return Math.min(100, Math.max(0, ((value - min) / (max - min)) * 100));
}

@Directive({
  selector: 'input[type=range][muSlider]',
  host: {
    class: 'mu-slider',
    '[attr.id]': 'control.id()',
    '[attr.aria-describedby]': 'control.describedBy()',
    '(input)': 'paint()',
  },
})
export class Slider {
  private readonly element = inject<ElementRef<HTMLInputElement>>(ElementRef).nativeElement;
  protected readonly control = injectFieldControl(signal(false));

  constructor() {
    inject(_CdkPrivateStyleLoader).load(SliderStyles);
    // A form writes the value on the element without any event.
    afterEveryRender(() => {
      this.paint();
    });
  }

  protected paint(): void {
    const { value, min, max } = this.element;
    const fill = sliderFill(Number(value), Number(min || 0), Number(max || 100));
    this.element.style.setProperty('--slider-fill', `${String(fill)}%`);
  }
}
