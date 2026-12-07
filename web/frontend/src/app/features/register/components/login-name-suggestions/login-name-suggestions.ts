import { Component, input, output } from '@angular/core';
import { Button } from '@shared/ui/button';

/** Free names the server offers for one that is taken. */
@Component({
  selector: 'mu-login-name-suggestions',
  imports: [Button],
  template: `<ul
    class="mu-cluster suggestions"
    role="list"
    aria-label="Usuarios sugeridos"
    i18n-aria-label
  >
    @for (name of suggestions(); track name) {
      <li>
        <button mu-button type="button" variant="outline" size="sm" (click)="pick.emit(name)">
          {{ name }}
        </button>
      </li>
    }
  </ul>`,
  styles: `
    @layer components {
      .suggestions {
        --cluster-gap: var(--mu-space-2);

        padding: 0;
        list-style: none;
      }

      /* A name is shown as it will be typed, not in the capitals of a button. */
      .suggestions button {
        letter-spacing: normal;
        text-transform: none;
      }
    }
  `,
})
export class LoginNameSuggestions {
  readonly suggestions = input.required<readonly string[]>();
  readonly pick = output<string>();
}
