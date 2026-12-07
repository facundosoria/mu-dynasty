import { Component } from '@angular/core';
import { FormDemo } from './form-demo';
import { NavigationDemo } from './navigation-demo';
import { OverlayDemo } from './overlay-demo';
import { PartsDemo } from './parts-demo';
import { StatesDemo } from './states-demo';

/** Every control of `shared/ui` with its states (05-sistema-de-diseno.md §3.2). */
@Component({
  selector: 'mu-controls-section',
  imports: [FormDemo, StatesDemo, PartsDemo, NavigationDemo, OverlayDemo],
  template: `<mu-form-demo />
    <mu-navigation-demo />
    <mu-overlay-demo />
    <mu-states-demo />
    <mu-parts-demo />`,
  styleUrl: './demo.css',
})
export class ControlsSection {}
