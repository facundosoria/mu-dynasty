import { Component } from '@angular/core';
import { ScenarioPanel } from './scenario-panel/scenario-panel';

/**
 * What a mock build shows next to the application. The server draws the panel and its script
 * waits for a press: the first download of a mock build then weighs what production's does.
 */
@Component({
  selector: 'mu-dev-tools',
  imports: [ScenarioPanel],
  template: `
    @defer (on immediate; hydrate on interaction) {
      <mu-scenario-panel />
    }
  `,
})
export class DevTools {}
