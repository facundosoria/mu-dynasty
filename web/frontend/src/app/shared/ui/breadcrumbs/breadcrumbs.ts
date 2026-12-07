import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ControlStyles } from '../field/control-styles';
import { Icon } from '../icon/icon';

export interface Breadcrumb {
  readonly label: string;
  /** An internal path; null for a step that cannot be visited. */
  readonly href: string | null;
}

/** The path to the current page, which is the last item. */
@Component({
  selector: 'mu-breadcrumbs',
  imports: [Icon, RouterLink],
  templateUrl: './breadcrumbs.html',
  styleUrl: './breadcrumbs.css',
})
export class Breadcrumbs {
  readonly items = input.required<readonly Breadcrumb[]>();

  constructor() {
    ControlStyles.load();
  }
}
