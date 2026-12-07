import { NgComponentOutlet } from '@angular/common';
import { Component } from '@angular/core';
import { KIT_SECTIONS } from './kit.sections';

/** `/_kit`: every token and component of the design system, for development. */
@Component({
  selector: 'mu-kit-page',
  imports: [NgComponentOutlet],
  host: { class: 'mu-container mu-section mu-stack' },
  template: `<h1 i18n>Kit de diseño</h1>
    @for (section of sections; track section.id) {
      <section class="mu-stack" [id]="section.id" [attr.aria-labelledby]="section.id + '-title'">
        <h2 [id]="section.id + '-title'">{{ section.title }}</h2>
        <ng-container *ngComponentOutlet="section.component" />
      </section>
    }`,
})
export class KitPage {
  protected readonly sections = KIT_SECTIONS;
}
