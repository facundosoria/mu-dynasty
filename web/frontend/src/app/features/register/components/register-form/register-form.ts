import { LiveAnnouncer, _IdGenerator } from '@angular/cdk/a11y';
import {
  Component,
  ElementRef,
  Injector,
  afterNextRender,
  computed,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { type ValidationError, FormField, form, submit } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import { ApiError, Clock, IdService } from '@core';
import { AccountsService } from '@data-access/accounts';
import { Alert } from '@shared/ui/alert';
import { Button } from '@shared/ui/button';
import { Checkbox } from '@shared/ui/checkbox/checkbox';
import { Field } from '@shared/ui/field/field';
import { Input } from '@shared/ui/input/input';
import { Link } from '@shared/ui/link';
import { PasswordInput } from '@shared/ui/password-input/password-input';
import { StrengthMeter } from '@shared/ui/strength-meter/strength-meter';
import type { Problem } from '@shared/util';
import { firstValueFrom } from 'rxjs';
import { passwordStrength } from '../../password-strength';
import {
  EMPTY_REGISTER_FORM,
  FIELD_ORDER,
  LIMITS,
  type RegisterField,
  type RegisterFormModel,
  fieldMessage,
  registerSchema,
} from '../../register.form';
import {
  type FormOutcome,
  createAttemptKeys,
  toCreateAccountBody,
  toFormOutcome,
} from '../../register.submit';
import { LoginNameSuggestions } from '../login-name-suggestions/login-name-suggestions';
import { Turnstile } from '../turnstile/turnstile';

const SECOND_MS = 1000;

type Notice =
  | { readonly kind: 'text'; readonly text: string; readonly supportCode: string | null }
  | { readonly kind: 'wait'; readonly seconds: number };

function textNotice(text: string, supportCode: string | null = null): Notice {
  return { kind: 'text', text, supportCode };
}

/** The registration form: what it sends, and what it does with every answer. */
@Component({
  selector: 'mu-register-form',
  imports: [
    Alert,
    Button,
    Checkbox,
    Field,
    FormField,
    Input,
    Link,
    LoginNameSuggestions,
    PasswordInput,
    RouterLink,
    StrengthMeter,
    Turnstile,
  ],
  templateUrl: './register-form.html',
  styleUrl: './register-form.css',
})
export class RegisterForm {
  /** Public key of Turnstile, from the settings of the site. */
  readonly siteKey = input.required<string>();
  /** The account exists; carries its name. */
  readonly created = output<string>();
  /** The server says that registration is off. */
  readonly closed = output();

  private readonly accounts = inject(AccountsService);
  private readonly clock = inject(Clock);
  private readonly announcer = inject(LiveAnnouncer);
  private readonly injector = inject(Injector);
  private readonly ids = inject(IdService);
  private readonly keys = createAttemptKeys(() => this.ids.uuid());

  private readonly model = signal<RegisterFormModel>(EMPTY_REGISTER_FORM);
  protected readonly sending = signal(false);
  protected readonly fields = form(
    this.model,
    registerSchema(() => this.sending()),
  );

  protected readonly token = signal<string | null>(null);
  private readonly outcome = signal<FormOutcome | null>(null);
  /** Until when, in milliseconds, the server asked not to try again. */
  private readonly blockedUntil = signal(0);
  private busy = false;

  private readonly noticeBox = viewChild<string, ElementRef<HTMLElement>>('noticeBox', {
    read: ElementRef,
  });
  private readonly turnstile = viewChild(Turnstile);

  protected readonly limits = LIMITS;
  protected readonly waitingId = inject(_IdGenerator).getId('mu-register-waiting-');

  protected readonly strength = computed(() => {
    const { password, loginName, email } = this.model();
    return passwordStrength(password, [loginName, email.split('@')[0] ?? '']);
  });

  /** Seconds left before another attempt is allowed. */
  protected readonly secondsLeft = computed(() => {
    const left = Math.ceil((this.blockedUntil() - this.clock.now()) / SECOND_MS);
    return Math.max(0, left);
  });

  protected readonly suggestions = computed(() => {
    const outcome = this.outcome();
    const rejected = this.fields
      .loginName()
      .errors()
      .some((error) => error.kind === 'login-name-taken');
    return rejected && outcome?.kind === 'fields' ? outcome.suggestions : [];
  });

  /** The general notice above the button. */
  protected readonly notice = computed<Notice | null>(() => {
    const outcome = this.outcome();
    switch (outcome?.kind) {
      case 'fields':
        return outcome.notice === null ? null : textNotice(outcome.notice);
      case 'turnstile-failed':
        return textNotice($localize`No pudimos verificar que no sos un robot. Probá de nuevo.`);
      case 'rate-limited':
        return this.secondsLeft() > 0 ? { kind: 'wait', seconds: outcome.seconds } : null;
      case 'unavailable':
        return textNotice(
          $localize`No pudimos crear la cuenta ahora. Probá en unos minutos: nada de lo que escribiste se perdió.`,
          outcome.supportCode,
        );
      case 'closed':
      case undefined:
        return null;
    }
  });

  /** The error under a field, once the player has left it or tried to send the form. */
  protected errorOf(field: RegisterField): string | null {
    const state = this.fields[field]();
    const error = state.errors()[0];
    return error && state.touched() ? fieldMessage(field, error, state.value()) : null;
  }

  protected choose(name: string): void {
    this.fields.loginName().value.set(name);
    this.fields.loginName().focusBoundControl();
  }

  protected async send(event: Event): Promise<void> {
    event.preventDefault();
    // A second click arrives before the button has had the chance to look busy.
    if (this.busy || this.secondsLeft() > 0) return;
    this.busy = true;
    try {
      let answer = null as FormOutcome | null;
      await submit(this.fields, {
        action: async () => {
          const token = this.token();
          if (token === null) return undefined;
          answer = await this.create(token);
          return this.serverErrors(answer);
        },
        onInvalid: () => {
          this.reportInvalid();
        },
      });
      this.focusAnswer(answer);
    } finally {
      this.busy = false;
    }
  }

  /** `null` when the account was created, otherwise what to show. */
  private async create(token: string): Promise<FormOutcome | null> {
    const model = this.model();
    const key = this.keys.next(model);
    this.outcome.set(null);
    this.sending.set(true);
    try {
      const { loginName } = await firstValueFrom(
        this.accounts.createAccount(toCreateAccountBody(model, token), {
          headers: { 'Idempotency-Key': key },
        }),
      );
      this.keys.settle(null);
      // Nothing of what was typed is kept, the password least of all.
      this.model.set(EMPTY_REGISTER_FORM);
      this.created.emit(loginName);
      return null;
    } catch (error) {
      if (!(error instanceof ApiError)) throw error;
      return this.rejected(error.problem);
    } finally {
      this.sending.set(false);
    }
  }

  private rejected(problem: Problem): FormOutcome {
    this.keys.settle(problem);
    const outcome = toFormOutcome(problem);
    // The token works once, whatever the reason of the rejection.
    this.token.set(null);
    this.turnstile()?.reset();
    if (outcome.kind === 'closed') this.closed.emit();
    if (outcome.kind === 'rate-limited') {
      this.blockedUntil.set(this.clock.refresh() + outcome.seconds * SECOND_MS);
    }
    this.outcome.set(outcome);
    return outcome;
  }

  private serverErrors(outcome: FormOutcome | null): ValidationError.WithFieldTree[] | undefined {
    if (outcome?.kind !== 'fields') return undefined;
    return outcome.fields.map(({ field, kind, message }) => ({
      kind,
      message,
      fieldTree: this.fields[field],
    }));
  }

  private invalidFields(): RegisterField[] {
    return FIELD_ORDER.filter((field) => this.fields[field]().errors().length > 0);
  }

  private reportInvalid(): void {
    const invalid = this.invalidFields();
    const count = invalid.length;
    void this.announcer.announce(
      count === 1
        ? $localize`Hay 1 campo para corregir`
        : $localize`Hay ${String(count)}:count: campos para corregir`,
    );
    this.focusField(invalid[0]);
  }

  private focusAnswer(outcome: FormOutcome | null): void {
    if (!outcome || outcome.kind === 'closed') return;
    const field = outcome.kind === 'fields' ? this.invalidFields()[0] : undefined;
    if (field) this.focusField(field);
    else {
      afterNextRender(() => this.noticeBox()?.nativeElement.focus(), { injector: this.injector });
    }
  }

  private focusField(field: RegisterField | undefined): void {
    if (field) this.fields[field]().focusBoundControl();
  }
}
