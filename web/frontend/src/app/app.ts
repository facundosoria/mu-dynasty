import { NgComponentOutlet } from '@angular/common';
import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { DEV_PANEL } from './dev';

/** Application root: the routed shell, plus the development tools where the build has them. */
@Component({
  selector: 'mu-root',
  imports: [RouterOutlet, NgComponentOutlet],
  templateUrl: './app.html',
})
export class App {
  protected readonly devPanel = DEV_PANEL;
}
