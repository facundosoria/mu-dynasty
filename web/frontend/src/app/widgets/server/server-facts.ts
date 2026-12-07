import { Component, input } from '@angular/core';
import type { Fact } from '@data-access/models';
import { Stat } from '@shared/ui/stat';
import { StatStrip } from '@shared/ui/stat-strip';

/** The strip of key facts of the server. It wraps `mu-stat-strip` and asks for no data. */
@Component({
  selector: 'mu-server-facts',
  imports: [Stat, StatStrip],
  template: `<mu-stat-strip label="Datos clave del servidor" i18n-label>
    @for (fact of facts(); track fact.key) {
      <mu-stat [label]="fact.label" [value]="fact.value" />
    }
  </mu-stat-strip>`,
  styleUrl: './server-facts.css',
})
export class ServerFacts {
  readonly facts = input.required<readonly Fact[]>();
}
