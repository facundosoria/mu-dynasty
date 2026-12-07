import { Component, computed, signal } from '@angular/core';
import {
  type FieldTree,
  FormField,
  FormRoot,
  form,
  minLength,
  required,
} from '@angular/forms/signals';
import { Checkbox, Field, Input, PasswordInput, Select, StrengthMeter } from '@shared/ui';
import { type DemoAccount, EMPTY_ACCOUNT, TAKEN_NAME, demoScore } from './form-demo.model';

@Component({
  selector: 'mu-form-demo',
  imports: [FormRoot, FormField, Field, Input, Select, PasswordInput, Checkbox, StrengthMeter],
  templateUrl: './form-demo.html',
  styleUrl: './demo.css',
})
export class FormDemo {
  private readonly model = signal<DemoAccount>(EMPTY_ACCOUNT);
  protected readonly accepted = signal(false);

  protected readonly account = form(
    this.model,
    (path) => {
      required(path.name, { message: $localize`Escribí un nombre de usuario.` });
      minLength(path.name, 4, { message: $localize`Usá 4 caracteres o más.` });
      required(path.password, { message: $localize`Escribí una contraseña.` });
      minLength(path.password, 8, { message: $localize`Usá 8 caracteres o más.` });
      required(path.terms, { message: $localize`Tenés que aceptar las reglas.` });
      required(path.world, { message: $localize`Elegí un mundo.` });
    },
    {
      submission: {
        action: (account) => {
          const taken = account.name().value() === TAKEN_NAME;
          this.accepted.set(!taken);
          return Promise.resolve(
            taken
              ? {
                  kind: 'taken',
                  message: $localize`Ese usuario ya existe. Elegí otro.`,
                  fieldTree: account.name,
                }
              : undefined,
          );
        },
        onInvalid: (account) => {
          this.accepted.set(false);
          account().errorSummary()[0]?.fieldTree().focusBoundControl();
        },
      },
    },
  );

  protected readonly score = computed(() => demoScore(this.model().password));
  protected readonly strength = computed(
    () =>
      [
        $localize`Fortaleza: sin datos`,
        $localize`Fortaleza: muy débil`,
        $localize`Fortaleza: media`,
        $localize`Fortaleza: buena`,
        $localize`Fortaleza: muy buena`,
      ][this.score()] ?? '',
  );

  /** Shown once the player has left the field, or tried to send the form. */
  protected errorOf(field: FieldTree<string> | FieldTree<boolean>): string | null {
    const state = field();
    return state.touched() ? (state.errors()[0]?.message ?? null) : null;
  }
}
